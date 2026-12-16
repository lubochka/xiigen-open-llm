# Tests

Documentation status: DTests documented - parent review passed.

## A short map

`Tests` is the xUnit project of the proof infrastructure. It gathers checks for contracts, the trainable asset lifecycle, domain pipelines, deterministic helper algorithms, experimental runners and host/API boundaries. This document does not claim that the tests were launched in the current documentation phase: in DTests the tests were only read and compared with what they can prove.

The main boundary: the presence of a test file, a static check, a JSON report or a smoke artifact is not equal to product readiness, model readiness, an extension host runtime or the end of a phase. A proof appears only when an active gate really launches the needed set and saves a result that corresponds to the scale of the claim.

## UML

```mermaid
flowchart TD
    T["Tests/LlmFromScratch.Tests.csproj\nxUnit project + ProjectReference map"] --> C["Contract tests\nILearningMachine, logical flow, API DTO"]
    T --> A["Trainable asset tests\ntranslation, smart-skills, orchestration checkpoints"]
    T --> H["Helper/regression tests\nAgentInfrastructure, AgentAlgorithms, search, graph, optimizer"]
    T --> W["Project wiki/domain tests\nwiki evidence, retrieval, planning, coverage"]
    T --> E["Experiment tests\n34/35 runner and metrics artifacts"]
    C --> P["Source contracts and interfaces"]
    A --> M["Manifest/checkpoint/load/use/resume evidence"]
    H --> D["Deterministic helper behavior"]
    W --> R["Domain retrieval and report evidence"]
    E --> X["Historical/experiment evidence"]
    P --> G["Gate result if tests actually run"]
    M --> G
    D --> G
    R --> G
    X --> G
```

Legend: the arrows show which kinds of source code or artifacts the test project can check. They do not mean that the check was performed in DTests.

## Simulations of the links

| Link | Example input | What happens | Expected result | What must not be claimed |
|---|---|---|---|---|
| `LlmFromScratch.Tests.csproj -> Contract tests` | `dotnet test` in a full gate, the test `LearningMachineContractsTests` | xUnit builds the project and checks the presence of the types of the `ILearningMachine`, `LearningBatch`, export/import contracts | With a real launch the gate can confirm the form of the contracts | It must not be claimed that a concrete model is trained or works in the product |
| `Contract tests -> Source contracts` | `AllSevenContractTypesExistInCoreAssembly` | reflection reads the assembly with `ILearningMachine<>` and looks for the obligatory names | The presence of the expected types is confirmed | This must not be considered an asset lifecycle or semantic quality |
| `Trainable asset tests -> Manifest/checkpoint evidence` | `TranslationModelAsset_CheckpointContract_PreservesTrainedStateWithoutPrivatePaths` | the test trains a temporary `TranslationMachine`, saves a checkpoint, loads it and makes a translation | When launched it proves a narrow save/load/use scenario for a synthetic fixture | Does not prove held-out product quality or the fitness of all translations |
| `Smart-skills tests -> SemanticQualityClaimed boundary` | `SkillSelectionMachine_ExportAsyncImportAsync_RoundTripsStoredCheckpointFiles` | the test looks at manifest/checkpoint and checks `SemanticQualityClaimed=false` | Proves that the scaffold/partial state does not claim semantic-quality completion | Does not prove a Claude/Cursor/Codex host runtime |
| `Project wiki tests -> Retrieval and coverage` | a question about `OrderController.BuildOrder` | the generated wiki evidence is loaded into the retriever, the answer must refer to `BuildOrder` and lexical evidence | The local wiki/evidence chain is checked on a synthetic project | Does not prove a production plugin invocation or a universal generalization |
| `Helper tests -> Deterministic behavior` | `PermissionGate_ExternalAiCall_RequiresApproval` | the helper receives the tool name and the arguments, returns `RequiresApproval` | A deterministic permission rule is checked | This must not be passed off as Luba's consent or an external AI approval |
| `Experiment tests -> Runner evidence` | `DatasetLoader_WithCsFiles_ReturnsContents` | a temporary project with `.cs` files is passed into the loader | Reading synthetic files and the exceptions/branches of the loader are checked | Does not prove product readiness, a model checkpoint or a promotion |
| `Gate result -> Completion claim` | a saved result of a test launch | the gate must record the fact of the launch, passed/failed, scope, commit/ref | Only this result can support a claim of a passed gate | A test file without a launch is not completion evidence |

## Algorithms without code

### 1. Test project wiring

- Where it lives: `Tests/LlmFromScratch.Tests.csproj`.
- The logic: an MSBuild project with `TargetFramework=net9.0`, the packages `xunit`, `Microsoft.NET.Test.Sdk`, `coverlet.collector` and many `ProjectReference`.
- Input: the command of the test runner if the active gate permits it.
- Output: a test assembly that can launch classes from `Tests/*.cs`.
- Branches: if a project reference does not compile, the test assembly is not built; if build/test was not launched, DTests receives no runtime evidence.
- It does not: `.csproj` itself does not prove that the tests passed.

`Tests/LlmFromScratch.Tests.csproj:1-18`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="coverlet.collector" Version="6.0.2" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit" Version="2.9.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
```

This quote proves only the xUnit/test SDK wiring. It does not prove that the tests were launched in DTests.

### 1a. How the tests choose dotnet for a child process

Some tests check a real cross-process contract: the parent test
holds a resource, the child process tries to enter the same resource, then the parent
checks the blocking and the recovery after the child leaves. Such checks
must launch the child through the same family `dotnet` host by which the
current gate was launched and not through a random user installation in the profile.

The practical meaning: if the child process starts through another patch runtime,
it can fail before entering the checked code. Then the test proves only a
problem of the environment and not the exclusivity of a lease, lock or publication contract.
Therefore the child-process helpers first respect a host explicitly given by the environment,
and in its absence use the ordinary `dotnet` from `PATH`.

### 1b. How the length of a name is checked on different platforms

The check of the handle-bound storage does not carry the Linux limit over to Windows.
The active Windows test creates a file with a name of 86 Chinese characters, finds
it through an enumeration of the pinned directory and reads the original bytes. The active
Linux test passes the same name into the production method of creation and expects a refusal,
because the UTF-8 representation takes 258 bytes and exceeds the Linux `NAME_MAX`
of 255 bytes. A separate check of the parser still forbids an embedded NUL on
both platforms.

### 1c. How the tests own the temporary output directory

`TestOwnedOutputRoot` gives a test a separate temporary directory outside the repository and
after the body of the test deletes only this directory. On Windows the helper keeps a
strong guarantee: every directory of the traversal is opened through a native handle without
following a reparse point and without `FileShare.Delete`, therefore the check
`Cleanup_NestedTraversalLease_BlocksRenameBeforeEnumeration` proves that the
directory cannot be renamed right during the cleanup.

On Linux and macOS there is no such obligatory no-delete-share semantics, therefore
the helper uses another, honestly narrower guarantee: the directory is opened through the
native `open` with the flags `O_DIRECTORY`, `O_NOFOLLOW`, `O_CLOEXEC`, then an
advisory `flock` is taken. This makes the cleanup fail closed if the final component of the
path became a symbolic link and does not let the helper go recursively into an external
target. A Unix test with an external sentinel file checks exactly this: a link inside the
test-owned directory is deleted as a link, while the external directory and its file stay
untouched.

### 1d. How the tests check the Linux/WSL durable storage for DesignConversion

The focused tests around `DesignConversionHandleBoundDirectory` check not a general
Unix myth but the concrete Linux/WSL guarantee of the production code. The positive test
creates a file through a protected folder, reads it back, enumerates through the
held mutation lock, proves that a second exclusive lease is blocked,
and deletes the file through an identity-bound delete. The negative tests check three
important emergency situations: a symbolic link instead of a leaf file is not opened and does not
touch the external target; an already opened root folder stays bound to the
old directory fd even after a path swap; a publication with the requirement "the destination
must be absent" does not overwrite a foreign file that suddenly appeared.

A separate Linux race check covers a subtler case with an already existing
state: the publication first moves the checked old destination into
`.publication-backup`, then the test by an ordinary `File.Move` puts a foreign file at the
freed name, after which the publication has to fail with a trust/collision
error. The check requires the foreign destination to stay untouched, the old
state to be saved in the backup and our temp to disappear. The next check of reading has to
see this backup as a task for a manual comparison and not as a permission to
restore the old state automatically. The Windows checks at that stay
stronger: there an external rename/delete must be blocked by the held handle.

The group `CandidatePayloadCustodyStore` separately checks the Linux/WSL storage of the
service secrets of the candidate material. The positive test drives the exact round trip of
UTF-8 through the preparation, `Commit` and `Resolve`, and the test `Reconcile` proves that a
failure between the preparation and `Commit` does not turn into a loss of the authority record.
The negative Linux checks create a symbolic link and a directory in the place of the
final name in `stage` or `committed`, add an extra hard link to the
prepared envelope and arrange a collision at the target name right before the
cross-directory `Commit`. In all these cases the product code has to go not by the
string path but through the held file descriptors of the directories;
a foreign target, directory, hard link or target file are kept, while the operation
returns a safe storage refusal. The Windows semantics is not replaced here by a
Linux test: the old Windows checks of the ban of transitions and of the ACL stay on
`SecureLocalFileBoundary`, while the new checks are switched on only on Linux/WSL x64.
The wide WSL run also goes through `.codex-test-temp` on a Windows disk; this
separately catches the v9fs case where POSIX rights and a numeric owner are not a
proof of "owner only" possession, but the file identity, opening without
following links and the counter of hard links are still checked. Before the fix a
separate probe on `/mnt/c` showed that `chmod` stays visible as
`0777 uid=0`, `renameat2(RENAME_NOREPLACE)` returns `EINVAL`, while `linkat`
between held directories creates a link, a collision returns `EEXIST`, and
after `unlinkat` of the original name the ready file again has one link.

The current post-evaluation state-store slice adds a check of same-directory
v9fs publication. The tests do not require POSIX owner-only privacy on `/mnt/c`; they
check the retained directory handle, no-overwrite through `linkat`, the identity and the
link count before/after `unlinkat`, a durable directory flush, the rejection of a foreign
destination, a hardlinked temp and symlink/directory entries. A separate test
covers the Linux `NAME_MAX`: a multibyte leaf name is rejected as an input
validation before the syscall, and the Windows UTF-16 behaviour does not change because of this. One more
regression test checks the name-only quota preflight: exceeding the persisted
state/backup limit must stop before an extra leaf handle is opened and before
recovery.

The fresh evidence for these WSL slices: the point current isolated check of the Linux
UTF-8 validation passed 1 of 1, and the full class
`DesignConversionPostEvaluationStateStoreTests` passed 122 of 122 in WSL Ubuntu
24.04 on net9. After a separate training-intake pair-store slice the final
combined WSL run passed 11 of 11: resolver 7 of 7, host integration 3 of 3 and the
exact `ConcurrentCorpusReplay_AllowsExactlyOneMachineMutation` 1 of 1 with a
native state root under an explicit `XDG_STATE_HOME` and an empty legacy in-artifact pair
directory. The Windows after-core run performed 4 of the 11 rows found: 3 passed, 1
exact concurrent corpus replay failed, 7 WSL-only rows were skipped. The regression
harness over five DPO/pair-store families gave 142 passed of 155 executed, and the three
chosen refusals matched the base control. Therefore this section claims only a
focused WSL result and not a full corpus/pair-store-family green.

The journal of the local promotion adds a separate pair of tests on the boundary of
NTFS alternate data streams. The Linux test goes through a public write and
read of the journal and proves that after the checks of an ordinary leaf file,
`device+inode` and the link count the code does not try to load `kernel32.dll`.
The Windows test creates a foreign alternate stream on the journal file, requires a
fail-closed refusal and separately checks that the main bytes of the file are not
rewritten.

The inventory diagnostic is also tested as a text for the user and not as a
dump of a directory: the line `Observed:` contains the total number of files, the names of the
absent held files and several briefly cut examples without a
raw NUL or control characters. This is needed so that the error helps a
person to understand and does not turn into thousands of names from a temporary directory.

These tests do not claim that macOS is supported. If the macOS descriptors, the
identity structure and the atomic no-overwrite primitive are not implemented separately, the
production code has to fail closed, and the documentation names the support exactly as
Linux/WSL.

### 1e. How the tests check the identity of a checkpoint file and the DPO lock

A separate group checks two different guarantees. The first is the service file of the
lock on Linux/WSL x64: it survives the release, a repeated opening
returns the same number of the device and the file object (`device+inode`), a second
independent descriptor with a real system lock `flock` is blocked during
the step and successfully receives the lock after the release. The test does not
use `FileStream.Lock` inside one process as a proof of Linux
concurrency. A symbolic link, a hard link and a directory in the place of the service
file are rejected and kept. Windows still checks the disappearance of
its temporary lock file after the descriptor is closed.

The second guarantee is the preservation of the ownership of the files of the bridge. For Linux the temporary and
final files stay
open until a success or a cleanup. Before `unlinkat` the name is opened again through the
held descriptor of the parent directory and is compared with the physical
identity of the long-held file. If the
directory is renamed, Linux does not pretend to be Windows: the operation fails closed,
and the new foreign directory stays on disk. A new regression test also checks an
old lease without held streams: on Linux both files stay on disk as a
cleanup debt, because a deletion by the name, hash and the old `device+inode` does not
prove ownership after the descriptors are closed. The `stat` structure is checked
only on x64; Linux arm64, macOS and an unknown system have to refuse safely.

The actual results of this slice after the protection of the unretained cleanup: the former
three red Linux checks, 3 of 3; the checkpoint identity group, 6 of 6;
the group of raised signal, 9 of 9; the wide Linux set around the DPO lock,
the held files and the durable storage, 36 of 36. This is not a full run of the whole
system and not a proof of the quality of a trained model.

### 2. Contract reflection pattern

- Class/method: `LearningMachineContractsTests.AllSevenContractTypesExistInCoreAssembly()`.
- Parameters: none; Arrange receives the assembly through `typeof(ILearningMachine<>).Assembly`.
- Act: assembles `typeNames`.
- Assert: checks the obligatory contract record/interface names.
- Branches: if a type is absent, the assertion fails; if there is a type, this is still only the form of the API.
- It does not: train a model, check a checkpoint, launch a runtime host.

`Tests/LearningMachineContractsTests.cs:20-36`

```csharp
    public void AllSevenContractTypesExistInCoreAssembly()
    {
        // Obtain the assembly that contains the ILearningMachine type.
        var coreAssembly = typeof(ILearningMachine<>).Assembly;

        // Collect all type names from the Core assembly for assertion.
        var typeNames = coreAssembly.GetTypes()
            .Select(t => t.Name)
            .ToHashSet();

        // Each assertion verifies one required contract name from TD3 spec.
        Assert.Contains("ILearningMachine`1",          typeNames); // ILearningMachine<TDomain>
        Assert.Contains("ILearningMachinePair`2",       typeNames); // ILearningMachinePair<TPersonal,TGlobal>
        Assert.Contains("LearningBatch`1",              typeNames); // LearningBatch<TDomain>
        Assert.Contains("LearningBatchResult",          typeNames); // plain record
        Assert.Contains("LearningEvaluationSet`1",      typeNames); // LearningEvaluationSet<TDomain>
        Assert.Contains("LearningEvaluationResult",     typeNames); // plain record
```

The quote matters because it shows a reflection-based contract gate. It does not say that any `ILearningMachine` is a ready product asset.

### 3. Translation asset lifecycle fixture

- Class/method: `TranslationModelAssetTests.TranslationModelAsset_CheckpointContract_PreservesTrainedStateWithoutPrivatePaths()`.
- Parameters: none; Arrange creates a temp root, `TranslationMachine`, synthetic `TranslationLearningBatch`.
- Act: `TrainStructuredBatchAsync`, `SaveCheckpointAsync`, `LoadCheckpointAsync`, then `RunTranslationAsync`.
- Assert: the checkpoint contains trainable sections, contains no private paths, the fresh loaded machine answers on the fixture.
- Branches: train/save/load can return a failed `OperationResult`; a private path is checked through `Assert.DoesNotContain`.
- It does not: this is a synthetic fixture, not a full evaluation of the quality of translations.

`Tests/TranslationModelAssetTests.cs:75-92`

```csharp
            var save = await machine.SaveCheckpointAsync(checkpointPath);
            Assert.True(save.IsSuccess, save.ErrorMessage);
            Assert.Equal("translation-v1-checkpoint.json", Path.GetFileName(checkpointPath));

            var json = await File.ReadAllTextAsync(checkpointPath);
            Assert.DoesNotContain("private-corpora", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("C:\\Users\\", json, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"knn_store\"", json);
            Assert.Contains("\"semantic_tokenizer\"", json);
            Assert.Contains("\"executors\"", json);
            Assert.Contains("\"quality_verifier\"", json);
            Assert.Contains("\"training_history\"", json);

            var checkpoint = JsonSerializer.Deserialize<TranslationMachineCheckpoint>(
                json,
                TranslationCheckpointJsonOptions.Standard);
            Assert.NotNull(checkpoint);
            Assert.True(checkpoint!.HasStructuredTraining);
```

The quote shows the asset lifecycle evidence scope: the checkpoint sections and the private-path firewall. This is not a held-out quality gate.

### 4. Orchestration plan grounding and anti-determinism

- Class/method: `OrchestrationPlanTests.OrchestrationPlan_Fixture_Flow33UsesLearnedGrounding()`.
- Parameters: none; Arrange/Act calls a temp loop report through `RunTempLoopAsync`.
- Assert: the fixture `flow 33` must pass with `GenerationRouteMode.LearnedFlowGrounding`.
- Branches: neighbouring tests check the untrained fallback, export/import survival, ablation degradation, exact prompt leakage failure.
- It does not: make `FlowReferenceDetector` a runtime model; the tests separately have `NoRuntimeFlowReferenceDetectorUsage`.

`Tests/OrchestrationPlanTests.cs:180-184`

```csharp
    public async Task OrchestrationPlan_Fixture_Flow33UsesLearnedGrounding()
    {
        var report = await RunTempLoopAsync(requireResume: false);
        Assert.Contains(report.FixtureResults, row => row.Fixture == "flow 33" && row.Passed && row.RouteMode == GenerationRouteMode.LearnedFlowGrounding);
    }
```

This quote proves the intention of the gate to check learned grounding in a fixture. It does not replace a launch of the gate itself in the current phase.

### 5. Smart-skills API and semantic-quality boundary

- Class/method: `SkillSelectionMachineTests.SkillSelectionMachine_ExportAsyncImportAsync_RoundTripsStoredCheckpointFiles()`.
- Parameters: none; Arrange creates `SkillSelectionRequest`, chosen/rejected decisions, a temp persistence directory.
- Act: train/export/import/load checkpoint.
- Assert: checkpoint/manifest exist, the raw prompt does not get into the checkpoint, `SemanticQualityClaimed` stays false.
- Branches: separate tests check the scaffold-only candidate position and the held-out prompt sections.
- It does not: prove that an extension host really called the Claude/Cursor/Codex UI.

`Tests/SkillSelectionMachineTests.cs:88-108`

```csharp
            Assert.DoesNotContain(request.Prompt, checkpointJson, StringComparison.Ordinal);
            Assert.Contains("trainedPromptKeys", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("promptUnderstanding", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("taskUnderstanding", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("taskType", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("routing", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("skillCandidates", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("skillSelection", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("promptContext", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("resultGap", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("outputValidation", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("taskCompletion", checkpointJson, StringComparison.Ordinal);
            Assert.Contains("intermediateChecks", checkpointJson, StringComparison.Ordinal);

            var manifest = JsonSerializer.Deserialize<SkillSelectionCheckpointManifest>(
                await File.ReadAllTextAsync(export.ManifestRef),
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.NotNull(manifest);
            Assert.Equal(export.CheckpointRef, manifest!.CheckpointRef);
            Assert.Equal(export.ManifestRef, manifest.ManifestRef);
            Assert.False(manifest.SemanticQualityClaimed);
```

The quote shows an important boundary: a persisted learned state can exist, but the manifest explicitly does not claim semantic-quality completion.

### 6. Extension API contracts as thin-client boundary

- Class/method: `XiigenExtensionApiContractsTests.XiigenExtensionApiContract_DefinesExactlyFiveMethodContracts()`.
- Parameters: none; Arrange calls `XiigenExtensionApiContract.GetMethodContracts()`.
- Act/Assert: checks the list of methods, allowed/forbidden payloads, boundary rules.
- Branches: debug trace tests suppress raw private/secret payloads; invalid request tests return errors.
- It does not: prove a real host runtime or external AI execution.

`Tests/XiigenExtensionApiContractsTests.cs:155-165`

```csharp
        Assert.All(contracts, contract =>
        {
            Assert.NotEmpty(contract.AllowedRequestFields);
            Assert.NotEmpty(contract.AllowedResponseFields);
            Assert.Contains("model_internals", contract.ForbiddenPayloads);
            Assert.Contains("raw_corpus_data", contract.ForbiddenPayloads);
            Assert.Contains("host_side_training_logic", contract.ForbiddenPayloads);
            Assert.Contains("external_ai_call", contract.ForbiddenPayloads);
            Assert.Contains("host_runtime_claim", contract.ForbiddenPayloads);
            Assert.Contains("no_model_internals_or_corpus_rows_in_response", contract.BoundaryRules);
        });
```

This is a contract-level guard and not IDE extension host evidence.

### 7. Deterministic helper and approval boundary tests

- Class/method: `AgentInfrastructureTests.InternalLlmGateway_CodeQDomain_LoadsCodeQuestionAdapter()`.
- Parameters: none; Arrange uses a fake registry and a scripted LLM response.
- Act: `InternalLlmGateway.SendAsync(string prompt)`.
- Assert: routing selects `InternalModelDomain.CodeQ` and `code_q.lora`.
- Branches: neighbouring tests check the bug/generic fallback, a registry miss, no external AI call, the permission gate.
- It does not: a scripted fake response and the adapter path are not a proof of model quality.

`Tests/AgentInfrastructureTests.cs:240-251`

```csharp
    public async Task InternalLlmGateway_CodeQDomain_LoadsCodeQuestionAdapter()
    {
        var registry = FullRegistry();
        var llm = new ScriptedLlmClient([new LlmResponse("internal code question answer", null, null)]);
        var gateway = new InternalLlmGateway(llm, registry);

        var result = await gateway.SendAsync("What does BpeTokenizer.Encode return for an empty string?");

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(InternalModelDomain.CodeQ, result.Value!.Domain);
        Assert.Equal("code_q.lora", result.Value.AdapterPath);
        Assert.NotEmpty(result.Value.Response);
```

This check is useful for wiring but is not an approval for external AI and does not confirm the quality of the answer of a model.

### 8. Project wiki evidence path

- Class/method: `ProjectWikiDomainTests.DocumentationOrchestrator_GeneratesWikiDomainEvidenceRelationsAndQuestions()`.
- Parameters: none; Arrange creates a synthetic .NET project and a wiki root.
- Act: `DocumentationOrchestrator.GenerateAsync(...)`, then `AskAsync(ProjectWikiQuestionRequest)`.
- Assert: answer contains expected evidence id, text answer includes called function, retrieval mode lexical.
- Branches: separate tests check runner missing, existing generated wikis when present, the validation runner.
- It does not: prove a production host invocation or the availability of a semantic retriever.

`Tests/ProjectWikiDomainTests.cs:59-74`

```csharp
            generated.Value.ProjectId,
            "What does OrderController.BuildOrder do and which functions does it call?",
            wikiRoot,
            generated.Value.DocumentationVersion,
            TopK: 5,
            AllowSemantic: false));

        Assert.True(answer.IsSuccess, answer.ErrorMessage);
        Assert.Contains(answer.Value!.EvidenceIds, id => id.Contains("BuildOrder", StringComparison.Ordinal));
        Assert.Contains("OrderService.CalculateTotal", answer.Value.Answer);
        Assert.Equal(ProjectWikiRetrievalMode.Mode3LexicalEvidence, answer.Value.RetrievalMode);

        var coverage = await new ProjectWikiCoverageVerifier().VerifyAsync(generated.Value.ProjectId, wikiRoot);
        Assert.True(coverage.IsSuccess, coverage.ErrorMessage);
        Assert.True(coverage.Value!.IsPassed, string.Join("; ", coverage.Value.Failures));
        Assert.Equal(1.0, coverage.Value.ExactEvidenceAccuracy);
```

The quote shows local wiki retrieval/coverage assertions but not runtime plugin readiness.

### 9. Experiment infrastructure tests

- Class/method: `ExperimentsV2InfraTests.DatasetLoader_WithCsFiles_ReturnsContents()`.
- Parameters: none; Arrange creates a temp root and `.cs` files.
- Act: `DatasetLoader.Load(int tier, string projectRoot)`.
- Assert: the loader returns the file count, tier and combined text.
- Branches: missing root, empty root, obj exclusion, tier3 folder selection.
- It does not: produce a product-ready result; experiment outputs are evidence artifacts only.

`Tests/ExperimentsV2InfraTests.cs:35-50`

```csharp
    [Fact]
    public void DatasetLoader_WithCsFiles_ReturnsContents()
    {
        string tmpRoot   = Path.Combine(Path.GetTempPath(), "dl_cs_" + Guid.NewGuid());
        string tokenizer = Path.Combine(tmpRoot, "01.Tokenizer");
        Directory.CreateDirectory(tokenizer);
        File.WriteAllText(Path.Combine(tokenizer, "Foo.cs"), "public class Foo {}");
        File.WriteAllText(Path.Combine(tokenizer, "Bar.cs"), "public class Bar {}");
        try
        {
            var r = DatasetLoader.Load(1, tmpRoot);
            Assert.True(r.IsSuccess, r.ErrorMessage);
            Assert.Equal(2, r.Value!.FileCount);
            Assert.Equal(1, r.Value.Tier);
            Assert.Contains("Foo", r.Value.CombinedText);
        }
```

This quote proves only synthetic dataset loader behavior.

## The map of QA / test clusters

| Cluster | Representative files | What it can prove when launched | What it does not prove |
|---|---|---|---|
| Learning contracts | `LearningMachineContractsTests.cs`, `LogicalFlowContractTests.cs` | the form of the interfaces, separation of execution/training, stub implementability | that there is a ready trained model |
| Translation/trainable assets | `TranslationDomainTests.cs`, `TranslationModelAssetTests.cs` | synthetic train/save/load/use, manifest/checkpoint schema, private path firewall | held-out product quality for all data |
| Orchestration/project wiki | `OrchestrationPlanTests.cs`, `ProjectWikiDomainTests.cs` | learned grounding fixtures, corpus audit, local wiki retrieval, coverage verifier | a production plugin host invocation or universal semantic correctness |
| Smart-skills/extension contracts | `SkillSelectionMachineTests.cs`, `PromptToTask*Tests.cs`, `OrchestrationReasoning*Tests.cs`, `ResultGap*Tests.cs`, `XiigenExtensionApiContractsTests.cs` | checkpoint/manifest boundaries, skeleton/partial statuses, thin-client API contract | Claude/Cursor/Codex runtime integration |
| Agent helpers | `AgentInfrastructureTests.cs`, `AgentAlgorithmsTests.cs` | deterministic routing, permission, context, tool registry, decomposition behavior | trained semantic authority |
| Experiments | `ExperimentsTests.cs`, `ExperimentsV2Tests.cs`, `ExperimentsV2InfraTests.cs` | experiment runner/math/helper behavior on synthetic data | product readiness or a promotion without an active gate |
| Retrieval/search/graph/base stack | `VectorSearchTests.cs`, `SearchEngineTests.cs`, `GraphEngineTests.cs`, `TokenizerTests.cs`, `CompressionTests.cs` | algorithmic helper correctness and edge cases | trainable reasoning |
| DPO/LoRA/capability/model server | `Dpo*Tests.cs`, `LoraTests.cs`, `Capability*Tests.cs`, `DistributedModelArchitectureTests.cs` | infrastructure and manifest/proxy behavior | full model quality unless gate includes runtime/held-out evidence |

## The checks of a batch approval of Design-to-Code candidates

This piece closes a narrow problem of performance and atomicity:
an approval of 200 runtime candidates must no longer rewrite the local
authority journal hundreds of times. The checks do not reduce the original dataset of the long
scenario: 100 source pairs and 200 candidates stay, but the last 196 approvals
go through the public batch path.

| Check | What it proves | Where the fresh report lies |
|---|---|---|
| Five original target storage regressions of the batch approval and of the fast index reading | A successful batch gives one rewrite of the journal; a bad request and a duplicate do not mutate the candidates; a trusted index returns the same meaning of the filter as a full scan | `TestResults/artifact-db-batch-approval-d8f9761/storage-focused/storage-focused.trx` |
| The exact compatibility of a cancellation of a single call | An already cancelled call with empty arguments returns the former structured result `CANCELLED` and a safe message, does not throw an exception and does not create a journal. The result is 1 of 1 in 8.016 seconds | `TestResults/artifact-db-batch-approval-d8f9761/final-cancellation-result/artifact-db-single-cancellation-final.trx` |
| Eight final storage regressions after the compatibility was restored | A cancellation after the commit does not turn into a false refusal; a single cancellation keeps the former result; the limit of 256 KiB counts exact UTF-8 bytes, `null` and Unicode without a mutation; the atomicity, duplicates and the fast index did not change. The result is 8 of 8 in 15.486 seconds | `TestResults/artifact-db-batch-approval-d8f9761/final-needsfix-focused/artifact-db-batch-final-needsfix.trx` |
| The long review-only improvement loop on the final code | 100 source pairs and 200 candidates pass the former assertions; a batch of 196 approvals gives one authority rewrite and does not hang. The result is 1 of 1 in 65.902 seconds | `TestResults/artifact-db-batch-approval-d8f9761/long-needsfix-final/artifact-db-batch-long-needsfix.trx` |
| The previous independent repetition of the long scenario | One more launch of the same 100 source pairs and 200 candidates before the point edit of only the cancelled single entrance ended 1 of 1 in 67.482 seconds; the hot batch path did not change in the subsequent edit | `TestResults/artifact-db-batch-approval-d8f9761/long-256k-2/artifact-db-batch-long-256k-2.trx` |
| The source-isolated verifier on the final bytes of the code | 6 of 6 scenarios in 17.872 seconds through the real public API and a real JSON state-store: 100 records and 200 approvals use exactly one external snapshot of the state and one atomic rewrite; the manifest separately and honestly reports that file readings are not instrumented, while the implementation limits the authority journal to one initial scan and not more than one reconciling scan after the commit; a bad request and a duplicate do not change the journal; the boundary of 256 KiB, Unicode and `null` are checked before a mutation; a cancellation before the commit keeps the old hash, and after the commit returns a success with a deferred repair; a too large line is rejected both at an append and at a rewrite; an already cancelled single call returns the former structured result `CANCELLED` | `TestResults/artifact-db-batch-approval-d8f9761/source-isolated-verifier/verifier-manifest.json`, `TestResults/artifact-db-batch-approval-d8f9761/source-isolated-verifier/verifier-run.log` |
| A negative check of the protection against repeated readings | A temporary return of reading the state one record at a time made the check fail: instead of one snapshot there were 100 readings. After this the mutation was deleted and the final verifier again passed 6 of 6 | `TestResults/artifact-db-batch-approval-d8f9761/source-isolated-verifier/mutation-per-item-read-red-manifest.json`, `TestResults/artifact-db-batch-approval-d8f9761/source-isolated-verifier/mutation-per-item-read-red.log` |
| WSL `/mnt/c` post-evaluation state-store current isolated | The same-directory v9fs fallback keeps no-overwrite through `linkat` + `unlinkat`, the recovery accepts only an exact same identity temp, the Linux UTF-8 NAME_MAX stays an input validation, and the name-only quota preflight stops an excess before an extra leaf open. The point validation passed 1 of 1; the full state-store class passed 122 of 122 | `artifacts/post-eval-state-store-v9fs/takeover/takeover-isolated-linux-leaf-name-after-classification-20260825T070624.trx`, `artifacts/post-eval-state-store-v9fs/takeover/takeover-isolated-post-eval-state-store-class-after-preflight-20260825T071615.trx` |
| WSL `/mnt/c` training-intake pair-store final combined | The DesignConversion training-intake product DB moves the pair-store from the artifact root to a native Linux state root only for a WSL Windows-drive artifact root; the manifest stays in the artifact root and contains a binding without pair records; the legacy in-artifact pair directory must be empty. The final combined run passed 11 of 11: resolver 7 of 7, host integration 3 of 3, exact concurrent corpus replay 1 of 1; a wide corpus/DPO suite green is not claimed | `artifacts/pair-store-wsl/worker/after-integration/final-combined-wsl/TestResults/pair-store-final-combined-wsl-20260825T093324Z.trx`, `artifacts/pair-store-wsl/worker/after-integration/final-combined-wsl/pair-store-final-combined-wsl-20260825T093324Z.native-state.txt` |
| Windows after-core training-intake pair-store warning | Windows does not perform the native WSL relocation branch and was not blocked by App Control in the current run. Of the 11 rows found 4 were performed: resolver/host coverage passed 3, the exact concurrent corpus replay failed 1, the WSL-only rows skipped 7. This is an unresolved concurrency debt, not a full Windows green | `artifacts/pair-store-wsl/worker/windows/TestResults/pair-store-windows-targeted-20260825T090807Z.trx`, `artifacts/pair-store-wsl/worker/windows/diagnosis/TestResults/pair-store-windows-diagnosis-20260825T092253Z-corpus-concurrent-replay.trx` |
| WSL regression family warning | The source-isolated regression harness over five DPO/pair-store families performed 155 rows: 142 passed, 13 failed. Three point refusals were reproduced on the base control commit (`4aecdeabc2ab660b3905a03374a72ea68b84b17d`), therefore this is not a current-slice regression proof and not a pair-store-family green | `artifacts/pair-store-wsl/worker/regression/pair-store-regression-20260825T084142Z.log`, `artifacts/pair-store-wsl/worker/regression/base-control/pair-store-base-control-20260825T090053Z-atomic-interrupted-group-temporary.trx` |

An honest boundary: these reports are not a full run of the whole system, do not
prove the quality of a trained model and do not replace a separate train/fresh-load
/continue/evaluation lifecycle. The source-isolated verifier does not launch
WindowsDesktop-dependent projects, but in the current Windows launch it uses
exactly the real `JsonDesignConversionPostEvaluationStateStore`, wrapped only by a
counter of the `ListAsync` calls; there is no in-memory replacement in this proof.

In this batch work only the narrow checks listed above and the
builds of the affected projects were launched. A full run of the whole `Tests` build, training, the
fresh-load/continue/evaluation lifecycle and a production host probe were not
launched here.

The first final long launch honestly revealed that the original limit of 64 KiB
does not hold the obligatory 196 full requests: the test ended with a refusal
59 seconds in, before a mutation. The dataset and the checks were not reduced; the limit was raised to the
still limited 256 KiB, after which both final repetitions passed. The red report is
saved in `TestResults/artifact-db-batch-approval-d8f9761/long-final-1/`.

## Anti-false-done

- Test file existence is not evidence that a gate passed.
- Skipped, not-run, or merely compiled tests are not product readiness.
- Static assertions and reflection checks are useful contract evidence, but they do not prove runtime/model/plugin completion.
- JSON reports, smoke reports and progress files are evidence artifacts only. They must match the active gate scope and be fresh enough for the claim.
- A test that checks `CheckpointRef`, `ManifestRef`, or `SemanticQualityClaimed=false` can narrow the claim; it must not be inflated into semantic quality, product readiness, or host runtime evidence.

## Anti-determinism

Deterministic helper tests for regex, BM25, KNN, marker voting, route classifiers, permission gates, stack detectors, or experiment math prove helper behavior. They do not prove trainable reasoning unless the test explicitly covers training data, checkpoint/export/import, fresh-load/use, continue-training, and held-out/runtime validation. In this suite, several tests intentionally prevent deterministic shortcuts from being mislabeled as final authority, for example `SemanticQualityClaimed=false`, `NoRuntimeFlowReferenceDetectorUsage`, and API forbidden payload checks.

## Status

`Tests` is evidence infrastructure. It is broad and valuable, but DTests itself is documentation only. Current status: parent review passed; tests were read/mapped, not executed.
