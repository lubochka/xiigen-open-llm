"""Aggregate only existing A/B receipts, then apply the frozen P125 scorer."""
import argparse, hashlib, json, pathlib, subprocess
p = argparse.ArgumentParser()
p.add_argument("--root", required=True)
args = p.parse_args()
root = pathlib.Path(args.root)
out = root / "result"
def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))
def write(name, data):
    (out / name).write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
if (out / "comparison.json").exists():
    raise SystemExit("BLOCKED_EXISTING_COMPARISON; preserve it; no automatic retry.")
with (out / "comparison.claim").open("xb") as claim:
    claim.write(b"one comparison; no repeat")
arms = {}
for arm in ("A", "B"):
    d = out / arm
    if not (d / "completion.json").is_file():
        raise SystemExit("PARTIAL_NO_COMPLETE_COMPARISON: missing " + str(d / "completion.json"))
    arms[arm] = {
        "raw":read(d / "raw-outputs.json"), "states":read(d / "state-receipts.json"),
        "train":read(d / "training.json"), "completion":read(d / "completion.json")
    }
    if len(arms[arm]["raw"]) != 48 or arms[arm]["completion"]["memoryTrainingCalls"] != 1:
        raise SystemExit("BLOCKED_COUNT_MISMATCH")
raw = arms["A"]["raw"] + arms["B"]["raw"]
manifest = read(root / "manifest.json")
for entry in manifest["dataFiles"]:
    source = root / "data" / entry["name"]
    if hashlib.sha256(source.read_bytes()).hexdigest() != entry["sha256"]:
        raise SystemExit("BLOCKED_FROZEN_DATA: " + str(source))
for entry in manifest["hostFiles"]:
    if hashlib.sha256((root / entry["path"]).read_bytes()).hexdigest() != entry["sha256"]:
        raise SystemExit("BLOCKED_HOST_IDENTITY: " + entry["path"])
# The scorer reads these result-root copies; verify their actual bytes too.
for name in ("panel-gold.json", "eval-inputs.json"):
    expected = next(e["sha256"] for e in manifest["dataFiles"] if e["name"] == name)
    if hashlib.sha256((out / name).read_bytes()).hexdigest() != expected:
        raise SystemExit("BLOCKED_SCORER_INPUT: " + name)
write("raw-outputs.json", raw)
write("completion.json", {"status":"TWO_NATIVE_ARMS_COMPLETED","ordinaryFlowCalls":96,
      "memoryTrainingCalls":2,"lessons":16,"neuralUpdates":0,"coldLoads":0})
# The exact frozen assess()/gold is called only after all native outputs exist.
subprocess.run(["node", str(out / "score.cjs")], check=True)
semantic_fields = ("success","errorCode","actual","verdict","selectedFlow","adapterId","metrics","warnings")
def state(arm, label):
    return next(s for s in arms[arm]["states"] if s["label"] == label)
def pair_row(arm, phase, key):
    return next(r for r in arms[arm]["raw"] if r["phase"]==phase and r["id"]==key)
panels = read(root / "data" / "eval-inputs.json")["cases"]
different = []
for phase in ("before","after"):
    for case in panels:
        a, b = pair_row("A",phase,case["id"]), pair_row("B",phase,case["id"])
        changed = [f for f in semantic_fields if a.get(f) != b.get(f)]
        if changed:
            different.append({"phase":phase,"id":case["id"],"fields":changed,"A":a,"B":b})
fields = ("trainingThreadAllocatedBytes","trainingProcessAllocatedBytes","trainingWallMs",
          "trainingCpuMs","gc0","gc1","gc2")
deltas = []
for metric in fields:
    a, b = arms["A"]["train"][metric], arms["B"]["train"][metric]
    deltas.append({"metric":metric,"A":a,"B":b,"delta_B_minus_A":b-a,
                   "relativeReduction":(a-b)/a if a else None,
                   "observedUsefulDirection": b < a,
                   "attribution":"PENDING_VALIDITY_CHECK"})
summary = read(out / "score-summary.json")
after = {a:next(s for s in summary["summary"] if s["arm"]==a and s["phase"]=="after" and s["bucket"]=="all")
         for a in ("A","B")}
score_fields = ("correct","answered","acceptedWrong","actionErrors","objectErrors","polarityErrors",
                "quantityErrors","secondObjectErrors","questionErrors","safeEdges")
score_deltas = [{"metric":k,"A":after["A"][k],"B":after["B"][k],
                 "delta_B_minus_A":after["B"][k]-after["A"][k]} for k in score_fields]
def delta(after_value, before_value):
    return None if after_value is None or before_value is None else after_value - before_value
four_state_quality = []
for bucket in ("all","exact","near","composition","edge"):
    for metric in (*score_fields,"correctOverAll","correctOverAnswered","coverage"):
        values = {}
        for arm in ("A","B"):
            for phase, suffix in (("before","0"),("after","1")):
                row = next(s for s in summary["summary"] if s["arm"]==arm and s["phase"]==phase and s["bucket"]==bucket)
                values[arm+suffix] = row[metric]
        da, db = delta(values["A1"],values["A0"]), delta(values["B1"],values["B0"])
        four_state_quality.append({"bucket":bucket,"metric":metric,**values,"deltaA":da,"deltaB":db,
                                   "differenceInDeltas":delta(db,da)})
comparisons = {
    "initialStateEqual":state("A","initial")["canonicalSha256"]==state("B","initial")["canonicalSha256"],
    "trainedStateEqual":state("A","trained")["canonicalSha256"]==state("B","trained")["canonicalSha256"],
    "beforeOutputsChangedState":{a:state(a,"initial")["canonicalSha256"]!=state(a,"before")["canonicalSha256"] for a in arms},
    "afterOutputsChangedState":{a:state(a,"trained")["canonicalSha256"]!=state(a,"after")["canonicalSha256"] for a in arms},
    "beforeOutputsChangedMemory":{a:state(a,"initial")["memorySha256"]!=state(a,"before")["memorySha256"] for a in arms},
    "afterOutputsChangedMemory":{a:state(a,"trained")["memorySha256"]!=state(a,"after")["memorySha256"] for a in arms},
    "realMemoryChanged":{a:state(a,"before")["memorySha256"]!=state(a,"trained")["memorySha256"] for a in arms},
    "frozenOtherOwnersChanged":{a:state(a,"before")["frozenNonExecutorSha256"]!=state(a,"trained")["frozenNonExecutorSha256"] for a in arms},
    "outputDifferences":different
}
valid = (comparisons["initialStateEqual"] and comparisons["trainedStateEqual"] and
         all(comparisons["realMemoryChanged"].values()) and not different and
         not any(comparisons["beforeOutputsChangedState"].values()) and
         not any(comparisons["afterOutputsChangedState"].values()) and
         not any(comparisons["frozenOtherOwnersChanged"].values()) and
         all(arms[a]["train"]["sameManagedThread"] for a in arms))
for row in deltas:
    row["attribution"] = ("INVALID_COMPARISON" if not valid else
        "SUPPORTED_IN_THIS_PAIRED_RUN" if row["metric"] in ("trainingThreadAllocatedBytes","trainingProcessAllocatedBytes")
        else "NOT_ESTABLISHED")
write("comparison.json", {"status":"MEASURED_LOCAL_COMPARISON","experiment":"JSON-OPTIONS-REUSE-01",
      "domain":"Translation EN_RU technical synthetic P125 fixture",
      "comparisons":comparisons,"exactOptimizationSupported":valid,
      "costDeltas":deltas,"afterOnlyQualityDeltas":score_deltas,"fourStateQuality":four_state_quality,
      "successRule":"Every measured beneficial metric delta is a success on that metric/domain; all regressions alongside.",
      "promotion":"CANDIDATE_ONLY_USER_DECISION","wallTimeAttribution":"NOT_ESTABLISHED" if valid else "INVALID_COMPARISON",
      "limits":"Two cold processes, A then B, one batch8 each; no warmup, repeat, reverse order or confidence interval."})
print("Recorded comparison.json; no further native calls; write one Russian report, then registry NEXT.")


