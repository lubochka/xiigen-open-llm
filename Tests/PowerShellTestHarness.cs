// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Diagnostics;

internal static class PowerShellTestHarness
{
    private const string WindowsInteropDistroEnvironmentName = "XIIGEN_WSL_DISTRO_NAME";

    internal static ProcessStartInfo CreateScriptStartInfo(
        string scriptPath,
        string workingDirectory,
        bool includeNoLogo = false,
        bool includeNonInteractive = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scriptPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);

        var executable = ResolveExecutable();
        var windowsInteropDistroName = executable.UsesWindowsInterop
            ? ResolveValidatedWslDistroName()
            : null;
        var scriptPathForPowerShell = executable.UsesWindowsInterop
            ? ConvertLinuxPathForWindowsInterop(scriptPath, windowsInteropDistroName!, "script")
            : scriptPath;
        var workingDirectoryForPowerShell = executable.UsesWindowsInterop
            ? ConvertLinuxPathForWindowsInterop(workingDirectory, windowsInteropDistroName!, "working directory")
            : null;

        var startInfo = new ProcessStartInfo
        {
            FileName = executable.FileName,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false
        };
        if (windowsInteropDistroName is not null)
        {
            // A Windows `pwsh.exe` launched from WSL must pass to the child
            // launcher the name of the source distribution: otherwise `/tmp/...` cannot be
            // honestly turned into a UNC path without a guess about the user's machine.
            startInfo.Environment[WindowsInteropDistroEnvironmentName] = windowsInteropDistroName;
        }

        AddStandardScriptArguments(
            startInfo,
            scriptPathForPowerShell,
            includeNoLogo,
            includeNonInteractive,
            includeWindowsExecutionPolicy: OperatingSystem.IsWindows() || executable.UsesWindowsInterop,
            workingDirectoryForPowerShell);
        return startInfo;
    }

    private static void AddStandardScriptArguments(
        ProcessStartInfo startInfo,
        string scriptPath,
        bool includeNoLogo,
        bool includeNonInteractive,
        bool includeWindowsExecutionPolicy,
        string? workingDirectoryForPowerShell)
    {
        if (includeNoLogo)
            startInfo.ArgumentList.Add("-NoLogo");

        // All the test .ps1 files are launched without a profile, so that the user's local
        // settings do not change the stdout, stderr or exit code of the slice under check.
        startInfo.ArgumentList.Add("-NoProfile");

        if (includeNonInteractive)
            startInfo.ArgumentList.Add("-NonInteractive");

        if (includeWindowsExecutionPolicy)
        {
            // ExecutionPolicy is needed by the Windows engine of PowerShell, including the case
            // when WSL launches the Windows `pwsh.exe` as PowerShell Core.
            // The native Linux `pwsh` does not receive it, so as not to widen the contract
            // of a Linux launch beyond the needed test harness.
            startInfo.ArgumentList.Add("-ExecutionPolicy");
            startInfo.ArgumentList.Add("Bypass");
        }

        if (!string.IsNullOrWhiteSpace(workingDirectoryForPowerShell))
        {
            // A Windows `pwsh.exe` launched from WSL understands the working folder as
            // a Windows/UNC path. `/tmp/...` must not be left here: the shell starts,
            // but the script itself sees another file system.
            startInfo.ArgumentList.Add("-WorkingDirectory");
            startInfo.ArgumentList.Add(workingDirectoryForPowerShell);
        }

        startInfo.ArgumentList.Add("-File");
        startInfo.ArgumentList.Add(scriptPath);
    }

    private static PowerShellExecutable ResolveExecutable()
    {
        var checkedCandidates = new List<string>();

        if (!OperatingSystem.IsWindows())
        {
            // Linux looks for PowerShell Core as `pwsh`, while WSL can get the same
            // Core from the Windows PATH as `pwsh.exe`. Both names mean one and the
            // same new PowerShell, so the test harness accepts both variants.
            foreach (var fileName in new[] { "pwsh", "pwsh.exe" })
            {
                var resolved = FindOnPath(fileName, checkedCandidates);
                if (resolved is not null)
                {
                    return new PowerShellExecutable(
                        resolved,
                        UsesWindowsInteropFromWsl(fileName, resolved));
                }
            }

            // The old `powershell.exe` is not a fallback here: it is Windows PowerShell 5,
            // and it can hide a Linux/WSL defect instead of an honest red test.
            throw CreateMissingPowerShellException(checkedCandidates);
        }

        // On Windows we first take the built-in Windows PowerShell from SystemRoot:
        // it is there on a standard system and does not depend on the user's PATH.
        // The PATH search below is needed only as an explicit fallback for non-standard environments
        // or machines where only PowerShell Core is available.
        var systemRoot = Environment.GetEnvironmentVariable("SystemRoot");
        if (!string.IsNullOrWhiteSpace(systemRoot))
        {
            var windowsPowerShell = Path.Combine(
                systemRoot,
                "System32",
                "WindowsPowerShell",
                "v1.0",
                "powershell.exe");
            checkedCandidates.Add(windowsPowerShell);
            if (File.Exists(windowsPowerShell))
                return new PowerShellExecutable(Path.GetFullPath(windowsPowerShell), usesWindowsInterop: false);
        }
        else
        {
            checkedCandidates.Add("%SystemRoot%\\System32\\WindowsPowerShell\\v1.0\\powershell.exe");
        }

        foreach (var fileName in new[] { "powershell.exe", "powershell", "pwsh.exe", "pwsh" })
        {
            var resolved = FindOnPath(fileName, checkedCandidates);
            if (resolved is not null)
                return new PowerShellExecutable(resolved, usesWindowsInterop: false);
        }

        throw CreateMissingPowerShellException(checkedCandidates);
    }

    private static bool UsesWindowsInteropFromWsl(string fileName, string resolvedPath)
    {
        if (!string.Equals(fileName, "pwsh.exe", StringComparison.OrdinalIgnoreCase))
            return false;

        var normalizedPath = Path.GetFullPath(resolvedPath).Replace('\\', '/');
        return normalizedPath.StartsWith("/mnt/", StringComparison.OrdinalIgnoreCase);
    }

    private static string ConvertLinuxPathForWindowsInterop(
        string path,
        string wslDistroName,
        string description)
    {
        var fullPath = Path.GetFullPath(path);
        if (TryConvertWslMountPathForWindows(fullPath, out var mountedPath))
            return mountedPath;

        if (!fullPath.StartsWith("/", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"PowerShell {description} path is not a Linux absolute path and cannot be passed to Windows pwsh.exe: {fullPath}");
        }

        return @"\\wsl.localhost\" + wslDistroName + fullPath.Replace('/', '\\');
    }

    private static bool TryConvertWslMountPathForWindows(string fullPath, out string windowsPath)
    {
        windowsPath = string.Empty;
        const string MountPrefix = "/mnt/";
        if (!fullPath.StartsWith(MountPrefix, StringComparison.OrdinalIgnoreCase)
            || fullPath.Length < MountPrefix.Length + 1
            || !char.IsAsciiLetter(fullPath[MountPrefix.Length]))
        {
            return false;
        }

        var afterDriveIndex = MountPrefix.Length + 1;
        if (fullPath.Length != afterDriveIndex && fullPath[afterDriveIndex] != '/')
            return false;

        var driveLetter = char.ToUpperInvariant(fullPath[MountPrefix.Length]);
        var suffix = fullPath.Length == afterDriveIndex
            ? string.Empty
            : fullPath[afterDriveIndex..].Replace('/', '\\');
        windowsPath = driveLetter + ":" + (suffix.Length == 0 ? "\\" : suffix);
        return true;
    }

    private static string ResolveValidatedWslDistroName()
    {
        var distroName = Environment.GetEnvironmentVariable("WSL_DISTRO_NAME");
        if (string.IsNullOrWhiteSpace(distroName))
        {
            throw new InvalidOperationException(
                "Windows pwsh.exe was selected from WSL, but WSL_DISTRO_NAME is missing; " +
                "the test harness refuses to guess the UNC share for Linux paths.");
        }

        foreach (var value in distroName)
        {
            if (char.IsControl(value) || value is '\\' or '/' or ':' or '*' or '?' or '"' or '<' or '>' or '|')
            {
                throw new InvalidOperationException(
                    $"WSL_DISTRO_NAME contains a character that is unsafe for a Windows UNC share: {distroName}");
            }
        }

        if (distroName is "." or "..")
        {
            throw new InvalidOperationException(
                $"WSL_DISTRO_NAME is not a valid Windows UNC share segment: {distroName}");
        }

        return distroName;
    }

    private static string? FindOnPath(string fileName, List<string> checkedCandidates)
    {
        checkedCandidates.Add($"PATH:{fileName}");

        var pathValue = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathValue))
            return null;

        foreach (var rawEntry in pathValue.Split(Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(rawEntry))
                continue;

            var candidate = Path.Combine(rawEntry, fileName);
            if (File.Exists(candidate))
                return Path.GetFullPath(candidate);
        }

        return null;
    }

    private static InvalidOperationException CreateMissingPowerShellException(
        IReadOnlyCollection<string> checkedCandidates)
    {
        return new InvalidOperationException(
            "PowerShell executable was not found for test harness. Checked candidates: " +
            string.Join(", ", checkedCandidates));
    }

    private sealed class PowerShellExecutable(string fileName, bool usesWindowsInterop)
    {
        internal string FileName { get; } = fileName;

        internal bool UsesWindowsInterop { get; } = usesWindowsInterop;
    }
}
