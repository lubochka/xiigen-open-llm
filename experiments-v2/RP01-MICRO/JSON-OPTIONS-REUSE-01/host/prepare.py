"""Prepare only the isolated JSON-OPTIONS-REUSE-01 experiment; never train."""
import argparse, difflib, hashlib, json, pathlib, shutil, subprocess
PIN = "66947785d1318f7cbbc88118f3156cdc75001e16"
SOURCE = {
"TranslationMachine.cs":"fd0e736de3739236b4dde2d6b9d000f5ebae8416",
"TranslationTrainedUnits.cs":"1742abfc9fb617dfc66e4d618e0c169da01a6ccc",
"TranslationUnitContracts.cs":"0f88d0d9cc3a62d2b2f8b0b9321142a4a4c1b0d8",
"TranslationContracts.cs":"9ccff62783661fab24131e206b42280fe4cdc063",
"TranslationCheckpointContracts.cs":"3879805b0504df7718adb2760e86aa6b4c3b13ab",
"TranslationDirectionAdapters.cs":"ce139d39cfab36b7e919c31398cacde225b952d5",
"TranslationRoutingFlow.cs":"ae9da139a68b9e6d6cfd655425b0327053e06f0d",
"TranslationSemanticTokenizer.cs":"ee6d81c7933fa33a9c57a2111990019ec55e5dab",
"TranslationMemorySourceLaw.cs":"ba841f4f1839d504444d214feb73c80a4cc24f32",
}
DATA_ROOT = "docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/"
a = argparse.ArgumentParser()
a.add_argument("--repo", required=True)
a.add_argument("--out", required=True)
args = a.parse_args()
repo, out = pathlib.Path(args.repo), pathlib.Path(args.out)
assets = pathlib.Path(__file__).resolve().parent
if out.exists():
    raise SystemExit("BLOCKED_EXISTING_OUTPUT: preserve it; no delete, overwrite or automatic retry.")
native = repo / "27.TranslationDomain/bin/Release/net9.0"
for name in ("27.TranslationDomain.dll", "27.TranslationDomain.pdb"):
    if not (native / name).is_file():
        raise SystemExit("BLOCKED_ENVIRONMENT: missing existing native " + str(native / name))
for name in ("Program.cs", "compare.py", "run.py"):
    if not (assets / name).is_file():
        raise SystemExit("BLOCKED_PREPARATION: exact authored asset missing: " + name)
def git(*items):
    return subprocess.check_output(["git", "-C", str(repo), *items])
def sha(b):
    return hashlib.sha256(b).hexdigest()
def blob(b):
    return hashlib.sha1(b"blob " + str(len(b)).encode() + b"\0" + b).hexdigest()
source = {}
for name, expected in SOURCE.items():
    data = git("show", PIN + ":27.TranslationDomain/" + name)
    if blob(data) != expected:
        raise SystemExit("BLOCKED_SOURCE_IDENTITY: " + name)
    source[name] = data
inputs = {}
for name in ("training-batch-B.json", "eval-inputs.json", "panel-gold.json", "score.cjs"):
    data = git("show", PIN + ":" + DATA_ROOT + name)
    expected = git("rev-parse", PIN + ":" + DATA_ROOT + name).decode().strip()
    if blob(data) != expected:
        raise SystemExit("BLOCKED_SOURCE_IDENTITY: " + name)
    inputs[name] = data
batch = json.loads(inputs["training-batch-B.json"].decode("utf-8-sig"))
panel = json.loads(inputs["eval-inputs.json"].decode("utf-8-sig"))
if len(batch["examples"]) != 8 or any(e["heldOut"] or e["unitId"] != "executor-en_ru" for e in batch["examples"]):
    raise SystemExit("BLOCKED_FROZEN_FIXTURE")
if len(panel["cases"]) != 24:
    raise SystemExit("BLOCKED_FROZEN_PANEL")
# This exact declaration is modified only within ExecutorUnit.
text = source["TranslationTrainedUnits.cs"].decode("utf-8-sig")
begin, end = text.index("public sealed class ExecutorUnit"), text.index("public sealed class QualityVerifierUnit")
segment = text[begin:end]
needle = "var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };"
method_start = segment.index("public void TrainOnExample(TranslationLearningExample example)")
method_end = segment.index("public double MeasureAccuracy", method_start)
method = segment[method_start:method_end]
if method.count(needle) != 1:
    raise SystemExit("BLOCKED_PATCH_CONTRAST")
helper = """    // Experiment: fixed training JSON policy, first access inside real training.
    private static class TrainingJsonPolicy
    {
        internal static readonly JsonSerializerOptions Options = new()
        {
            Converters = { new JsonStringEnumConverter() }
        };
        // Explicit cctor prevents beforefieldinit from moving allocation into setup.
        static TrainingJsonPolicy() { }
    }

"""
modified = segment[:method_start] + helper + method.replace(needle, "var opts = TrainingJsonPolicy.Options;") + segment[method_end:]
candidate = (text[:begin] + modified + text[end:]).encode("utf-8")
out.mkdir(parents=True)
(out / "deps").mkdir()
(out / "data").mkdir()
(out / "result").mkdir()
manifest = {"id":"JSON-OPTIONS-REUSE-01","status":"PREPARED_NOT_RUN","sourceCommit":PIN,
            "sourceFiles":[], "dataFiles":[], "nativeFiles":[], "excludedReference":"27.TranslationDomain.dll",
            "pdbCheckScope":"all 9 copied Translation source files; not all dependency source files",
            "executorModel":"session default; no override", "neuralUpdates":0}
for name, data in source.items():
    manifest["sourceFiles"].append({"path":"27.TranslationDomain/"+name,"name":name,"blob":SOURCE[name],"sha256":sha(data)})
for path in sorted(native.iterdir()):
    if path.suffix not in (".dll", ".pdb") or not path.is_file():
        continue
    data = path.read_bytes()
    (out / "deps" / path.name).write_bytes(data)
    manifest["nativeFiles"].append({"name":path.name,"originalPath":str(path),"sha256":sha(data)})
for name, data in inputs.items():
    (out / "data" / name).write_bytes(data)
    manifest["dataFiles"].append({"path":DATA_ROOT+name,"name":name,"blob":blob(data),"sha256":sha(data)})
for arm in ("A", "B"):
    root = out / arm
    (root / "src").mkdir(parents=True)
    for name, data in source.items():
        (root / "src" / name).write_bytes(candidate if arm=="B" and name=="TranslationTrainedUnits.cs" else data)
    (root / "Probe.csproj").write_text(f"""<Project>
  <PropertyGroup><ImportDirectoryBuildProps>false</ImportDirectoryBuildProps><ImportDirectoryBuildTargets>false</ImportDirectoryBuildTargets></PropertyGroup>
  <Import Project="Sdk.props" Sdk="Microsoft.NET.Sdk"/>
  <PropertyGroup>
    <OutputType>Exe</OutputType><TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <AssemblyName>JsonOptions{arm}</AssemblyName><Deterministic>true</Deterministic>
  </PropertyGroup>
  <ItemGroup><Compile Include="../Program.cs"/><Compile Include="src/*.cs"/></ItemGroup>
  <ItemGroup><Reference Include="../deps/*.dll" Exclude="../deps/27.TranslationDomain.dll"/></ItemGroup>
  <Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk"/>
</Project>
""", encoding="utf-8")
for name in ("Program.cs", "compare.py", "prepare.py", "run.py"):
    shutil.copyfile(assets / name, out / name)
scorer = inputs["score.cjs"].decode("utf-8-sig")
if scorer.count("['A','B','C']") != 2:
    raise SystemExit("BLOCKED_SCORER_SHAPE; prepared source preserved")
# The frozen assess() and rubric are unchanged; only drop absent third arm.
scorer = scorer.replace("['A','B','C']", "['A','B']")
(out / "result" / "score.cjs").write_text(scorer, encoding="utf-8")
for name in ("eval-inputs.json", "panel-gold.json"):
    (out / "result" / name).write_bytes(inputs[name])
manifest["candidateSourceSha256"] = sha(candidate)
manifest["scorerChanges"] = "Only two loop lists ['A','B','C'] -> ['A','B']; assess/rubric unchanged."
(out / "one-factor.diff").write_text("".join(difflib.unified_diff(
    text.splitlines(keepends=True), candidate.decode("utf-8").splitlines(keepends=True),
    fromfile="A/TranslationTrainedUnits.cs", tofile="B/TranslationTrainedUnits.cs")), encoding="utf-8")
manifest["hostFiles"] = [{"path":name,"sha256":sha((out/name).read_bytes())} for name in (
    "Program.cs","compare.py","prepare.py","run.py","A/Probe.csproj","B/Probe.csproj",
    "result/score.cjs","one-factor.diff")]
(out / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({"status":"PREPARED_NOT_RUN","out":str(out),"next":"Build A then B; do not run before manifest/PDB checks."}))


