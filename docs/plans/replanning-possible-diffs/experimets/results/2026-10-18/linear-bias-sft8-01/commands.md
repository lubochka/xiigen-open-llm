# Executed commands

The control C50 is reused; the original command and exit 0 are in the [before receipt](before/command-receipt.json). This is not a new launch.

```text
dotnet build C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/bias-guard/BiasGuard.csproj -c Release --nologo
```

Exit 0. [Receipt](guard-build-receipt.json).

```text
dotnet C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/bias-guard/bin/Release/net9.0/BiasGuard.dll C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/guard-before.json C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\embedding-sft8-01/after-runtime/TensorCore.dll
```

Exit 0. [Receipt](guard-before-receipt.json).

```text
dotnet build 00.TensorCore/TensorCore.csproj -c Release --no-restore --nologo -p:BuildProjectReferences=false -p:DirectoryBuildPropsPath=C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/isolated-tensor.props
```

Exit 0. [Receipt](tensor-build-receipt.json).

```text
dotnet C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/bias-guard/bin/Release/net9.0/BiasGuard.dll C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/guard-after.json C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/tensor-build/TensorCore.dll
```

Exit 0. [Receipt](guard-after-receipt.json).

```text
dotnet "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\linear-bias-sft8-01/after-runtime/EmbeddingSftHarness.dll" "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\linear-bias-sft8-01" after "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/tensor-build/TensorCore.dll"
```

Exit 0. [Receipt](after/command-receipt.json).

```text
node C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/score.cjs
```

Exit 0. [Receipt](scorer-receipt.json).
