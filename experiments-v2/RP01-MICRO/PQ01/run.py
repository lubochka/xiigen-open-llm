"""The wrapper of experiment POS-QUERY-SET-ONCE-01, the only owner of the experiment directory.

The order is strictly one: the claim of the root -> reading the pinned source and comparing the Git fingerprint ->
creating the "control" copy and the "change" copy with the only edit -> one build of each arm ->
one preparation of the sample -> a run of the "control" arm -> a run of the "change" arm -> the summary.
There are no repeats: an occupied directory or an existing claim stops the work without deleting other people's files.
"""

import difflib
import hashlib
import json
import os
import shutil
import subprocess
import sys
import time
import uuid
from datetime import datetime, timezone
from pathlib import Path

CORE = Path("C:/Projects/llm_mvp_core")                     # the root of the project, which is also the working directory of the children
H = CORE / "experiments-v2" / "RP01-MICRO" / "PQ01"         # the directory of the experiment
R = H / "results" / "attempt-0001"                          # the results directory of the only attempt
SRC = CORE / "12.SemanticCompiler" / "Translation" / "PatternClassifier.cs"
PINNED_COMMIT = "d962f95805ae0c9c4ef5b3f50f0f65b2a4109d19"  # the core commit pinned by the card
PINNED_BLOB = "4d7a4c6ba2c9bb84bc915adebf7bd818135ebeba"    # the Git fingerprint of the file pinned by the card
DOTNET = "C:/Program Files/dotnet/dotnet.exe"               # the only build and launch tool used
DLL_A = H / "A" / "bin" / "Release" / "net9.0" / "PosQueryRunner.dll"
DLL_B = H / "B" / "bin" / "Release" / "net9.0" / "PosQueryRunner.dll"
FIXTURE = H / "in" / "fixture.json"

# The first part of the only factor: the set of the query's bigrams is built once per whole Predict.
PATCH_1_OLD = """        if (_train.Count == 0) return PredictByRules(posSequence);
        return _train
            .OrderBy(t => SequenceDistance(posSequence, t.PosSeq))
"""
PATCH_1_NEW = """        if (_train.Count == 0) return PredictByRules(posSequence);
        // Единственный фактор опыта: набор биграмм запроса строится один раз на Predict,
        // а не заново на каждой обученной строке внутри сравнения.
        var queryBigrams = new HashSet<(int, int)>();
        for (int i = 0; i < posSequence.Length - 1; i++) queryBigrams.Add((posSequence[i], posSequence[i + 1]));
        return _train
            .OrderBy(t => SequenceDistance(queryBigrams, t.PosSeq))
"""

# The second part of the same factor: the distance accepts an already ready set and no longer assembles it itself.
PATCH_2_OLD = """    private static double SequenceDistance(int[] a, int[] b)
    {
        var bigramsA = new HashSet<(int, int)>();
        var bigramsB = new HashSet<(int, int)>();
        for (int i = 0; i < a.Length - 1; i++) bigramsA.Add((a[i], a[i + 1]));
        for (int i = 0; i < b.Length - 1; i++) bigramsB.Add((b[i], b[i + 1]));
"""
PATCH_2_NEW = """    private static double SequenceDistance(HashSet<(int, int)> bigramsA, int[] b)
    {
        var bigramsB = new HashSet<(int, int)>();
        for (int i = 0; i < b.Length - 1; i++) bigramsB.Add((b[i], b[i + 1]));
"""

RECEIPTS: list[dict] = []                                   # the receipts of all child processes


def utc() -> str:
    """A time mark in the universal form for all receipts."""
    return datetime.now(timezone.utc).isoformat()


def fail(code: str, detail: str) -> None:
    """A stop without deleting other people's files: the reason is printed and a non-zero code is returned."""
    print(f"{code}: {detail}", file=sys.stderr)
    sys.exit(3)


def git_blob_sha1(data: bytes) -> str:
    """The Git fingerprint of the content of a file, computed locally without calling git."""
    header = b"blob " + str(len(data)).encode("ascii") + b"\x00"
    return hashlib.sha1(header + data).hexdigest()


def sha256_bytes(data: bytes) -> str:
    """An ordinary fingerprint of the bytes for the raw artifacts of the experiment."""
    return hashlib.sha256(data).hexdigest()


def check_path_length(path: Path) -> None:
    """The card requires making sure in advance that every path being created is shorter than 240 characters."""
    if len(str(path)) >= 240:
        fail("PATH_TOO_LONG", str(path))


def create_new_text(path: Path, text: str) -> None:
    """Any write of the experiment is made only in the create mode; overwriting is forbidden."""
    check_path_length(path)
    with open(path, "x", encoding="utf-8", newline="\n") as handle:
        handle.write(text)


def run_child(name: str, args: list[str], timeout: int, log_path: Path) -> dict:
    """One child process without a visible window; its output and exit code are saved as a receipt."""
    check_path_length(log_path)
    flags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
    started = time.monotonic()
    try:
        done = subprocess.run(
            args, cwd=str(CORE), capture_output=True, text=True,
            timeout=timeout, creationflags=flags,
        )
        code, out, err, timed_out = done.returncode, done.stdout, done.stderr, False
    except subprocess.TimeoutExpired as expired:
        code, timed_out = None, True
        out = expired.stdout.decode("utf-8", "replace") if isinstance(expired.stdout, bytes) else (expired.stdout or "")
        err = expired.stderr.decode("utf-8", "replace") if isinstance(expired.stderr, bytes) else (expired.stderr or "")
    elapsed = time.monotonic() - started
    with open(log_path, "x", encoding="utf-8", newline="\n") as handle:
        handle.write(f"# {name}\n# utc={utc()}\n# args={args}\n# exit={code} timed_out={timed_out} elapsed_s={elapsed:.3f}\n")
        handle.write("--- stdout ---\n" + (out or "") + "\n--- stderr ---\n" + (err or "") + "\n")
    receipt = {"step": name, "exit_code": code, "timed_out": timed_out,
               "elapsed_s": round(elapsed, 3), "log": str(log_path), "utc": utc()}
    RECEIPTS.append(receipt)
    print(f"{name}: exit={code} timed_out={timed_out} elapsed={elapsed:.1f}s")
    if timed_out or code != 0:
        write_receipts()
        fail("CHILD_FAILED", f"{name} exit={code} timed_out={timed_out}; см. {log_path}")
    return receipt


def write_receipts() -> None:
    """The receipts of the processes are written even on a refusal, so that the launch stays analysable."""
    path = R / "process-receipts.json"
    if R.exists() and not path.exists():
        with open(path, "x", encoding="utf-8", newline="\n") as handle:
            json.dump({"wrapper_pid": os.getpid(), "receipts": RECEIPTS}, handle, ensure_ascii=False, indent=2)


def main() -> None:
    # Step 1. The only claim of the root: an occupied directory means someone else's work and an immediate refusal.
    if (H / "execution.claim").exists() or R.exists():
        fail("EXISTS_OR_UNKNOWN", f"{H / 'execution.claim'} или {R} уже существует")
    H.mkdir(parents=True, exist_ok=True)
    nonce = uuid.uuid4().hex
    wrapper_started = utc()
    try:
        create_new_text(H / "execution.claim",
                        f"nonce={nonce}\npid={os.getpid()}\nutc={wrapper_started}\ncard=POS-QUERY-SET-ONCE-01\n")
    except FileExistsError:
        fail("EXISTS_OR_UNKNOWN", "заявка корня создана другим владельцем")

    # Step 2. Reading the pinned source and comparing its Git fingerprint before any copy.
    if not SRC.exists():
        fail("SOURCE_DRIFT", f"закреплённый исходник отсутствует: {SRC}")
    source_bytes = SRC.read_bytes()
    actual_blob = git_blob_sha1(source_bytes)
    if actual_blob != PINNED_BLOB:
        fail("SOURCE_DRIFT", f"ожидался Git-отпечаток {PINNED_BLOB}, получен {actual_blob}")
    source_text = source_bytes.decode("utf-8")

    # Step 3. The "control" copy is the source file byte for byte; the "change" copy is the same one with the only edit.
    (H / "A" / "Native").mkdir(parents=True, exist_ok=True)
    (H / "B" / "Native").mkdir(parents=True, exist_ok=True)
    patched = source_text
    for old, new, tag in ((PATCH_1_OLD, PATCH_1_NEW, "predict"), (PATCH_2_OLD, PATCH_2_NEW, "distance")):
        if patched.count(old) != 1:
            fail("PATCH_ANCHOR_NOT_UNIQUE", f"участок {tag} встречается {patched.count(old)} раз")
        patched = patched.replace(old, new, 1)
    create_new_text(H / "A" / "Native" / "PatternClassifier.cs", source_text)
    create_new_text(H / "B" / "Native" / "PatternClassifier.cs", patched)

    # Step 4. One build per arm; after the edit the "control" source is not copied over the "change" one.
    R.mkdir(parents=True, exist_ok=False)
    (H / "in").mkdir(parents=True, exist_ok=True)
    run_child("build-A", [DOTNET, "build", str(H / "A" / "Runner.csproj"), "-c", "Release", "--nologo"],
              120, R / "build-A.log")
    run_child("build-B", [DOTNET, "build", str(H / "B" / "Runner.csproj"), "-c", "Release", "--nologo"],
              120, R / "build-B.log")

    # Step 5. One preparation of the sample: one native call of the generator, zero trainings and zero answers.
    run_child("prepare-fixture",
              [DOTNET, str(DLL_A), "prepare-fixture", "--out", str(FIXTURE), "--owner", nonce],
              30, R / "prepare.log")

    fixture_bytes = FIXTURE.read_bytes()
    fixture_hash = sha256_bytes(fixture_bytes)

    # Step 6. Two measuring arms, each in its own process and with its own training claim.
    run_child("run-A", [DOTNET, str(DLL_A), "run", "--arm", "A", "--fixture", str(FIXTURE),
                        "--out", str(R / "A"), "--owner", nonce], 60, R / "run-A.log")
    run_child("run-B", [DOTNET, str(DLL_B), "run", "--arm", "B", "--fixture", str(FIXTURE),
                        "--out", str(R / "B"), "--owner", nonce], 60, R / "run-B.log")

    arm_a = json.loads((R / "A" / "arm.json").read_text(encoding="utf-8"))
    arm_b = json.loads((R / "B" / "arm.json").read_text(encoding="utf-8"))

    # Step 7. The summary: the match of the answers and of the memory, the difference of the costs, the composition of the sample, the limits of the conclusion.
    answers_equal_before = arm_a["answers_before"] == arm_b["answers_before"]
    answers_equal_after = arm_a["answers_after"] == arm_b["answers_after"]
    memory_equal = (arm_a["memory_after_train"]["ordered_sha256"] == arm_b["memory_after_train"]["ordered_sha256"])
    memory_filled = (arm_a["memory_before_train"]["count"] == 0 and arm_a["memory_after_train"]["count"] == 128
                     and arm_b["memory_before_train"]["count"] == 0 and arm_b["memory_after_train"]["count"] == 128)

    constant_correct = arm_a["composition"]["constant_label_correct_over_exam"]
    distinct_after_a = arm_a["distinct_correct_classes_after"]
    distinct_after_b = arm_b["distinct_correct_classes_after"]

    learning_valid = (
        memory_filled
        and arm_a["wrong_before_correct_after"] >= 1
        and arm_b["wrong_before_correct_after"] >= 1
        and arm_a["correct_after"] > constant_correct
        and arm_b["correct_after"] > constant_correct
        and len(distinct_after_a) >= 2 and len(distinct_after_b) >= 2
    )

    alloc_after_a = arm_a["cost_after_panel"]["allocated_bytes"]
    alloc_after_b = arm_b["cost_after_panel"]["allocated_bytes"]
    hypothesis_supported = answers_equal_after and alloc_after_b < alloc_after_a

    per_row = []
    for row_a, row_b in zip(arm_a["rows"], arm_b["rows"]):
        per_row.append({
            "index": row_a["index"],
            "pos_sequence": row_a["pos_sequence"],
            "gold": row_a["gold"],
            "a_before": row_a["before"], "a_after": row_a["after"],
            "b_before": row_b["before"], "b_after": row_b["after"],
            "a_correct_before": row_a["correct_before"], "a_correct_after": row_a["correct_after"],
            "b_correct_before": row_b["correct_before"], "b_correct_after": row_b["correct_after"],
            "answers_match": row_a["before"] == row_b["before"] and row_a["after"] == row_b["after"],
        })

    costs = {
        "before_panel": {"A": arm_a["cost_before_panel"], "B": arm_b["cost_before_panel"]},
        "train": {"A": arm_a["cost_train"], "B": arm_b["cost_train"]},
        "after_panel": {"A": arm_a["cost_after_panel"], "B": arm_b["cost_after_panel"]},
        "peak_working_set_bytes": {"A": arm_a["peak_working_set_bytes"], "B": arm_b["peak_working_set_bytes"]},
        "deltas_b_minus_a": {
            "before_panel_allocated_bytes": arm_b["cost_before_panel"]["allocated_bytes"] - arm_a["cost_before_panel"]["allocated_bytes"],
            "after_panel_allocated_bytes": alloc_after_b - alloc_after_a,
            "train_allocated_bytes": arm_b["cost_train"]["allocated_bytes"] - arm_a["cost_train"]["allocated_bytes"],
            "after_panel_wall_ms": arm_b["cost_after_panel"]["wall_ms"] - arm_a["cost_after_panel"]["wall_ms"],
            "after_panel_cpu_ms": arm_b["cost_after_panel"]["cpu_ms"] - arm_a["cost_after_panel"]["cpu_ms"],
            "peak_working_set_bytes": arm_b["peak_working_set_bytes"] - arm_a["peak_working_set_bytes"],
        },
    }

    verdict = {
        "card": "POS-QUERY-SET-ONCE-01",
        "execution_status": "COMPLETED",
        "learning_validity": "VALID_FOR_NAMED_UNIT" if learning_valid else "LEARNING_COMPARISON_INVALID",
        "hypothesis_status": "SUPPORTED_FOR_NAMED_METRIC" if hypothesis_supported else "NOT_SUPPORTED",
        "named_metric": "allocated bytes of the 32-row trained-readout panel",
        "answers_equal_before": answers_equal_before,
        "answers_equal_after": answers_equal_after,
        "ordered_memory_equal": memory_equal,
        "memory_filled_0_to_128_both_arms": memory_filled,
        "correct_before": {"A": arm_a["correct_before"], "B": arm_b["correct_before"]},
        "correct_after": {"A": arm_a["correct_after"], "B": arm_b["correct_after"]},
        "delta_quality": {"A": arm_a["correct_after"] - arm_a["correct_before"],
                          "B": arm_b["correct_after"] - arm_b["correct_before"]},
        "difference_in_differences": (arm_b["correct_after"] - arm_b["correct_before"]) - (arm_a["correct_after"] - arm_a["correct_before"]),
        "constant_label": arm_a["composition"]["constant_label_train_majority"],
        "constant_label_correct_over_exam": constant_correct,
        "distinct_correct_classes_after": {"A": distinct_after_a, "B": distinct_after_b},
        "observed_metric_success": hypothesis_supported,
        "causal_attribution": "single fixed-order A->B pair; one factor in source, no repeated-run stability claim",
        "actual_counts": {
            "generate_examples_calls": 1,
            "train_calls": arm_a["budget_actual"]["train_calls"] + arm_b["budget_actual"]["train_calls"],
            "predict_calls": arm_a["budget_actual"]["predict_calls"] + arm_b["budget_actual"]["predict_calls"],
            "neural_updates": 0,
            "neural_generate_calls": 0,
            "warmup_calls": 0,
            "retry_calls": 0,
            "extra_hard_panel_calls": 0,
        },
        "unknown_fields": None,
    }

    source_manifest = {
        "pinned_core_commit": PINNED_COMMIT,
        "pinned_git_blob_sha1": PINNED_BLOB,
        "actual_git_blob_sha1": actual_blob,
        "source_path": str(SRC),
        "source_sha256": sha256_bytes(source_bytes),
        "arm_a_copy_sha256": sha256_bytes((H / "A" / "Native" / "PatternClassifier.cs").read_bytes()),
        "arm_b_copy_sha256": sha256_bytes((H / "B" / "Native" / "PatternClassifier.cs").read_bytes()),
        "host_program_sha256": sha256_bytes((H / "host" / "Program.cs").read_bytes()),
        "fixture_sha256": fixture_hash,
        "framework_description": arm_a["framework_description"],
        "dotnet_runtime_version": arm_a["dotnet_version"],
        "wrapper_started_utc": wrapper_started,
        "wrapper_pid": os.getpid(),
        "owner_nonce_recorded_in_claim": True,
    }

    diff_text = "".join(difflib.unified_diff(
        source_text.splitlines(keepends=True), patched.splitlines(keepends=True),
        fromfile="A/Native/PatternClassifier.cs", tofile="B/Native/PatternClassifier.cs"))

    budget = {
        "issued": {"generate_examples": 1, "train": 2, "row_presentations": 256,
                   "predict": 128, "neural_updates": 0, "warmup": 0, "retry": 0},
        "actual": verdict["actual_counts"],
    }

    create_new_text(R / "arms.json", json.dumps({"A": arm_a, "B": arm_b}, ensure_ascii=False, indent=2))
    create_new_text(R / "per-row.json", json.dumps(per_row, ensure_ascii=False, indent=2))
    create_new_text(R / "costs.json", json.dumps(costs, ensure_ascii=False, indent=2))
    create_new_text(R / "verdict.json", json.dumps(verdict, ensure_ascii=False, indent=2))
    create_new_text(R / "source-manifest.json", json.dumps(source_manifest, ensure_ascii=False, indent=2))
    create_new_text(R / "one-factor.diff", diff_text)
    create_new_text(R / "budget.json", json.dumps(budget, ensure_ascii=False, indent=2))
    create_new_text(R / "fixture.json", fixture_bytes.decode("utf-8"))
    create_new_text(R / "fixture-hash.json", json.dumps(
        {"path": str(FIXTURE), "sha256": fixture_hash, "rows": 160, "split": 128}, ensure_ascii=False, indent=2))
    write_receipts()

    print("verdict:", json.dumps({k: verdict[k] for k in
                                  ("execution_status", "learning_validity", "hypothesis_status")}, ensure_ascii=False))
    print("correct_before:", verdict["correct_before"], "correct_after:", verdict["correct_after"])
    print("after-panel allocated bytes A/B:", alloc_after_a, alloc_after_b,
          "delta:", costs["deltas_b_minus_a"]["after_panel_allocated_bytes"])


if __name__ == "__main__":
    main()
