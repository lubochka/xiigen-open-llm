# Commands and outputs

The working folder of all commands is the folder of this packet. The auxiliary `node prepare.cjs` created only inputs/harness before the baseline, exit 0. `node finalize-evidence.cjs` composes the report from the saved files, without new model calls.

## Build of the harness

```text
dotnet build harness/IngressHarness.csproj -c Release --nologo
```

Exit 0. [Receipt](harness-build-receipt.json).

## Unsuccessful isolation of Tools

```text
dotnet build C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/27.TranslationDomain.Tools.csproj -c Release --no-restore --nologo -p:BuildProjectReferences=false -p:OutputPath=C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\translation-memory-ingress-01/after-build/ -p:IntermediateOutputPath=C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\translation-memory-ingress-01/tools-obj/Release/net9.0/
```

Exit 1. [Receipt](tools-build-receipt.json).

## Successful build of Tools

```text
dotnet build C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/27.TranslationDomain.Tools.csproj -c Release --no-restore --nologo -p:BuildProjectReferences=false -p:DirectoryBuildPropsPath=C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\translation-memory-ingress-01/isolated-build.props
```

Exit 0. [Receipt](tools-build-02-receipt.json).

## Baseline: before the change of the source

```text
dotnet "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\translation-memory-ingress-01/harness/bin/Release/net9.0/IngressHarness.dll" "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\translation-memory-ingress-01" before "C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/bin/Release/net9.0/27.TranslationDomain.Tools.dll"
```

Exit 0. [Receipt](before/command-receipt.json).

## After the correction

```text
dotnet "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\translation-memory-ingress-01/harness/bin/Release/net9.0/IngressHarness.dll" "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\translation-memory-ingress-01" after "C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\translation-memory-ingress-01/after-build/27.TranslationDomain.Tools.dll"
```

Exit 0. [Receipt](after/command-receipt.json).

## Evaluation of the saved answers

```text
node score.cjs
```

Exit 0. [Receipt](score-command.json).

Git before the source edits: `git fetch origin --prune`, exit 0; HEAD and the upstream coincided, origin/main is an ancestor of HEAD, unmerged paths are absent. Commit/push were not performed.
