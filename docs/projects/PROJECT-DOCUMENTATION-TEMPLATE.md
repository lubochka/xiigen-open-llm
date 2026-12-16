# Project Documentation Template

Status: the common D0 standard. This file sets the obligatory format for future `docs/projects/*.md` and the extension `docs/PROJECT-DOC.md`. It is not documentation of a concrete project.

## 0. A short map for Luba

Write 3-7 sentences in plain language:

- what this project or repository is;
- which user or system flow passes through it;
- which data come in and go out;
- what already works;
- what is a skeleton, bootstrap, partial, legacy or planned.

This must not be replaced by a list of classes. Luba must understand the role of the project without reading the code.

## 1. A simple UML for draw.io

The diagram is obligatory. Use PlantUML or Mermaid that can be imported into draw.io. The preferred format:

```plantuml
@startuml
title <project-id> - <human title>

class "Input component" as InputComponent {
  accepts a request
}

class "Main machine" as MainMachine {
  performs the current logic
}

class "Result" as OutputComponent {
  returns the answer
}

InputComponent --> MainMachine : <DTO/input data>
MainMachine --> OutputComponent : <DTO/output data>

note right of InputComponent
STATUS: <full/partial/bootstrap/skeleton>
What it does in human language.
end note

note right of MainMachine
STATUS: <full/partial/bootstrap/skeleton>
Which logic really works now.
end note

note right of OutputComponent
STATUS: <full/partial/bootstrap/skeleton>
What the next layer receives.
end note
@enduml
```

After the diagram a legend is obligatory:

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `<ClassOrComponent>` | A human explanation | `Full/Partial/Bootstrap/Skeleton/Legacy/Planned` | `relative/path` |

### 1.1 Simulations for every UML connection

Every arrow of the diagram has to have an example input, branch/simulation and an expected result.

| Connection | Example input | Simulation of the branch | Expected result | What must not be taken for the result |
|---|---|---|---|---|
| `A -> B` | `Prompt="добавь doc"` ("add a doc") | `A` builds a request and passes it to `B` | `B` receives a typed DTO, not a raw guess | JSON/report does not replace a real call |

The rule: if there is an arrow in the UML but no simulation row, the document is not accepted.

## 2. Algorithms without code, in plain language

For every important algorithm fill in a separate block.

### 2.N <human name of the algorithm>

Analogy: explain the algorithm by an everyday example.

The passport of the current implementation:

| Field | Value |
|---|---|
| Class | `<ExactClass>` |
| Method/function | `<ExactMethod>(<parameters>)` |
| File and line | `relative/path/File.cs:line` |
| Input parameters/DTO | `<RequestDto>`: fields and example values |
| Output DTO/result | `<ResponseDto>`: fields and example values |
| Status | `Full/Partial/Bootstrap/Skeleton/Legacy/Planned` |

The steps of the current algorithm:

1. What comes in, with an example value.
2. Which fields or internal state are read.
3. Which branch is chosen and why.
4. What is created or changed.
5. What is returned outside.

Branches and simulations:

| Branch | Example input | Why it is chosen | Expected result | Check/QA |
|---|---|---|---|---|
| `<branch>` | `<concrete value>` | `<condition>` | `<output>` | `<test/e2e/manual gap>` |

What the algorithm does NOT do:

- does not use regex/BM25/KNN/dictionary as a hidden trainable semantic authority;
- does not pass skeleton/bootstrap/JSON/report off as real code or a trained model;
- does not accept host-side ranking as the final semantic decision if the core must decide itself;
- does not claim checkpoint/model readiness without manifest, locator, fresh-load and continue-training evidence.

## 3. Where the logic sits in the code

It has to be explained where the logic is and why exactly these files matter.

| Logic | File | Why this place matters | What it proves | What it does not prove |
|---|---|---|---|---|
| `<algorithm>` | `relative/path/File.cs:line` | `<why>` | `<current behavior>` | `<missing evidence>` |

## 4. Short important code quotes

Quotes must be short. The file must be read before it is quoted. Every quote has to have an exact reference and an explanation WHY/HOW/WHAT.

Example:

> **Why it matters:** this line shows an honest skeleton status: the machine saves safe fields but does no semantic inference.
>
> **What enters:** `PromptToTaskRequest` with a hash and constraints.
>
> **What comes out:** a response with the status `not_ready`.
>
> **What it does not prove:** the presence of a trained model or the quality of inference.

```csharp
// relative/path/File.cs:42
TaskType = "not_ready_no_semantic_task";
```

Obligatory rules:

- a reference of the format `relative/path/File.ext:line` or `relative/path/File.ext:line-line`;
- do not refer to future code;
- do not quote long blocks;
- if the code calls another method, explain what happens inside or give a separate quote;
- if the logic is skeleton/bootstrap/partial, write this right next to the quote.

## 5. Test, e2e and QA mapping

Every UML link and every branch of an algorithm must have a check or an honest gap.

| Behaviour | Level of the check | Current evidence | Status | Next work order if there is a gap |
|---|---|---|---|---|
| `<branch/connection>` | `unit/integration/e2e/host/QA/negative/untrained/trained/regression` | `<test/report/manual gap>` | `covered/gap/not applicable` | `<DOC-WO-XX or code WO>` |

If real code or an algorithm is required, a row must not be closed by a JSON, PowerShell, a smoke report or a static validator alone.

## 6. Anti-false-done checks

Before accepting a document check:

| Gate | What must be visible |
|---|---|
| Human-readable | The explanation in plain words is understandable without reading code as the first step |
| UML | PlantUML/Mermaid can be imported into draw.io |
| UML simulations | Every arrow has an example input and an expected result |
| Algorithms | Every algorithm has a class, method/function, parameters, output and the current steps |
| Code refs | Short quotes have exact line refs and a WHY/HOW/WHAT explanation |
| Status honesty | Skeleton/bootstrap/partial/legacy are named directly |
| No JSON-only done | JSON/PowerShell/report/smoke evidence does not replace real code |
| No hidden deterministic shortcut | BM25/KNN/regex/dictionary are not hidden as a trainable unit |
| Trainable claim | There are a checkpoint, manifest, locator, fresh-load, continue-training and metrics if claim = trained |
| Testability | Every branch is linked with unit/integration/e2e/QA/negative/untrained/trained/regression or an honest gap |

## 7. Status table

| Component | File | Status | What really works now |
|---|---|---|---|
| `<Class>` | `relative/path/File.cs` | `✅ Full / ⚠️ Partial / 🔶 Skeleton / ✅ Bootstrap / ✅ Hardcoded / Legacy / Planned` | Concrete methods, return values and gaps |

## 8. Hierarchy, if there is ILearningMachine/ILogical*

If a document concerns `ILearningMachine`, `ILogicalOrchestrator`, `ILogicalFlow`, `ILogicalUnit` or a host/plugin path, the section is obligatory.

```text
Level 5: ILearningMachine<TDomain>
  Accepts: LearningBatch<TDomain> / LearningEvaluationSet<TDomain>
  Returns: LearningBatchResult / LearningEvaluationResult / LearningMachineExport
  Role: trains, evaluates, exports and imports a trainable domain.

Level 4: ILogicalOrchestrator
  Accepts: LogicalOrchestratorRequest
  Returns: LogicalOrchestratorResult
  Role: chooses and launches a flow.

Level 3: ILogicalFlow<TInput>
  Accepts: LogicalFlowRequest<TInput>
  Returns: LogicalFlowResult
  Role: leads a scenario end-to-end.

Level 2: ILogicalUnit<TInput,TOutput>
  Accepts: LogicalUnitRequest<TInput>
  Returns: LogicalUnitResult<TOutput>
  Role: performs one step of the chain.

Level 1: ILearningMachinePair<TPersonal,TGlobal>
  Accepts: personal/global machine legs
  Returns: sync/pull OperationResult<bool>
  Role: separates the user adaptive and common/global state.
```

Add a sequence/flow diagram for the host path and sign the type of data on every arrow.

## 9. Sources and drift check

Before the final status of the document compare:

- `docs/SUBPROJECT-MAP.md`;
- `docs/ARCHITECTURE.md`;
- `docs/COMPONENT-INTERFACES.md`;
- source files that are quoted;
- tests/QA evidence if a coverage claim is made.

The final line of the document:

```text
Documentation status: <draft/pass/repair-required>
Last verified against source: <date>
Known gaps: <short list or none>
```
