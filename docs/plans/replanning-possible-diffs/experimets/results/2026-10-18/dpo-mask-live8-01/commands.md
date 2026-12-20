# Real commands and exits

```text
dotnet build C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/dpo-mask-live8-01/harness/DpoLive.csproj -c Release --nologo
```

Exit 0. [Receipt](harness-build-receipt.json).

```text
dotnet "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\dpo-mask-live8-01/harness/bin/Release/net9.0/Rp01SimulationDpo.dll" "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\dpo-mask-live8-01" before "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/dpo-mask-live8-01/native-runtime/DPO.dll"
```

Exit 0. [Receipt](before/command-receipt.json).

```text
dotnet build 11.DPO/DPO.csproj -c Release --no-restore --nologo -p:BuildProjectReferences=false -p:DirectoryBuildPropsPath=C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/dpo-mask-live8-01/isolated-dpo.props
```

Exit 0. [Receipt](dpo-build-receipt.json).

```text
dotnet "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\dpo-mask-live8-01/after-runtime/Rp01SimulationDpo.dll" "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\dpo-mask-live8-01" after "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/dpo-mask-live8-01/dpo-build/DPO.dll"
```

Exit 0. [Receipt](after/command-receipt.json).

```text
node C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/dpo-mask-live8-01/score.cjs
```

Exit 0. [Receipt](scorer-receipt.json).
