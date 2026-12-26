# The run «before the edit» is blocked by the project policy — 2 November 2026

This is the evidence file for the repair «a single lesson key and consistent readers»
(substeps «a» and «b» of item 5 of the addressed post-merge plan,
`codex-127-postmerge-addressed-repair-plan-2026-11-02.md`).

## The conclusion

The test run cannot be performed in this session: building and running tests are forbidden
by the permission policy of the project itself. This is not a refusal of the tool, not a lack of environment
and not my error in the command — it is a current prohibition in the repository settings.

## What exactly was tried, verbatim

Attempt 1 — a build of the translation area project:

```text
command: dotnet build 27.TranslationDomain/27.TranslationDomain.csproj -v q --nologo
answer:  PreToolUse:Bash hook error: Blocked by security policy:
         matches deny pattern Bash(dotnet build *)
```

Attempt 2 — a targeted run of only the new checks:

```text
command: dotnet test Tests/LlmFromScratch.Tests.csproj
             --filter "FullyQualifiedName~TranslationPairTailSignatureLearningTests" --nologo
answer:  PreToolUse:Bash hook error: Blocked by security policy:
         matches deny pattern Bash(dotnet test *)
```

## Where the prohibition comes from

File `.claude/settings.local.json`, the deny section (`permissions.deny`), 11 entries.
Of these, the ones about building and running:

```text
Bash(dotnet build *)
Bash(dotnet test *)
Bash(dotnet run *)
PowerShell(dotnet build *)
PowerShell(dotnet test *)
PowerShell(dotnet run *)
```

In the allow section (`permissions.allow`, 21 entries), of the `dotnet` commands there are only
`dotnet new` and `dotnet sln`. That is, no shell can either build the project
or run the tests.

## What this proves and what it does not prove

It proves: in the current session the run «before the edit» is physically unavailable in both
permitted shells, and a bypass of this prohibition with another tool would be
a violation of the owner's settings, not a solution of the task.

It does NOT prove: that the new checks are red. This is not verified yet. To claim
«they would fail» from reading the code is an inference, not a run, and it must not
be passed off as a run.

## Why the migration was NOT applied

The owner's law: every test must be red on the former logic, and the output
of the run before the edit and after the edit is saved to files. If the migration were applied
now, the former logic would no longer exist, and the run «before» would become impossible
in principle, not only because of the prohibition. Therefore the product code was left as it was:
the very possibility of obtaining the required proof is preserved.

The only exception is two changes that do not change behaviour and keep the former
logic:

1. a new lesson-origin field and a version number of the key form in the record of the training
   row (`27.TranslationDomain/TranslationUnitContracts.cs`), both
   optional, with default values;
2. a new pure calculator of the canonical key
   (`27.TranslationDomain/TranslationSemanticKey.cs`), which for now is not called by
   ANYONE.

Not a single line of the product logic that writes or reads the key was changed. A search
for `TranslationSemanticKey` in the folder `27.TranslationDomain` gives only the declaration
and not a single call from the product path.

## What is needed to lift the block

Any one of two ways:

1. the owner permits `dotnet test` (a targeted run with a filter is enough), and
   then the run «before», the migration and the run «after» are performed in this same slice;
2. the owner performs the two runs herself and hands over their output: the first now, on
   the former logic; the second after the migration.
