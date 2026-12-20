# Real commands and exits

The working folder before the launcher is the root of the repository; the launcher passes absolute paths. The erroneous attempts are kept, without a repetition of an unknown training.

```text
dotnet build docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/embedding-sft8-01/harness/EmbeddingSftHarness.csproj -c Release --nologo
```

Exit 1. [Receipt](harness-build-receipt.json).

```text
dotnet build docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/embedding-sft8-01/harness/EmbeddingSftHarness.csproj -c Release --nologo --no-restore
```

Exit 1. [Receipt](harness-build-02-receipt.json).

```text
dotnet build C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/harness/EmbeddingSftHarness.csproj -c Release --nologo --no-restore
```

Exit 0. [Receipt](harness-build-03-receipt.json).

```text
dotnet build C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/harness/EmbeddingSftHarness.csproj -c Release --nologo --no-restore
```

Exit 0. [Receipt](harness-build-04-receipt.json).

```text
dotnet build C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/harness/EmbeddingSftHarness.csproj -c Release --nologo --no-restore
```

Exit 0. [Receipt](harness-build-05-receipt.json).

```text
dotnet "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/harness/bin/Release/net9.0/EmbeddingSftHarness.dll" "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01" before "C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/bin/Release/net9.0/TensorCore.dll"
```

Exit 2. [Receipt](failed-before-pretrain-01/command-receipt.json).

```text
dotnet "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/harness/bin/Release/net9.0/EmbeddingSftHarness.dll" "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01" before "C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/bin/Release/net9.0/TensorCore.dll"
```

Exit 2. [Receipt](failed-before-pretrain-02/command-receipt.json).

```text
dotnet "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/harness/bin/Release/net9.0/EmbeddingSftHarness.dll" "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01" before "C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/bin/Release/net9.0/TensorCore.dll"
```

Exit 0. [Receipt](before/command-receipt.json).

```text
dotnet build 00.TensorCore/TensorCore.csproj -c Release --no-restore --nologo -p:BuildProjectReferences=false -p:DirectoryBuildPropsPath=C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/isolated-tensor.props
```

Exit 0. [Receipt](tensor-build-receipt.json).

```text
dotnet "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/after-runtime/EmbeddingSftHarness.dll" "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01" after "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/tensor-build/TensorCore.dll"
```

Exit 0. [Receipt](after/command-receipt.json).

```text
node C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/embedding-sft8-01/score.cjs
```

Exit 0. [Receipt](scorer-receipt.json).
