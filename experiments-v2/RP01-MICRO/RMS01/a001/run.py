"""The only launch of experiment RMS-COORD-ALLOC-01.

The order is one and the same: a check of the prepared fingerprints, a refusal if
results/bin/obj already exist, one build, a common preparation paid for once, then two arms,
one process each. There are no repeats: any error ends the launch.
"""

import hashlib
import json
import shutil
import subprocess
import sys
import time
from pathlib import Path

root = Path(__file__).resolve().parent
host = root / "Runner.csproj"
artifact = root
result = Path("C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RMS01/a001/results")
experiment_id = "RMS-COORD-ALLOC-01"
jobs = [("A", "code-sign"), ("B", "code-sign")]
shared_root = Path("C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-coordinate/v1")
owner_nonce = "rms01-a001-producer"

BUILD_TIMEOUT = 180
PREPARE_TIMEOUT = 1200
ARM_TIMEOUT = 120
OUTER_DEADLINE = 1800


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def fail(stage: str, message: str, status: dict) -> None:
    status["stage"] = stage
    status["status"] = "FAILED"
    status["error"] = message
    if result.exists():
        (result / "status.json").write_text(json.dumps(status, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"{stage}_FAILED: {message}", file=sys.stderr)
    sys.exit(1)


def main() -> None:
    started = time.monotonic()
    status = {"experiment_id": experiment_id, "jobs": [name for name, _ in jobs], "no_auto_retry": True}

    manifest_path = root / "source-copy-manifest.json"
    if not manifest_path.exists():
        print("PREPARATION_FAILED: source-copy-manifest.json is missing", file=sys.stderr)
        sys.exit(1)
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))

    # We compare the prepared fingerprints once: a divergence means an unfinished preparation.
    mismatches = []
    for entry in manifest["files"]:
        target = root / entry["path"]
        if not target.exists():
            mismatches.append(f"{entry['path']}: missing")
        elif sha256(target) != entry["copied_sha256"]:
            mismatches.append(f"{entry['path']}: checksum differs")
    if mismatches:
        print("PREPARATION_FAILED: " + "; ".join(mismatches), file=sys.stderr)
        sys.exit(1)

    for existing in (result, root / "bin", root / "obj"):
        if existing.exists():
            print(f"BLOCKED_PATH_EXISTS: {existing}", file=sys.stderr)
            sys.exit(1)

    result.mkdir(exist_ok=False)
    shutil.copyfile(root / "one-factor.diff", result / "one-factor.diff")
    shutil.copyfile(manifest_path, result / "source-copy-manifest.json")

    # One build.
    build = subprocess.run(
        ["dotnet", "build", str(host), "-c", "Release", "--output", "bin",
         "-p:ImportDirectoryBuildProps=false", "-p:ImportDirectoryBuildTargets=false"],
        cwd=str(root), capture_output=True, text=True, timeout=BUILD_TIMEOUT)
    (result / "build.stdout").write_text(build.stdout, encoding="utf-8")
    (result / "build.stderr").write_text(build.stderr, encoding="utf-8")
    status["build_exit_code"] = build.returncode
    if build.returncode != 0:
        fail("BUILD", f"exit {build.returncode}; training not started", status)

    dll = root / "bin" / f"{experiment_id}.dll"

    # The common preparation is paid for once; a ready set is reused without training.
    bundle = shared_root / "bundle.json"
    if bundle.exists():
        status["shared_start"] = "REUSED_EXISTING_BUNDLE"
    else:
        prepare = subprocess.run(
            ["dotnet", str(dll), "prepare-shared", str(shared_root).replace("\\", "/"), owner_nonce],
            cwd=str(root), capture_output=True, text=True, timeout=PREPARE_TIMEOUT)
        (result / "prepare.stdout").write_text(prepare.stdout, encoding="utf-8")
        (result / "prepare.stderr").write_text(prepare.stderr, encoding="utf-8")
        status["prepare_exit_code"] = prepare.returncode
        if prepare.returncode != 0:
            fail("PREPARE", f"exit {prepare.returncode}; arms not issued", status)
        status["shared_start"] = "PRODUCED_HERE"

    published = json.loads(bundle.read_text(encoding="utf-8"))
    if published.get("status") != "COMPLETE" or not published.get("learning_qualified"):
        fail("PREPARE", "shared bundle is not COMPLETE and qualified; arms not issued", status)

    # Two arms, one process for each, in a fixed order.
    arm_results = []
    for arm, profile in jobs:
        arm_dir = result / arm
        arm_dir.mkdir(exist_ok=False)
        output = arm_dir / f"{profile}.json"
        run = subprocess.run(
            ["dotnet", str(dll), arm, profile, str(output).replace("\\", "/")],
            cwd=str(root), capture_output=True, text=True, timeout=ARM_TIMEOUT)
        (arm_dir / f"{profile}.stdout").write_text(run.stdout, encoding="utf-8")
        (arm_dir / f"{profile}.stderr").write_text(run.stderr, encoding="utf-8")
        record = {"arm": arm, "profile": profile, "exit_code": run.returncode}
        if output.exists():
            receipt = json.loads(output.read_text(encoding="utf-8"))
            record["actual_optimizer_steps"] = receipt["training"]["actual_optimizer_step"]
            record["actual_updates"] = receipt["training"]["updates"]
            record["diagnostic_forwards"] = receipt["budgetActual"]["diagnosticForwards"]
        else:
            record["actual_optimizer_steps"] = None
            record["actual_updates"] = None
            record["diagnostic_forwards"] = None
        arm_results.append(record)
        status["arms"] = arm_results
        if run.returncode != 0:
            fail("ARM", f"arm {arm} exit {run.returncode}; partial artifacts preserved", status)

    elapsed = time.monotonic() - started
    status["stage"] = "COMPLETED"
    status["status"] = "OK"
    status["elapsed_seconds"] = round(elapsed, 1)
    status["outer_deadline_seconds"] = OUTER_DEADLINE
    (result / "execution.json").write_text(json.dumps(status, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"RUN_DONE arms={len(arm_results)} elapsed={elapsed:.1f}s")


if __name__ == "__main__":
    main()
