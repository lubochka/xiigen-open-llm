// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProductHost.LearnedDomainServing;

// This record is the configuration of the ADDITIONAL server endpoint that serves ALREADY ACCEPTED trained
// state. It names four trusted paths: the saved topic choice memory, the saved
// state of the orchestration topic recipient, the saved state of the translation recipient and
// the real root of the Wiki domain from which the Wiki recipient is rebuilt.
//
// What it does, in human terms. It reads the four paths from the startup arguments or from
// environment variables, checks their safety by the same rules as the existing generated
// capability profile, and returns a ready configuration. The completeness rule is simple: if all four
// are configured, there is a profile; if none is configured, there is no profile; if a part is configured, the configuration is refused.
//
// What it DELIBERATELY does not do. It does not train, does not create state files, does not choose the topic,
// does not name the recipient and does not set the scenario: all this belongs to the trained memory and the catalog on
// the server side. It neither touches nor renames the existing generated capability profile.
public sealed record LearnedDomainServingHostConfiguration(
    // The path of the saved topic choice memory: it is exactly what decides which recipient will get the task.
    string SelectorCheckpointPath,
    // The path of the saved state of the orchestration topic recipient.
    string OrchestrationRecipientCheckpointPath,
    // The path of the saved state of the translation recipient.
    string TranslationRecipientCheckpointPath,
    // The root of the real Wiki domain: from it the Wiki recipient is assembled out of its five parts.
    string WikiDomainRoot)
{
    // The name of the startup argument for the topic choice memory.
    public const string SelectorCheckpointArgumentName = "--learned-domain-selector-checkpoint";

    // The name of the environment variable for the topic choice memory.
    public const string SelectorCheckpointEnvironmentName =
        "XIIGEN_PRODUCT_HOST_LEARNED_DOMAIN_SELECTOR_CHECKPOINT";

    // The name of the startup argument for the orchestration topic recipient.
    public const string OrchestrationRecipientCheckpointArgumentName =
        "--learned-domain-orchestration-recipient-checkpoint";

    // The name of the environment variable for the orchestration topic recipient.
    public const string OrchestrationRecipientCheckpointEnvironmentName =
        "XIIGEN_PRODUCT_HOST_LEARNED_DOMAIN_ORCHESTRATION_RECIPIENT_CHECKPOINT";

    // The name of the startup argument for the translation recipient.
    public const string TranslationRecipientCheckpointArgumentName =
        "--learned-domain-translation-recipient-checkpoint";

    // The name of the environment variable for the translation recipient.
    public const string TranslationRecipientCheckpointEnvironmentName =
        "XIIGEN_PRODUCT_HOST_LEARNED_DOMAIN_TRANSLATION_RECIPIENT_CHECKPOINT";

    // The name of the startup argument for the root of the Wiki domain.
    public const string WikiRootArgumentName = "--learned-domain-wiki-root";

    // The name of the environment variable for the root of the Wiki domain.
    public const string WikiRootEnvironmentName =
        "XIIGEN_PRODUCT_HOST_LEARNED_DOMAIN_WIKI_ROOT";

    // The ONLY owner of the flag "the learned endpoint profile is configured by the caller". The flag
    // answers the question about INTENTION and not about fitness: even one non-empty value out of the four
    // means that the caller sets this profile.
    //
    // Why it does NOT throw an exception on an incomplete profile. Incompleteness must refuse with
    // a named reason in its own place, when the configuration is resolved below. If the flag threw,
    // callers would read it inside a guard, and an incomplete profile could end up quietly skipped.
    public static bool IsConfigured(string[] args, Func<string, string?> readEnvironment)
    {
        // Without the argument list there is nothing to read: this is an error of the caller and not of the configuration.
        ArgumentNullException.ThrowIfNull(args);

        // Without the environment reader the second half of the sources would be unavailable.
        ArgumentNullException.ThrowIfNull(readEnvironment);

        // The flag is computed from the same four sources with which the configuration resolution works.
        return ReadAllConfiguredValues(args, readEnvironment)
            .Any(value => !string.IsNullOrWhiteSpace(value));
    }

    // Resolving the configuration. A null reference means "the learned endpoint profile is not configured", and this is
    // not an error: in that case the server behaves exactly as today. An unusable or incomplete
    // configuration is a configuration exception, in the same way as in the existing profile.
    public static LearnedDomainServingHostConfiguration? Resolve(
        string[] args,
        Func<string, string?> readEnvironment)
    {
        // Without the argument list there is nothing to read: this is an error of the caller and not of the configuration.
        ArgumentNullException.ThrowIfNull(args);

        // Without the environment reader the second half of the sources would be unavailable.
        ArgumentNullException.ThrowIfNull(readEnvironment);

        // The four raw values are read by the same single owner of reading with which
        // the flag above also works: there must not be two diverging rules of "what counts as configured".
        var configuredValues = ReadAllConfiguredValues(args, readEnvironment);

        // The values are taken apart by name in the declared reading order.
        var selector = configuredValues[0];
        var orchestrationRecipient = configuredValues[1];
        var translationRecipient = configuredValues[2];
        var wikiRoot = configuredValues[3];

        // How many of the four paths are really set to a non-empty value.
        var configuredCount = configuredValues.Count(value => !string.IsNullOrWhiteSpace(value));

        // Not a single path: there is no learned endpoint profile, and this is today's regular behaviour.
        if (configuredCount == 0)
            return null;

        // A PART of the paths is set: this is an incomplete profile. Serving the state by halves is forbidden,
        // because then one of the three recipients would silently disappear from the composition.
        if (configuredCount != configuredValues.Length)
        {
            throw new ArgumentException(
                "Learned-domain serving profile is incomplete: all four state paths are required.");
        }

        // Three paths must be existing safe FILES of saved state.
        var selectorPath = NormalizeRequiredFile(
            selector,
            "Learned-domain selector checkpoint is required.");

        // The same rule for the state of the orchestration topic recipient.
        var orchestrationRecipientPath = NormalizeRequiredFile(
            orchestrationRecipient,
            "Learned-domain orchestration recipient checkpoint is required.");

        // The same rule for the state of the translation recipient.
        var translationRecipientPath = NormalizeRequiredFile(
            translationRecipient,
            "Learned-domain translation recipient checkpoint is required.");

        // The fourth path is an existing safe DIRECTORY of the real Wiki domain.
        var wikiDomainRoot = NormalizeRequiredDirectory(
            wikiRoot,
            "Learned-domain wiki root is required.");

        // The finished configuration is returned as an immutable record: it must not be changed after the resolution.
        return new LearnedDomainServingHostConfiguration(
            selectorPath,
            orchestrationRecipientPath,
            translationRecipientPath,
            wikiDomainRoot);
    }

    // The single owner of reading all four raw values of the profile, in the declared order:
    // the topic choice memory, the orchestration recipient, the translation recipient, the Wiki root.
    private static string?[] ReadAllConfiguredValues(
        string[] args,
        Func<string, string?> readEnvironment)
    {
        // The four raw values are read one at a time and by the same rule: the argument takes precedence over the environment.
        var selector = ReadConfigured(
            args,
            readEnvironment,
            SelectorCheckpointArgumentName,
            SelectorCheckpointEnvironmentName);

        // The same read for the orchestration topic recipient.
        var orchestrationRecipient = ReadConfigured(
            args,
            readEnvironment,
            OrchestrationRecipientCheckpointArgumentName,
            OrchestrationRecipientCheckpointEnvironmentName);

        // The same read for the translation recipient.
        var translationRecipient = ReadConfigured(
            args,
            readEnvironment,
            TranslationRecipientCheckpointArgumentName,
            TranslationRecipientCheckpointEnvironmentName);

        // The same read for the root of the Wiki domain.
        var wikiRoot = ReadConfigured(
            args,
            readEnvironment,
            WikiRootArgumentName,
            WikiRootEnvironmentName);

        // All four values are put into one list in the declared order: by it both
        // the configured flag and the completeness rule read one and the same sources.
        return [selector, orchestrationRecipient, translationRecipient, wikiRoot];
    }

    // Reading one configured value: first the startup arguments, then the environment variable.
    private static string? ReadConfigured(
        string[] args,
        Func<string, string?> readEnvironment,
        string argumentName,
        string environmentName)
    {
        // The flag that the value has already been set by an argument: passing it again is an unusable configuration.
        var configuredByCli = false;

        // The value itself, as long as it has not been found.
        string? configured = null;

        // The arguments are scanned in order; both forms adopted in the repository are supported.
        for (var index = 0; index < args.Length; index++)
        {
            // The current argument is parsed as is, without case conversion: the names are exact.
            var argument = args[index];

            // The first form: the argument name and the value as a separate next word.
            if (string.Equals(argument, argumentName, StringComparison.Ordinal))
            {
                // One and the same path twice is a contradictory configuration, not "the last one won".
                if (configuredByCli)
                    throw new ArgumentException($"{argumentName} was specified more than once.");

                // A name without a value is an unfinished configuration, not an empty path.
                if (index + 1 >= args.Length)
                    throw new ArgumentException($"{argumentName} requires a value.");

                // The value is taken as the next word, and the scan continues after it.
                configured = args[++index];

                // We mark that the path is set by an argument: the environment is now not read.
                configuredByCli = true;
                continue;
            }

            // The second form: the name and the value as one word with an equals sign.
            var assignmentPrefix = argumentName + "=";

            // A word without this prefix does not belong to the current path.
            if (!argument.StartsWith(assignmentPrefix, StringComparison.Ordinal))
                continue;

            // The same protection against passing a value twice as in the first form.
            if (configuredByCli)
                throw new ArgumentException($"{argumentName} was specified more than once.");

            // The value is the rest of the word after the equals sign.
            configured = argument[assignmentPrefix.Length..];

            // We mark the source: from here on the environment must not be read for this path.
            configuredByCli = true;
        }

        // The argument takes precedence over the environment; when there is no argument, the environment variable is read.
        return configuredByCli ? configured : readEnvironment(environmentName);
    }

    // Normalising and checking the path of an existing file of saved state.
    private static string NormalizeRequiredFile(string? path, string errorMessage)
    {
        // The full name is computed by the common rule: it also checks that the path is non-empty and absolute.
        var fullPath = NormalizeRequiredPath(path, errorMessage);

        // The file must exist: a state that does not exist cannot be served.
        EnsureExistingSafeFile(fullPath, errorMessage);

        // The checked path is returned in normalised form.
        return fullPath;
    }

    // Normalising and checking the path of an existing directory of the Wiki domain.
    private static string NormalizeRequiredDirectory(string? path, string errorMessage)
    {
        // The same common rules that a path is non-empty and absolute.
        var fullPath = NormalizeRequiredPath(path, errorMessage);

        // A volume root cannot be the domain root: this is certainly a foreign area.
        var volumeRoot = Path.TrimEndingDirectorySeparator(Path.GetPathRoot(fullPath) ?? string.Empty);

        // Path comparison is case-insensitive on Windows and verbatim on other systems.
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        // A match with the volume root is an unusable configuration.
        if (string.Equals(fullPath, volumeRoot, comparison))
            throw new ArgumentException(errorMessage);

        // The directory must exist and be safe along the whole chain of parents.
        EnsureExistingSafeDirectory(fullPath, errorMessage);

        // The checked path is returned in normalised form.
        return fullPath;
    }

    // The common part of both checks: not empty, no control characters, absolute, normalised.
    private static string NormalizeRequiredPath(string? path, string errorMessage)
    {
        // An empty path, a null character and control characters are an unusable configuration, not a working path.
        if (string.IsNullOrWhiteSpace(path) ||
            path.IndexOf('\0') >= 0 ||
            path.Any(char.IsControl))
        {
            throw new ArgumentException(errorMessage);
        }

        // Whitespace at the edges is trimmed: it comes from the shell and not from the person who configures.
        var trimmed = path.Trim();

        // A relative path would depend on the startup directory, so it is forbidden.
        if (!Path.IsPathFullyQualified(trimmed))
            throw new ArgumentException(errorMessage);

        // Path normalisation may itself refuse on an unusable string; the refusal is turned into a configuration one.
        try
        {
            // The trailing separator is trimmed so that path comparisons are unambiguous.
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(trimmed));
        }
        catch (Exception exception) when (IsNonFatalPathException(exception))
        {
            // A non-fatal normalisation refusal is an unusable configuration with the reason preserved.
            throw new ArgumentException(errorMessage, exception);
        }
    }

    // The check of an existing safe file: not a directory, not a reparse point, the chain is clean.
    private static void EnsureExistingSafeFile(string path, string errorMessage)
    {
        // File checks can throw non-fatal path exceptions; they are turned into configuration ones.
        try
        {
            // A missing file or a directory instead of a file is an unusable configuration.
            if (!File.Exists(path) || Directory.Exists(path))
                throw new ArgumentException(errorMessage);

            // The file attributes are read once; they show a substitution by a directory or a link.
            var attributes = File.GetAttributes(path);

            // A directory, a reparse point or an unsafe chain of parents is a refusal.
            if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0 ||
                !ExistingPathChainIsSafe(Path.GetDirectoryName(path)!))
            {
                throw new ArgumentException(errorMessage);
            }
        }
        catch (ArgumentException)
        {
            // An already named configuration refusal is carried over as is, without a second wrapping.
            throw;
        }
        catch (Exception exception) when (IsNonFatalPathException(exception))
        {
            // A non-fatal file system refusal is an unusable configuration with the reason preserved.
            throw new ArgumentException(errorMessage, exception);
        }
    }

    // The check of an existing safe directory: by the same rule as in the existing profile.
    private static void EnsureExistingSafeDirectory(string path, string errorMessage)
    {
        // The same non-fatal path exceptions are turned into a configuration refusal.
        try
        {
            // A missing directory or a file instead of a directory is an unusable configuration.
            if (!Directory.Exists(path) || File.Exists(path))
                throw new ArgumentException(errorMessage);

            // The directory attributes are read once.
            var attributes = File.GetAttributes(path);

            // A reparse point or an unsafe chain of parents is a refusal.
            if ((attributes & FileAttributes.ReparsePoint) != 0 ||
                !ExistingPathChainIsSafe(path))
            {
                throw new ArgumentException(errorMessage);
            }
        }
        catch (ArgumentException)
        {
            // An already named configuration refusal is carried over as is.
            throw;
        }
        catch (Exception exception) when (IsNonFatalPathException(exception))
        {
            // A non-fatal file system refusal is an unusable configuration with the reason preserved.
            throw new ArgumentException(errorMessage, exception);
        }
    }

    // The whole chain of existing parents is free of reparse points.
    private static bool ExistingPathChainIsSafe(string path)
    {
        // The ascent starts from the directory itself in normalised form.
        var current = new DirectoryInfo(Path.GetFullPath(path));

        // The ascent goes up to the volume root: every level must exist and must not be a link.
        while (current is not null)
        {
            // A nonexistent level of the chain is an unsafe path.
            if (!current.Exists)
                return false;

            // A reparse point at any level would lead the read into a foreign area.
            if ((current.Attributes & FileAttributes.ReparsePoint) != 0)
                return false;

            // Moving one level up; the volume root has no parent, and the ascent ends.
            current = current.Parent;
        }

        // The whole chain has been walked without findings: the path is safe.
        return true;
    }

    // Non-fatal path exceptions: the same list as in the existing profile of this server.
    private static bool IsNonFatalPathException(Exception exception)
        // These kinds of refusals mean an unusable path and not a breakdown of the environment.
        => exception is ArgumentException
            or IOException
            or NotSupportedException
            or PathTooLongException
            or UnauthorizedAccessException;
}
