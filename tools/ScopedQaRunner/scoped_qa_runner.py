"""Fail-closed discovery for one explicitly assigned native QA scope.

This entry point never starts a test run or training. Successful discovery is
only permission to proceed to the separately assigned exact test invocation.
Preparation that exhausts the deadline fails before the discovery process starts.
An already-started process that outlives the deadline remains unresolved.
"""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys


FATAL = re.compile(
    r"(?:Is)?Aborted[\"']?\s*[:=]\s*true|TotalTests[\"']?\s*[:=]\s*-1\b|"
    r"TestPlatformException|SocketException|Failed to discover tests|"
    r"Test (?:Run|Discovery) Aborted|TpTrace Error:", re.IGNORECASE)
FQN = re.compile(r"[A-Za-z_]\w*(?:\.[A-Za-z_]\w*){2,}")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8-sig")


def required_names(path: Path) -> list[str]:
    names = json.loads(read(path))
    if (not isinstance(names, list) or not names or
            any(not isinstance(n, str) or not FQN.fullmatch(n) for n in names) or
            len(set(names)) != len(names)):
        raise ValueError("Required identities must be a nonempty unique list of exact Fact FQNs")
    return names


def qualify(console: str, diagnostics: list[str], process_exit: int | None,
            required: list[str], terminal: bool) -> dict:
    # Whole console rows only: an echoed filter/command or a diagnostic mention
    # of a name is not a discovered identity.
    found = sorted({line.strip() for line in console.splitlines()
                    if FQN.fullmatch(line.strip())})
    failures = [line for text in [console, *diagnostics]
                for line in text.splitlines() if FATAL.search(line)]
    missing = sorted(set(required) - set(found))
    passed = terminal and process_exit == 0 and not failures and not missing
    return {"verdict": "DISCOVERY_PASSED" if passed else "DISCOVERY_FAILED",
            "terminal": terminal, "processExit": process_exit,
            "guardExit": 0 if passed else 1, "required": required,
            "discovered": found, "missing": missing, "fatalEvidence": failures,
            "modelUpdates": 0, "nativeTestsExecuted": 0}


def fingerprint(path: Path) -> dict:
    data = path.read_bytes()
    return {"path": str(path.resolve()), "bytes": len(data),
            "sha256": hashlib.sha256(data).hexdigest()}


def emit(path: Path, value: dict) -> None:
    # Existing receipts are immutable; callers choose a new evidence directory.
    with path.open("x", encoding="utf-8") as stream:
        json.dump(value, stream, ensure_ascii=False, indent=2)
        stream.write("\n")


def validate(args) -> int:
    names = required_names(args.required)
    raw_exit = read(args.exit_file).strip()
    process_exit = int(raw_exit) if re.fullmatch(r"-?\d+", raw_exit) else None
    result = qualify(read(args.console), [read(p) for p in args.diag],
                     process_exit, names, args.terminal)
    result["evidence"] = [fingerprint(p) for p in
                          [args.console, args.exit_file, args.required, *args.diag]]
    emit(args.output, result)
    print(json.dumps({k: result[k] for k in
                      ["verdict", "processExit", "guardExit", "missing"]}))
    return result["guardExit"]


def discover(args) -> int:
    names = required_names(args.required)
    deadline = datetime.fromisoformat(args.deadline.replace("Z", "+00:00"))
    if deadline.tzinfo is None or deadline <= datetime.now(timezone.utc):
        raise ValueError("A future absolute timezone-aware deadline is required")
    # Reject stale inputs or binaries before executing --no-build.
    checked = []
    for manifest, key in [(args.sources, "inputs"), (args.assemblies, "assemblies")]:
        entries = json.loads(read(manifest))[key]
        if not entries:
            raise ValueError("Empty build binding: " + str(manifest))
        for entry in entries:
            current = fingerprint(args.repo / entry["path"])
            if current["sha256"].lower() != entry["sha256"].lower():
                raise ValueError("Stale build binding: " + current["path"])
            checked.append(current)
    args.evidence.mkdir(parents=True, exist_ok=False)
    command = ["dotnet", "test", "Tests/LlmFromScratch.Tests.csproj", "-c", "Release",
               "--no-build", "--no-restore", "--list-tests", "--filter",
               "|".join("FullyQualifiedName=" + n for n in names), "--diag",
               str(args.evidence / "discovery.diag.log")]
    receipt = {"owner": args.owner, "deadlineUtc": deadline.isoformat(),
               "startedUtc": datetime.now(timezone.utc).isoformat(),
               "command": command, "cwd": str(args.repo), "required": names,
               "buildBindings": checked, "modelUpdates": 0,
               "runner": fingerprint(Path(__file__)),
               "bindingScope": "Enumerated input and assembly identities only; source inventory completeness must be established by the work order",
               "sourceHead": subprocess.check_output(
                   ["git", "-C", str(args.repo), "rev-parse", "HEAD"], text=True).strip()}
    emit(args.evidence / "invocation.json", receipt)
    with (args.evidence / "discovery.console.txt").open("w", encoding="utf-8") as output:
        if deadline <= datetime.now(timezone.utc):
            raise ValueError("Discovery deadline expired before process start")
        process = subprocess.Popen(command, cwd=args.repo, stdout=output,
                                   stderr=subprocess.STDOUT)
        emit(args.evidence / "process.json", {"pid": process.pid, **receipt})
        print("discovery pid=" + str(process.pid), flush=True)
        while process.poll() is None:
            remaining = (deadline - datetime.now(timezone.utc)).total_seconds()
            if remaining <= 0:
                # Do not silently equate cancelled waiting with process exit.
                emit(args.evidence / "unresolved.json", {
                    "verdict": "DISCOVERY_UNKNOWN", "pid": process.pid,
                    "terminal": False, "owner": args.owner,
                    "reason": "deadline expired; inspect the owned process before retry"})
                print("deadline expired; owned process remains unresolved", flush=True)
                return 124
            try:
                process.wait(timeout=min(remaining, 30))
            except subprocess.TimeoutExpired:
                print("waiting for owned discovery pid=" + str(process.pid), flush=True)
    (args.evidence / "discovery.exit.txt").write_text(str(process.returncode), encoding="utf-8")
    diagnostics = sorted(args.evidence.glob("discovery.diag*.log"))
    result = qualify(read(args.evidence / "discovery.console.txt"),
                     [read(p) for p in diagnostics], process.returncode, names, True)
    # Detect a concurrent source/binary change during discovery too.
    changed = [x["path"] for x in checked if fingerprint(Path(x["path"]))["sha256"] != x["sha256"]]
    if changed:
        result.update(verdict="DISCOVERY_FAILED", guardExit=1, changedBindings=changed)
    result.update(endedUtc=datetime.now(timezone.utc).isoformat(), pid=process.pid,
                  owner=args.owner, diagnostics=[fingerprint(p) for p in diagnostics])
    emit(args.evidence / "discovery.receipt.json", result)
    print(json.dumps({k: result[k] for k in ["verdict", "processExit", "guardExit", "missing"]}))
    return result["guardExit"]


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="mode", required=True)
    check = commands.add_parser("validate-discovery")
    for name in ["console", "exit-file", "required", "output"]:
        check.add_argument("--" + name, type=Path, required=True)
    check.add_argument("--diag", type=Path, action="append", default=[])
    check.add_argument("--terminal", action="store_true")
    run = commands.add_parser("discover")
    for name in ["repo", "required", "evidence", "sources", "assemblies"]:
        run.add_argument("--" + name, type=Path, required=True)
    run.add_argument("--owner", required=True)
    run.add_argument("--deadline", required=True)
    args = parser.parse_args()
    try:
        return validate(args) if args.mode == "validate-discovery" else discover(args)
    except (OSError, ValueError, KeyError, subprocess.SubprocessError) as error:
        print("DISCOVERY_FAILED: " + str(error), file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
