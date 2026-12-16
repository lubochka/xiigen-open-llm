"""One-off preparation of the working tree of experiment IDENTITY-TRAIN-INDEX-01.

The script checks the pinned sources and inputs against their fingerprints, lays out
two identical copies of the sources, applies the single factor to the copy of arm B,
closes the list of binary dependencies and writes the passport of the attempt. Not a single
product build and not a single call to the model happens here.
"""

import hashlib
import json
import os
import shutil
import subprocess
import sys

REPO = "C:/Projects/llm_mvp_core"
HOST = REPO + "/experiments-v2/RP01-MICRO/IDX01"
WORK = HOST + "/a001"
RESULTS = WORK + "/results"
SOURCE_ROOT = REPO + "/27.TranslationDomain"
NATIVE_BIN = SOURCE_ROOT + "/bin/Release/net9.0"
DATA_ROOT = REPO + "/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01"
PIN = "dd150aa5216e42b8a8bba14955337398ec5f8397"

# Nine pinned sources and their objects from the pinned state.
SOURCES = {
    "TranslationMachine.cs": "fd0e736de3739236b4dde2d6b9d000f5ebae8416",
    "TranslationTrainedUnits.cs": "1742abfc9fb617dfc66e4d618e0c169da01a6ccc",
    "TranslationUnitContracts.cs": "0f88d0d9cc3a62d2b2f8b0b9321142a4a4c1b0d8",
    "TranslationContracts.cs": "9ccff62783661fab24131e206b42280fe4cdc063",
    "TranslationCheckpointContracts.cs": "3879805b0504df7718adb2760e86aa6b4c3b13ab",
    "TranslationDirectionAdapters.cs": "ce139d39cfab36b7e919c31398cacde225b952d5",
    "TranslationRoutingFlow.cs": "ae9da139a68b9e6d6cfd655425b0327053e06f0d",
    "TranslationSemanticTokenizer.cs": "ee6d81c7933fa33a9c57a2111990019ec55e5dab",
    "TranslationMemorySourceLaw.cs": "ba841f4f1839d504444d214feb73c80a4cc24f32",
}

# Four pinned inputs of the experiment and their objects.
DATA = {
    "training-batch-B.json": "0c2a3d9a0da31b7277c0d215fb79ddebda49aa6c",
    "eval-inputs.json": "585bf30cad84b57b2e1f3fe8c00f171f2348c313",
    "panel-gold.json": "af73d89cfd5b42f954380437bc5596b46dae9498",
    "score.cjs": "e8b20d471667da397e8d5c59ac63b4e7f947540b",
}

# The first point of the factor: the declaration of the log of identifiers.
FIELD_FROM = (
    "    private readonly List<TranslationStructuredTrainingIdentityCheckpoint>"
    " _structuredTrainingIdentities = [];\n"
)
FIELD_TO = FIELD_FROM + (
    "    // Единственный фактор опыта: вспомогательный набор ключей (ExampleId, UnitId).\n"
    "    private readonly HashSet<(string ExampleId, string UnitId)> _structuredTrainingIdentityKeys = [];\n"
)

# The second point of the factor: the membership check after the real training of a row.
SCAN_FROM = (
    "            if (!_structuredTrainingIdentities.Any(identity =>\n"
    "                    string.Equals(identity.ExampleId, example.ExampleId, StringComparison.Ordinal) &&\n"
    "                    string.Equals(identity.UnitId, example.UnitId, StringComparison.Ordinal)))\n"
)
SCAN_TO = (
    "            if (_structuredTrainingIdentityKeys.Add((example.ExampleId, example.UnitId)))\n"
)

# The third point of the factor: restoring the set together with the former ordered list.
IMPORT_FROM = (
    "        _structuredTrainingIdentities.Clear();\n"
    "        foreach (var identity in checkpoint.StructuredTrainingIdentities ?? [])\n"
    "            _structuredTrainingIdentities.Add(identity);\n"
)
IMPORT_TO = (
    "        _structuredTrainingIdentities.Clear();\n"
    "        _structuredTrainingIdentityKeys.Clear();\n"
    "        foreach (var identity in checkpoint.StructuredTrainingIdentities ?? [])\n"
    "        {\n"
    "            _structuredTrainingIdentities.Add(identity);\n"
    "            _structuredTrainingIdentityKeys.Add((identity.ExampleId, identity.UnitId));\n"
    "        }\n"
)


def sha256(path):
    """Returns the fingerprint of a file in lower case."""
    with open(path, "rb") as handle:
        return hashlib.sha256(handle.read()).hexdigest()


def git_blob(path):
    """Returns the object name of a working file in the way the repository computes it."""
    out = subprocess.run(
        ["git", "hash-object", path],
        cwd=REPO, capture_output=True, text=True, check=True)
    return out.stdout.strip()


def pinned_bytes(relative):
    """Reads the bytes of a file from the pinned state of the repository."""
    out = subprocess.run(
        ["git", "cat-file", "blob", PIN + ":" + relative],
        cwd=REPO, capture_output=True, check=True)
    return out.stdout


def write_text(path, text):
    """Writes text in UTF-8 without a BOM with Unix line endings."""
    with open(path, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(text)


def write_json(path, value):
    """Writes json in the same way as the other evidence of the experiment."""
    write_text(path, json.dumps(value, ensure_ascii=False, indent=2) + "\n")


def fail(code, detail):
    """Saves the exact reason of a refusal and stops the preparation."""
    os.makedirs(RESULTS, exist_ok=True)
    write_json(RESULTS + "/prepare-failure.json", {"code": code, "detail": detail})
    print(code + ": " + detail, file=sys.stderr)
    return 1


def project(arm, sources, deps):
    """Assembles the text of the project file of an arm from closed lists."""
    compiles = "\n".join(
        '    <Compile Include="%s/%s/src/%s" />' % (WORK, arm, name) for name in sources)
    references = "\n".join(
        '    <Reference Include="%s"><HintPath>%s/deps/%s</HintPath>'
        "<Private>true</Private></Reference>" % (os.path.splitext(name)[0], WORK, name)
        for name in deps)
    return (
        "<Project>\n"
        "\n"
        "  <!-- Общие файлы хранилища не участвуют: состав плеча закрыт этим файлом. -->\n"
        "  <PropertyGroup>\n"
        "    <ImportDirectoryBuildProps>false</ImportDirectoryBuildProps>\n"
        "    <ImportDirectoryBuildTargets>false</ImportDirectoryBuildTargets>\n"
        "  </PropertyGroup>\n"
        "\n"
        '  <Import Project="Sdk.props" Sdk="Microsoft.NET.Sdk" />\n'
        "\n"
        "  <PropertyGroup>\n"
        "    <OutputType>Exe</OutputType>\n"
        "    <TargetFramework>net9.0</TargetFramework>\n"
        "    <Nullable>enable</Nullable>\n"
        "    <ImplicitUsings>enable</ImplicitUsings>\n"
        "    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>\n"
        "    <AssemblyName>Runner</AssemblyName>\n"
        "    <RootNamespace>Idx01Runner</RootNamespace>\n"
        "    <GenerateDocumentationFile>false</GenerateDocumentationFile>\n"
        "    <NoWarn>$(NoWarn);CS1591</NoWarn>\n"
        "  </PropertyGroup>\n"
        "\n"
        "  <ItemGroup>\n"
        "%s\n"
        '    <Compile Include="%s/Program.cs" />\n'
        "  </ItemGroup>\n"
        "\n"
        "  <ItemGroup>\n"
        "%s\n"
        "  </ItemGroup>\n"
        "\n"
        '  <Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk" />\n'
        "\n"
        "</Project>\n" % (compiles, WORK, references))


def main():
    """Performs the preparation in order and stops it at the first refusal."""
    if os.path.exists(WORK):
        return fail("ALREADY_ATTEMPTED", "Work directory already exists: " + WORK)

    # The pinned sources are compared with the working bytes before any copying.
    source_rows = []
    for name, expected in SOURCES.items():
        path = SOURCE_ROOT + "/" + name
        if not os.path.exists(path):
            return fail("SOURCE_DRIFT", "Missing pinned source: " + path)
        working = git_blob(path)
        pinned = pinned_bytes("27.TranslationDomain/" + name)
        with open(path, "rb") as handle:
            actual_bytes = handle.read()
        if working != expected or pinned != actual_bytes:
            return fail("SOURCE_DRIFT", "%s expected=%s working=%s bytesEqual=%s"
                        % (name, expected, working, pinned == actual_bytes))
        source_rows.append({"file": name, "blob": working, "sha256": sha256(path),
                            "bytes": len(actual_bytes)})

    # The pinned inputs are compared in the same way.
    data_rows = []
    for name, expected in DATA.items():
        path = DATA_ROOT + "/" + name
        if not os.path.exists(path):
            return fail("INPUT_MISSING", "Missing frozen input: " + path)
        working = git_blob(path)
        if working != expected:
            return fail("INPUT_DRIFT", "%s expected=%s working=%s" % (name, expected, working))
        data_rows.append({"file": name, "blob": working, "sha256": sha256(path),
                          "bytes": os.path.getsize(path)})

    # The binary boundary is closed once and without rebuilding the product.
    if not os.path.isdir(NATIVE_BIN):
        return fail("DEPENDENCY_MISSING", "Native output directory absent: " + NATIVE_BIN)
    deps = sorted(name for name in os.listdir(NATIVE_BIN)
                  if name.endswith(".dll") and name != "27.TranslationDomain.dll")
    if not deps:
        return fail("DEPENDENCY_MISSING", "No dependency assemblies in " + NATIVE_BIN)

    # The working tree is created only after all checks of the inputs.
    for arm in ("A", "B"):
        os.makedirs(WORK + "/" + arm + "/src")
    os.makedirs(WORK + "/deps")
    os.makedirs(WORK + "/inputs")
    os.makedirs(RESULTS)

    # Both arms receive the same nine copies of the pinned sources.
    for name in SOURCES:
        for arm in ("A", "B"):
            shutil.copyfile(SOURCE_ROOT + "/" + name, WORK + "/" + arm + "/src/" + name)

    # The single factor is applied in exactly three places of the copy of arm B.
    target = WORK + "/B/src/TranslationMachine.cs"
    with open(target, "r", encoding="utf-8", newline="") as handle:
        text = handle.read()
    for label, old, new in (("field", FIELD_FROM, FIELD_TO),
                            ("scan", SCAN_FROM, SCAN_TO),
                            ("import", IMPORT_FROM, IMPORT_TO)):
        if text.count(old) != 1:
            return fail("SOURCE_DRIFT",
                        "Patch site '%s' found %d times, expected 1" % (label, text.count(old)))
        text = text.replace(old, new, 1)
    write_text(target, text)

    # The difference between the arms is saved as the only evidence of the factor.
    diff = subprocess.run(
        ["git", "diff", "--no-index", "--", WORK + "/A/src/TranslationMachine.cs", target],
        cwd=REPO, capture_output=True, text=True, encoding="utf-8")
    write_text(RESULTS + "/one-factor.diff", diff.stdout.replace("\r\n", "\n"))

    # The dependencies are copied into the working tree together with the full list of fingerprints.
    dep_rows = []
    for name in deps:
        shutil.copyfile(NATIVE_BIN + "/" + name, WORK + "/deps/" + name)
        dep_rows.append({"file": name, "sha256": sha256(NATIVE_BIN + "/" + name),
                         "bytes": os.path.getsize(NATIVE_BIN + "/" + name)})

    # The inputs and the shared entry point go into the working tree.
    for name in DATA:
        shutil.copyfile(DATA_ROOT + "/" + name, WORK + "/inputs/" + name)
    shutil.copyfile(HOST + "/host/Program.cs", WORK + "/Program.cs")

    # The project files describe the closed composition of each arm.
    for arm in ("A", "B"):
        write_text(WORK + "/" + arm + "/Runner.csproj", project(arm, list(SOURCES), deps))

    # The passport of the attempt records the inputs, the composition and the assigned budget.
    write_json(RESULTS + "/manifest.json", {
        "experiment": "IDENTITY-TRAIN-INDEX-01",
        "attempt": "a001",
        "sourcePin": PIN,
        "sourceRoot": SOURCE_ROOT,
        "sources": source_rows,
        "dataRoot": DATA_ROOT,
        "inputs": data_rows,
        "dependencyBoundary": {
            "directory": NATIVE_BIN,
            "excluded": ["27.TranslationDomain.dll"],
            "excludedReason": "Владелец этой сборки — копия исходников плеча.",
            "count": len(dep_rows),
            "assemblies": dep_rows,
        },
        "generated": {
            name: sha256(HOST + "/host/" + name)
            for name in ("run.py", "prepare.py", "Program.cs", "compare.py")
            if os.path.exists(HOST + "/host/" + name)
        },
        "factor": {
            "file": "TranslationMachine.cs",
            "sites": 3,
            "description": ("Линейный поиск пары (ExampleId, UnitId) в журнале опознавателей"
                            " заменён вспомогательным набором; запись опознавателя остаётся"
                            " после настоящего TrainOnExample."),
        },
        "budget": {
            "trainCalls": 130,
            "rowUpdates": 520,
            "flowCalls": 96,
            "restores": 2,
            "warmCheckpointSaves": 1,
            "dpoOrNeuralTrain": 0,
            "generate": 0,
            "teacherCalls": 0,
            "retries": 0,
        },
    })

    print("IDX01 prepare completed: %d sources, %d dependencies, %d inputs."
          % (len(source_rows), len(dep_rows), len(data_rows)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
