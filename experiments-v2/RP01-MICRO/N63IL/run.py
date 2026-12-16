# The only external entry of the experiment about admitting a line that is too long.
# One sequence: ownership claim -> transfer of the sources -> one build
# -> arm A -> arm B -> summary. There are no repeats and no spare paths.
import hashlib
import json
import os
import shutil
import subprocess
import sys
import secrets
import time
from datetime import datetime, timezone

HOST = os.path.dirname(os.path.abspath(__file__))
REPO = "C:/Projects/llm_mvp_core"
# The second measurement after the correction goes into its own root and under its own
# claim: the first measurement is kept entirely and is not rewritten.
PASS = "fix" if "--pass" in sys.argv and sys.argv[sys.argv.index("--pass") + 1] == "fix" else "first"
SUFFIX = "" if PASS == "first" else "-after-fix"
RESULTS = os.path.join(HOST, "results" + SUFFIX)
CLAIM = os.path.join(HOST, "execution" + SUFFIX + ".claim")
LOGS = os.path.join(HOST, "logs" + SUFFIX)
SOURCE_PIN = "fb9175cc752d41e1cb525e0609b7c96140940217"
CL_SOURCE = os.path.join(REPO, "35.ExperimentsV2/Experiments/Rp01Micro/N63I/CL")
CL_MANIFEST = os.path.join(REPO, "35.ExperimentsV2/Experiments/Rp01Micro/N63I/source-manifest.json")
DEP_MANIFEST = os.path.join(REPO, "experiments-v2/RP01-MICRO/N63I/dependency-manifest.json")


def utc():
    return datetime.now(timezone.utc).isoformat()


def sha256_file(path):
    with open(path, "rb") as handle:
        return hashlib.sha256(handle.read()).hexdigest()


def stop(code, message):
    sys.stdout.write("%s %s\n" % (code, message))
    sys.exit(1)


def claim_or_refuse():
    # Any trace of a former attempt is a refusal. The old is neither deleted nor renamed.
    if os.path.exists(CLAIM) or os.path.exists(RESULTS):
        stop("ALREADY_ATTEMPTED", "claim or results already exist")
    nonce = secrets.token_hex(32)
    payload = json.dumps({
        "experiment": "N63-INGRESS-LENGTH-LEARNED-01",
        "pass": PASS,
        "ownerNonce": nonce,
        "processId": os.getpid(),
        "hostRoot": HOST.replace("\\", "/"),
        "resultsRoot": RESULTS.replace("\\", "/"),
        "sourcePin": SOURCE_PIN,
        "utc": utc(),
    }, ensure_ascii=False, indent=2)
    # An exclusive creation: a second owner will not appear.
    descriptor = os.open(CLAIM, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
    with os.fdopen(descriptor, "w", encoding="utf-8") as handle:
        handle.write(payload)
    os.makedirs(RESULTS, exist_ok=False)
    os.makedirs(LOGS, exist_ok=True)
    return nonce


def prepare(nonce):
    # Eighty-one copies of the unchanged library, each checked by fingerprint.
    with open(CL_MANIFEST, "r", encoding="utf-8-sig") as handle:
        manifest = json.load(handle)
    files = manifest["files"]
    if len(files) != 81:
        stop("SOURCE_OR_DEPENDENCY_DRIFT", "expected 81 library files, found %d" % len(files))
    copied = []
    for entry in files:
        relative = entry["path"]
        origin = os.path.join(CL_SOURCE, relative.replace("/", os.sep))
        if not os.path.exists(origin):
            stop("SOURCE_OR_DEPENDENCY_DRIFT", "missing source %s" % relative)
        target = os.path.join(HOST, "src", "CL", relative.replace("/", os.sep))
        os.makedirs(os.path.dirname(target), exist_ok=True)
        shutil.copyfile(origin, target)
        digest = sha256_file(target)
        if not digest.startswith(entry["copySha256"][:48]):
            stop("SOURCE_OR_DEPENDENCY_DRIFT", "copy hash differs for %s" % relative)
        copied.append({"path": relative, "sha256": digest})

    # Twenty-nine ready assemblies of the boundary, each checked by fingerprint.
    with open(DEP_MANIFEST, "r", encoding="utf-8-sig") as handle:
        dependencies = json.load(handle)
    assemblies = dependencies["assemblies"]
    if len(assemblies) != 29:
        stop("SOURCE_OR_DEPENDENCY_DRIFT", "expected 29 assemblies, found %d" % len(assemblies))
    os.makedirs(os.path.join(HOST, "deps"), exist_ok=True)
    deps = []
    for item in assemblies:
        if item["file"] in ("ContinuousLearning.dll", "Rp01SimulationDpo.dll"):
            stop("SOURCE_OR_DEPENDENCY_DRIFT", "excluded assembly present: %s" % item["file"])
        if not os.path.exists(item["path"]):
            stop("SOURCE_OR_DEPENDENCY_DRIFT", "missing dependency %s" % item["file"])
        if sha256_file(item["path"]) != item["sha256"]:
            stop("SOURCE_OR_DEPENDENCY_DRIFT", "dependency hash differs: %s" % item["file"])
        target = os.path.join(HOST, "deps", item["file"])
        shutil.copyfile(item["path"], target)
        deps.append({"file": item["file"], "sha256": item["sha256"],
                     "assemblyName": item["assemblyName"], "version": item["version"]})

    # The lists of files and references are assembled from verified passports, without patterns.
    lines = ["<Project>", "  <ItemGroup>"]
    for entry in copied:
        lines.append('    <Compile Include="$(MSBuildThisFileDirectory)src/CL/%s" />' % entry["path"])
    lines += ["  </ItemGroup>", "</Project>", ""]
    with open(os.path.join(HOST, "Sources.ContinuousLearning.props"), "w",
              encoding="utf-8", newline="") as handle:
        handle.write("\n".join(lines))

    lines = ["<Project>", "  <ItemGroup>"]
    for entry in deps:
        lines.append('    <Reference Include="%s">' % entry["assemblyName"])
        lines.append('      <HintPath>$(MSBuildThisFileDirectory)deps/%s</HintPath>' % entry["file"])
        lines.append('      <Private>true</Private>')
        lines.append('    </Reference>')
    lines += ["  </ItemGroup>", "</Project>", ""]
    with open(os.path.join(HOST, "References.props"), "w",
              encoding="utf-8", newline="") as handle:
        handle.write("\n".join(lines))

    fixture = os.path.join(HOST, "fixtures", "ingress-length.json")
    receipts = {
        "experiment": "N63-INGRESS-LENGTH-LEARNED-01",
        "ownerNonce": nonce,
        "sourcePin": SOURCE_PIN,
        "librarySources": len(copied),
        "sources": copied,
        "dependencies": deps,
        "fixture": {"path": "fixtures/ingress-length.json", "sha256": sha256_file(fixture)},
        "module": {"path": "host/SftAcceptedParent.cs",
                   "sha256": sha256_file(os.path.join(HOST, "host", "SftAcceptedParent.cs"))},
        "program": {"path": "host/Program.cs",
                    "sha256": sha256_file(os.path.join(HOST, "host", "Program.cs"))},
        "python": sys.executable,
        "pythonVersion": sys.version.split()[0],
        "utc": utc(),
    }
    with open(os.path.join(RESULTS, "study.json"), "w", encoding="utf-8") as handle:
        json.dump(receipts, handle, ensure_ascii=False, indent=2)
    print("PREPARE_OK sources=%d dependencies=%d" % (len(copied), len(deps)))


def stage(name, argv, timeout, env=None):
    out = os.path.join(LOGS, "%s.out.log" % name)
    err = os.path.join(LOGS, "%s.err.log" % name)
    started = time.time()
    try:
        completed = subprocess.run(argv, shell=False, capture_output=True,
                                   text=True, timeout=timeout, env=env)
    except subprocess.TimeoutExpired as expired:
        with open(out, "w", encoding="utf-8") as handle:
            handle.write((expired.stdout or b"").decode("utf-8", "replace")
                         if isinstance(expired.stdout, bytes) else (expired.stdout or ""))
        stop("STAGE_TIMEOUT", name)
        return None
    with open(out, "w", encoding="utf-8") as handle:
        handle.write(completed.stdout)
    with open(err, "w", encoding="utf-8") as handle:
        handle.write(completed.stderr)
    elapsed = time.time() - started
    if completed.returncode != 0:
        print("STAGE_FAILED %s exit=%d (%.1fs)" % (name, completed.returncode, elapsed))
        print(completed.stdout[-1500:])
        print(completed.stderr[-1500:])
        sys.exit(1)
    print("STAGE_OK %s (%.1fs)" % (name, elapsed))
    return completed.stdout


def main():
    nonce = claim_or_refuse()
    prepare(nonce)

    stage("build", ["dotnet", "build", os.path.join(HOST, "host", "Runner.csproj"),
                    "-c", "Release", "--nologo"], 240)

    env = dict(os.environ)
    env["N63IL_OWNER_NONCE"] = nonce
    dll = os.path.join(HOST, "host", "bin", "Release", "net9.0", "Runner.dll")
    if not os.path.exists(dll):
        stop("BUILD_OUTPUT_MISSING", dll)
    for arm in ("A", "B"):
        stage("arm-%s" % arm,
              ["dotnet", dll, "--arm", arm, "--out", os.path.join(RESULTS, arm),
               "--claim", os.path.basename(CLAIM)],
              120, env)

    summarize()
    print("N63IL_RUN_COMPLETE")


def summarize():
    # The summary reads only what is written; the model is neither loaded nor called.
    arms = {}
    for arm in ("A", "B"):
        path = os.path.join(RESULTS, arm, "arm-result.json")
        if not os.path.exists(path):
            stop("ARM_RESULT_MISSING", path)
        with open(path, "r", encoding="utf-8") as handle:
            arms[arm] = json.load(handle)

    a, b = arms["A"], arms["B"]
    parent_used = (
        a["parent"]["manifestSha256"] == b["parent"]["manifestSha256"]
        and a["parent"]["modelStateSha256"] == b["parent"]["modelStateSha256"]
        and a["parent"]["optimizerStepAtStart"] == 1000
        and b["parent"]["optimizerStepAtStart"] == 1000)

    admission_repaired = (
        a["training"]["updatesPerformed"] == 0
        and not a["state"]["changed"]
        and b["training"]["updatesPerformed"] > 0
        and b["admission"]["deferred"] == 100)

    before = b["panelBefore"]["trainResponseCorrectTokens"]
    after = b["panelAfter"]["trainResponseCorrectTokens"]
    a_after = a["panelAfter"]["trainResponseCorrectTokens"]
    nll_before = b["panelBefore"]["trainResponseNllMean"]
    nll_after = b["panelAfter"]["trainResponseNllMean"]

    if before == 0 and after == 0:
        learning = "LEARNING_VERDICT_INVALID_ZERO_TO_ZERO"
    elif after > before and after > a_after:
        learning = "LEARNING_IMPROVED_PARTIAL"
    elif after == before and nll_after < nll_before:
        learning = "LOSS_MOVED_WITHOUT_ACCURACY_GAIN"
    else:
        learning = "NO_MEASURED_TOKEN_GAIN"

    verdict = {
        "experiment": "N63-INGRESS-LENGTH-LEARNED-01",
        "PARENT_USED": parent_used,
        "ADMISSION_REPAIRED": admission_repaired,
        "learningVerdict": learning,
        "armA": {
            "admitted": a["admission"]["admitted"], "deferred": a["admission"]["deferred"],
            "trainSucceeded": a["training"]["succeeded"],
            "errorCode": a["training"]["errorCode"],
            "updates": a["training"]["updatesPerformed"],
            "stateChanged": a["state"]["changed"],
            "trainResponseCorrectTokens": [a["panelBefore"]["trainResponseCorrectTokens"],
                                           a["panelAfter"]["trainResponseCorrectTokens"]],
            "trainResponseTargets": a["panelAfter"]["trainResponseTargets"],
            "trainResponseNllMean": [a["panelBefore"]["trainResponseNllMean"],
                                     a["panelAfter"]["trainResponseNllMean"]],
            "exactRows": [a["panelBefore"]["trainRowsWithExactResponse"],
                          a["panelAfter"]["trainRowsWithExactResponse"]],
        },
        "armB": {
            "admitted": b["admission"]["admitted"], "deferred": b["admission"]["deferred"],
            "trainSucceeded": b["training"]["succeeded"],
            "errorCode": b["training"]["errorCode"],
            "updates": b["training"]["updatesPerformed"],
            "stateChanged": b["state"]["changed"],
            "trainResponseCorrectTokens": [before, after],
            "trainResponseTargets": b["panelAfter"]["trainResponseTargets"],
            "trainResponseNllMean": [nll_before, nll_after],
            "exactRows": [b["panelBefore"]["trainRowsWithExactResponse"],
                          b["panelAfter"]["trainRowsWithExactResponse"]],
        },
        "cost": {
            "armA": a["cost"], "armB": b["cost"],
            "note": "Отказ без обновлений и двести обновлений — разная работа; это не ускорение.",
        },
        "utc": utc(),
    }
    with open(os.path.join(RESULTS, "verdict.json"), "w", encoding="utf-8") as handle:
        json.dump(verdict, handle, ensure_ascii=False, indent=2)

    rows = []
    for arm in ("A", "B"):
        for phase in ("panelBefore", "panelAfter"):
            for row in arms[arm][phase]["rows"]:
                rows.append({"arm": arm, "phase": arms[arm][phase]["phase"], **{
                    k: row[k] for k in ("id", "split", "file", "encodedLength")},
                    "responseTop1Correct": row["score"]["ResponseTop1Correct"],
                    "responseTargetCount": row["score"]["ResponseTargetCount"],
                    "responseNllMean": row["score"]["ResponseNllMean"],
                    "responseGoldMeanRank": row["score"]["ResponseGoldMeanRank"],
                    "teacherForcedResponseExact": row["score"]["TeacherForcedResponseExact"]})
            for row in arms[arm][phase]["notScored"]:
                rows.append({"arm": arm, "phase": arms[arm][phase]["phase"], **row})
    with open(os.path.join(RESULTS, "per-row.json"), "w", encoding="utf-8") as handle:
        json.dump(rows, handle, ensure_ascii=False, indent=2)

    counters = {
        "trainAsyncCalls": 2,
        "optimizerUpdates": a["training"]["updatesPerformed"] + b["training"]["updatesPerformed"],
        "scoringForward": sum(arms[arm][phase]["measuredRows"]
                              for arm in ("A", "B") for phase in ("panelBefore", "panelAfter")),
        "ceiling": {"trainAsync": 2, "optimizerUpdates": 200, "scoringForward": 20},
        "generate": 0, "dpoPairs": 0, "teacherCalls": 0, "tokenizerTraining": 0,
    }
    with open(os.path.join(RESULTS, "counters.json"), "w", encoding="utf-8") as handle:
        json.dump(counters, handle, ensure_ascii=False, indent=2)

    with open(os.path.join(RESULTS, "parent-selection.json"), "w", encoding="utf-8") as handle:
        json.dump({"armA": a["parent"], "armB": b["parent"], "identical": parent_used},
                  handle, ensure_ascii=False, indent=2)
    with open(os.path.join(RESULTS, "arms.json"), "w", encoding="utf-8") as handle:
        json.dump({"armA": a["admission"], "armB": b["admission"]},
                  handle, ensure_ascii=False, indent=2)

    print("SUMMARY_OK parent_used=%s admission_repaired=%s learning=%s updates=%d/%d" % (
        parent_used, admission_repaired, learning,
        a["training"]["updatesPerformed"], b["training"]["updatesPerformed"]))


if __name__ == "__main__":
    main()
