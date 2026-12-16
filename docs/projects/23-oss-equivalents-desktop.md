# 23.OssEquivalents.Desktop — implementation documentation

## 0. A short map for Luba

`23.OssEquivalents.Desktop` is a Windows Forms explorer window for a manual look at demos from the project `23.OssEquivalents`. The user chooses one of four scenarios in a list and presses the launch button; the form shows the text result on the right and the status at the bottom. UI events and demonstration data pass through this project: JSON for MCP, Markdown with frontmatter, dictionaries for schema validation, a temporary SQLite database for a state-machine checkpoint. This is not a production plugin runtime, not a real MCP host, not an external AI runtime and not a trained `ILearningMachine`; this is a local desktop harness that calls already existing helper classes.

## 1. A simple UML for draw.io

```mermaid
classDiagram
    class Program {
      +Main()
    }
    class MainForm {
      -List~demo~
      +MainForm()
      -InitializeLayout()
      -RunSelectedAsync()
      -RunMcpDemoAsync()
      -RunFrontmatterDemoAsync()
      -RunSchemaValidatorDemoAsync()
      -RunStateMachineDemoAsync()
    }
    class OssEquivalentsCore {
      McpToolDispatcher
      FrontmatterParser
      SchemaValidator
      InMemoryStructuredLlmClient
      AgentStateMachine
      StateCheckpointer
    }
    class WinFormsOutput {
      TextBox output
      StatusStrip status
    }

    Program --> MainForm : Application.Run(new MainForm())
    MainForm --> OssEquivalentsCore : selected demo runner
    MainForm --> WinFormsOutput : text/status update
    OssEquivalentsCore --> WinFormsOutput : demo result text

    note for Program "FULL\nThe WinForms entry point: configures ApplicationConfiguration and opens MainForm."
    note for MainForm "FULL FOR THE DEMO\nCreates the list of scenarios, the launch button and puts out the result of the chosen helper demo."
    note for OssEquivalentsCore "FULL/DEMO DEPENDENCY\nReal helper classes from 23.OssEquivalents are called with local examples."
    note for WinFormsOutput "FULL FOR THE DEMO\nShows the text result and the status; is not production host evidence."
```

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `Program` | Launches the WinForms application and creates the form | ✅ Full for the desktop entrypoint | `23.OssEquivalents.Desktop/Program.cs` |
| `MainForm` | Builds the UI, stores the list of demo-runner functions and launches the chosen scenario | ✅ Full for the demo harness | `23.OssEquivalents.Desktop/MainForm.cs` |
| `OssEquivalentsCore` | A set of helper classes from the neighbouring project that the form demonstrates | ✅ A real dependency but not a desktop runtime by itself | `23.OssEquivalents` |
| `WinFormsOutput` | A text field and a status strip for the result | ✅ Full for a manual look | `23.OssEquivalents.Desktop/MainForm.cs` |

### 1.1 Simulations for every UML connection

| Link | Example input | What happens | Expected result | What is forbidden to accept as the result |
|---|---|---|---|---|
| `Program -> MainForm` | The user launches the `.exe` | `Main()` calls `ApplicationConfiguration.Initialize()` and `Application.Run(new MainForm())` | The window `Sub-project 23 — OSS Equivalents Explorer` opens | This does not prove a production plugin integration or a host runtime |
| `MainForm -> OssEquivalentsCore` | `MCP — Tool registration + dispatch over JSON` is chosen in the list | `RunSelectedAsync()` takes the runner from `_demos` and calls `RunMcpDemoAsync()` | `McpToolDispatcher` is created, `ping` is registered, the known/unknown/malformed requests are checked | This is not a real MCP server/host, only a local dispatcher demo |
| `MainForm -> WinFormsOutput` | The runner returned the string `Dispatch (known tool): ...` | The form adds the text to `_outputBox` and sets the status `Done.` | The user sees the demo protocol in the TextBox | Text in the UI is not runtime QA or model evidence |
| `OssEquivalentsCore -> WinFormsOutput` | `AgentStateMachine` returned the final state | The demo formats `Run succeeded`, `Checkpoints saved`, `finalAnswer` | A summary and the last checkpoint record appear in the UI | A temporary SQLite record does not prove a production asset lifecycle |

## 2. Algorithms without code in plain language

### 2.1 Launching the WinForms window

An analogy: this is like opening a showcase with buttons for demonstrating tools; the showcase itself does not perform a production integration, it only lets a person press a demo.

| Field | Value |
|---|---|
| Class | `Program` |
| Method/function | `Main()` |
| File and line | `23.OssEquivalents.Desktop/Program.cs:8` |
| Input parameters/DTO | There are no parameters; the input is the launch of the Windows process |
| Output DTO/result | There is no DTO; a WinForms message loop with `MainForm` is created |
| Status | ✅ Full for the desktop entrypoint |

The steps of the current algorithm:

1. Windows launches the application.
2. `ApplicationConfiguration.Initialize()` applies the standard WinForms configuration.
3. `Application.Run(new MainForm())` creates the form and holds the message loop.
4. No external AI, MCP host or plugin host is launched.

Branches and simulations:

| Branch | Example input | Why it is chosen | Expected result | Check/QA |
|---|---|---|---|---|
| A normal launch | Launching the desktop exe | The method has no conditions | The window is created through `MainForm` | No direct UI automation test was found |

### 2.2 Building the list of demos and the UI

An analogy: the form makes a tasting menu: four dishes are written down in advance, and the button launches the chosen one.

| Field | Value |
|---|---|
| Class | `MainForm` |
| Method/function | `MainForm()` and `InitializeLayout()` |
| File and line | `23.OssEquivalents.Desktop/MainForm.cs:24`, `23.OssEquivalents.Desktop/MainForm.cs:37` |
| Input parameters/DTO | There are no parameters; the internal `_demos` contains `(string Name, Func<Task<string>> Run)` |
| Output DTO/result | UI controls: `ListBox`, `Button`, `TextBox`, `StatusStrip` |
| Status | ✅ Full for the demo UI |

The steps of the current algorithm:

1. The constructor creates four `_demos` records: MCP, frontmatter, schema validator, state machine.
2. `InitializeLayout()` creates the split layout.
3. The left panel receives the list of demos and the button `Run selected demo`.
4. The right panel receives a read-only `TextBox`.
5. The status strip starts with the text `Ready`.

Branches and simulations:

| Branch | Example input | Why it is chosen | Expected result | Check/QA |
|---|---|---|---|---|
| There are demos | `_demos.Count = 4` | The list is filled in the constructor | The first element is chosen automatically | Source evidence |
| No demos | `_demos.Count = 0` theoretically | The code checks `Items.Count > 0` | SelectedIndex is not set | Not covered by a separate UI test |

### 2.3 Launching the chosen demo

An analogy: the button takes the chosen card from the list, temporarily closes itself against a repeated press, launches the work and shows the result.

| Field | Value |
|---|---|
| Class | `MainForm` |
| Method/function | `RunSelectedAsync()` |
| File and line | `23.OssEquivalents.Desktop/MainForm.cs:78` |
| Input parameters/DTO | SelectedIndex from `_demoList`; for example `0` for MCP |
| Output DTO/result | Side effects: `_outputBox.Text`, `_statusLabel.Text`, `_runButton.Enabled` |
| Status | ✅ Full for the demo runner |

The steps of the current algorithm:

1. The method reads the chosen index.
2. If the index is out of range, the method returns silently.
3. For a correct index it takes `(name, runner)` from `_demos`.
4. Switches the button off, writes the status `Running ...`, clears the output header.
5. Calls the runner and adds the result to `_outputBox`.
6. On an exception prints the exception and sets `Failed.`
7. Switches the button on again in `finally`.

Branches and simulations:

| Branch | Example input | Why it is chosen | Expected result | Check/QA |
|---|---|---|---|---|
| Nothing is chosen | `SelectedIndex = -1` | The index is less than 0 | The method returns without a launch | Source evidence |
| A successful runner | `SelectedIndex = 1` | The runner returns a string | The output contains the result, the status is `Done.` | Source evidence |
| The runner throws an exception | Any demo function threw an exception | `catch (Exception ex)` | The output contains `[unexpected exception]`, the status is `Failed.` | UI-specific test gap |

### 2.4 MCP demo

An analogy: this is a local dispatcher of a reception: it knows one tool, `ping`, therefore it gives a familiar request to the handler, an unknown one returns an error envelope, and broken JSON breaks at parsing.

| Field | Value |
|---|---|
| Class | `MainForm` |
| Method/function | `RunMcpDemoAsync()` |
| File and line | `23.OssEquivalents.Desktop/MainForm.cs:107` |
| Input parameters/DTO | Internal JSON strings: `{"toolName":"ping","arguments":{"text":"hello"}}`, unknown tool, malformed JSON |
| Output DTO/result | `Task<string>` with a text report for the UI |
| Status | ✅ Full demo branch on top of `McpToolDispatcher` |

What it does NOT do: it does not open socket/server, does not integrate with a real MCP host, does not prove a plugin runtime.

### 2.5 Frontmatter demo

An analogy: this is a small check of a book cover: the parser separates the fields `name/description/version` from the Markdown body and separately shows the error of an unclosed cover.

| Field | Value |
|---|---|
| Class | `MainForm` |
| Method/function | `RunFrontmatterDemoAsync()` |
| File and line | `23.OssEquivalents.Desktop/MainForm.cs:150` |
| Input parameters/DTO | A Markdown sample string with a YAML-like delimiter |
| Output DTO/result | `Task<string>` with metadata/content and a malformed branch |
| Status | ✅ Full demo branch on top of `FrontmatterParser` |

What it does NOT do: it does not scan real skill folders, does not prove an extension install/runtime.

### 2.6 The schema validator and retry demo

An analogy: first a questionnaire is checked by the rules, then an LLM imitator brings a bad questionnaire twice and a right one the third time.

| Field | Value |
|---|---|
| Class | `MainForm` |
| Method/function | `RunSchemaValidatorDemoAsync()` |
| File and line | `23.OssEquivalents.Desktop/MainForm.cs:190` |
| Input parameters/DTO | `Dictionary<string, object>` schema, good/bad values, `ConversationMessage("user", "Pick a skill.")` |
| Output DTO/result | `Task<string>` with the validation results and the keys of the validated dictionary |
| Status | ✅ Full demo branch with an in-memory client |

What it does NOT do: it does not call an external AI runtime; `InMemoryStructuredLlmClient` is a deterministic test/demo double.

### 2.7 The state machine and checkpoint demo

An analogy: this is a toy route of three stations: analyze adds a plan, execute adds a result, respond assembles the final answer, and the checkpoint records the stops into a temporary SQLite database.

| Field | Value |
|---|---|
| Class | `MainForm` |
| Method/function | `RunStateMachineDemoAsync()` |
| File and line | `23.OssEquivalents.Desktop/MainForm.cs:248` |
| Input parameters/DTO | `Dictionary<string, object> { ["task"] = "demo task" }` |
| Output DTO/result | `Task<string>` with success, the checkpoint count, the final keys and the latest checkpoint |
| Status | ✅ Full demo branch with a temp SQLite file |

What it does NOT do: it does not prove a production state lifecycle, a model asset lifecycle, fresh-load/continue-training or a trained semantic state machine.

## 3. Where the logic sits in the code

| Logic | File | Why this place matters | What it proves | What it does not prove |
|---|---|---|---|---|
| Desktop entrypoint | `23.OssEquivalents.Desktop/Program.cs:8` | The WinForms process begins here | The form is launched through `Application.Run(new MainForm())` | Does not prove a host/plugin integration |
| Demo registration | `23.OssEquivalents.Desktop/MainForm.cs:24-35` | The list of scenarios is fixed here | The UI has four demo-runner functions | Does not prove full coverage of all `23.OssEquivalents` classes |
| UI layout | `23.OssEquivalents.Desktop/MainForm.cs:37-76` | The controls and the click handler are created here | The list, the button, the output and the status are really linked | Does not prove UI automation coverage |
| Selected runner | `23.OssEquivalents.Desktop/MainForm.cs:78-103` | The chosen demo is executed here and the exception is handled | The status/button/output are updated | Does not prove the quality of the helper algorithms |
| Core dependency | `23.OssEquivalents.Desktop/OssEquivalents.Desktop.csproj:14-16` | The desktop project refers to `23.OssEquivalents` | The demo calls the neighbouring core project | Does not prove production plugin packaging |

## 4. Short important code quotes

> **Why it matters:** the entrypoint shows the real boundary of the project: this is a WinForms application that opens `MainForm`.
>
> **What enters:** the launch of the Windows process.
>
> **What comes out:** a message loop with the form.
>
> **What it does not prove:** a production plugin runtime, a real MCP host or an external AI runtime.

`23.OssEquivalents.Desktop/Program.cs:8-12`

```csharp
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
```

> **Why it matters:** the `_demos` list shows the actual scope of the desktop harness: four demonstrations and not the whole set of OSS-equivalent functions.
>
> **What enters:** the constructor of the form without parameters.
>
> **What comes out:** the list `(Name, Run)` with runner functions.
>
> **What it does not prove:** a production workflow or a trained router.

`23.OssEquivalents.Desktop/MainForm.cs:24-35`

```csharp
    public MainForm()
    {
        _demos =
        [
            ("MCP — Tool registration + dispatch over JSON",      RunMcpDemoAsync),
            ("Frontmatter — gray-matter equivalent parsing",      RunFrontmatterDemoAsync),
            ("Schema validator — zod equivalent + retry loop",    RunSchemaValidatorDemoAsync),
            ("State machine — LangGraph equivalent + SQLite ckpt",RunStateMachineDemoAsync),
        ];

        InitializeLayout();
    }
```

> **Why it matters:** it is visible here that launching a demo is a UI side effect: the button is switched off, status/output are updated, exceptions are printed into the text field.
>
> **What enters:** the chosen index in `_demoList`.
>
> **What comes out:** the string result of the demo runner in `_outputBox`.
>
> **What it does not prove:** that the scenario was checked in real host automation.

`23.OssEquivalents.Desktop/MainForm.cs:78-103`

```csharp
    private async Task RunSelectedAsync()
    {
        int index = _demoList.SelectedIndex;
        if (index < 0 || index >= _demos.Count) return;

        var (name, runner) = _demos[index];
        _runButton.Enabled = false;
        _statusLabel.Text  = $"Running {name}...";
        _outputBox.Text    = $"=== {name} ===\r\n\r\n";

        try
        {
            string result = await runner();
            _outputBox.AppendText(result);
            _statusLabel.Text = "Done.";
        }
        catch (Exception ex)
        {
            _outputBox.AppendText($"[unexpected exception]\r\n{ex}");
            _statusLabel.Text = "Failed.";
        }
        finally
        {
            _runButton.Enabled = true;
        }
    }
```

> **Why it matters:** the MCP demo registers only a local `ping`; this is a dispatcher demonstration, not a server.
>
> **What enters:** a JSON request with `toolName`.
>
> **What comes out:** a text report of the known/unknown/malformed branches.
>
> **What it does not prove:** a real MCP host, network transport or plugin execution.

`23.OssEquivalents.Desktop/MainForm.cs:107-146`

```csharp
    private async Task<string> RunMcpDemoAsync()
    {
        var dispatcher = new McpToolDispatcher();

        // Register a single read-only "ping" tool that echoes its arguments back.
        dispatcher.Register(
            new McpToolDefinition(
                Name:             "ping",
                Description:      "Echoes the arguments back to the caller",
                ParameterSchema:  new Dictionary<string, object> { ["text"] = "string" }),
            args => Task.FromResult(new Dictionary<string, object>
            {
                ["echo"]      = args.GetValueOrDefault("text") ?? "<no text>",
                ["timestamp"] = DateTimeOffset.UtcNow.ToString("O"),
            }));

        var output = new StringBuilder();
        output.AppendLine($"Registered tools: {dispatcher.Definitions.Count}");
        foreach (var definition in dispatcher.Definitions)
            output.AppendLine($"  - {definition.Name}: {definition.Description}");
        output.AppendLine();

        // Dispatch a well-formed request to the registered tool.
        string okJson = "{\"toolName\":\"ping\",\"arguments\":{\"text\":\"hello\"}}";
        var okResult  = await dispatcher.DispatchAsync(okJson);
        output.AppendLine($"Dispatch (known tool): {okResult.Value}");

        // Dispatch a request for an unknown tool — should produce an error response.
        string unknownJson = "{\"toolName\":\"missing\",\"arguments\":{}}";
        var unknownResult  = await dispatcher.DispatchAsync(unknownJson);
        output.AppendLine($"Dispatch (unknown):   {unknownResult.Value}");

        // Dispatch invalid JSON — should produce a parse failure result.
        var malformedResult = await dispatcher.DispatchAsync("{not valid json");
        output.AppendLine(malformedResult.IsSuccess
            ? $"Dispatch (malformed): unexpectedly succeeded with {malformedResult.Value}"
            : $"Dispatch (malformed): failure {malformedResult.ErrorCode} — {malformedResult.ErrorMessage}");

        return output.ToString();
    }
```

> **Why it matters:** the retry demo uses `InMemoryStructuredLlmClient`, therefore this is a deterministic demo double and not an external AI.
>
> **What enters:** three JSON responses given in advance and a schema.
>
> **What comes out:** a validated dictionary after the retry.
>
> **What it does not prove:** a permission to use external AI or the quality of real structured generation.

`23.OssEquivalents.Desktop/MainForm.cs:223-243`

```csharp
        // Use the InMemoryStructuredLlmClient to demonstrate the schema-retry loop.
        // The client returns invalid JSON twice, then a valid object on the third call.
        var inMemoryClient = new InMemoryStructuredLlmClient(
        [
            "{\"name\": \"skill-A\"}",                                      // missing required field
            "{\"name\": \"skill-A\", \"confidence\": \"oops\"}",            // wrong type
            "{\"name\": \"skill-A\", \"confidence\": 0.91, \"tags\": []}",  // valid
        ]);

        var clientResult = await inMemoryClient.SendWithSchemaAsync(
            messageHistory:    new List<ConversationMessage> { new("user", "Pick a skill.") },
            expectedSchema:    schema,
            maximumRetryCount: 3);

        sb.AppendLine($"Structured LLM retry result: success = {clientResult.IsSuccess}");
        if (clientResult.IsSuccess)
            sb.AppendLine($"  validated dictionary keys: {string.Join(", ", clientResult.Value!.Keys)}");
        else
            sb.AppendLine($"  failure: {clientResult.ErrorMessage}");

        return sb.ToString();
```

> **Why it matters:** the state-machine demo writes a checkpoint into a temporary SQLite file and then reads the latest checkpoint. This is a useful demonstration of persistence but scoped to the demo run.
>
> **What enters:** `initialState` with `task = "demo task"`.
>
> **What comes out:** the final state and a summary of the latest checkpoint.
>
> **What it does not prove:** a production asset lifecycle, fresh-load model evidence or a trained state machine.

`23.OssEquivalents.Desktop/MainForm.cs:248-316`

```csharp
    private async Task<string> RunStateMachineDemoAsync()
    {
        // SQLite checkpointer writes to a temp file scoped to this demo run.
        string tempDb = Path.Combine(Path.GetTempPath(), $"oss-23-demo-{Guid.NewGuid():N}.sqlite");

        await using var checkpointer = new StateCheckpointer(tempDb);
        var machine = new AgentStateMachine(checkpointer);

        // Three nodes: analyze → execute → respond.
        machine.AddNode(new AgentStateNode("analyze",
            state =>
            {
                var next = new Dictionary<string, object>(state) { ["plan"] = "do work" };
                return Task.FromResult(next);
            }));

        machine.AddNode(new AgentStateNode("execute",
            state =>
            {
                var next = new Dictionary<string, object>(state) { ["resultText"] = "done" };
                return Task.FromResult(next);
            }));

        machine.AddNode(new AgentStateNode("respond",
            state =>
            {
                var next = new Dictionary<string, object>(state) { ["finalAnswer"] = $"answer: {state["resultText"]}" };
                return Task.FromResult(next);
            }));

        // Linear conditional edges that always advance to the next stage.
        machine.AddConditionalEdge("analyze", _ => true, "execute");
        machine.AddConditionalEdge("execute", _ => true, "respond");
        machine.AddConditionalEdge("respond", _ => true, "done");

        var initialState = new Dictionary<string, object> { ["task"] = "demo task" };

        var result = await machine.RunAsync(initialState,
            startingStateName:  "analyze",
            terminalStateName:  "done");

        var sb = new StringBuilder();
        sb.AppendLine($"Run succeeded: {result.IsSuccess}");
        sb.AppendLine($"Checkpoints saved during run: {machine.CheckpointsSaved}");

        if (result.IsSuccess)
        {
            sb.AppendLine($"Final state keys: {string.Join(", ", result.Value!.Keys)}");
            sb.AppendLine($"finalAnswer = {result.Value!.GetValueOrDefault("finalAnswer")}");
        }
        else
        {
            sb.AppendLine($"Failure: {result.ErrorMessage} ({result.ErrorCode})");
        }

        // Read the latest checkpoint back out of SQLite to prove persistence.
        var latest = await checkpointer.LoadLatestAsync();
        if (latest.IsSuccess)
        {
            sb.AppendLine();
            sb.AppendLine($"Latest checkpoint state name: {latest.Value.StateName}");
            sb.AppendLine($"Latest checkpoint keys: {string.Join(", ", latest.Value.StateData.Keys)}");
        }

        // Best-effort cleanup of the temp database file.
        try { File.Delete(tempDb); } catch { /* ignore on Windows file lock */ }

        return sb.ToString();
    }
```

> **Why it matters:** `.csproj` fixes the desktop nature of the project: a Windows Forms executable plus a reference to the core project.
>
> **What enters:** the build of the desktop project.
>
> **What comes out:** a WinExe with a project reference to `23.OssEquivalents`.
>
> **What it does not prove:** an extension package, a plugin host or a runtime integration.

`23.OssEquivalents.Desktop/OssEquivalents.Desktop.csproj:3-16`

```xml
  <PropertyGroup>
    <!-- Windows Forms desktop host for the OSS-equivalents demos. -->
    <OutputType>WinExe</OutputType>
    <TargetFramework>net9.0-windows</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>OssEquivalents.Desktop</RootNamespace>
    <AssemblyName>OssEquivalents.Desktop</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\23.OssEquivalents\OssEquivalents.csproj" />
  </ItemGroup>
```

## 5. Test, e2e and QA mapping (QA/test mapping)

In this documentation subphase the tests were read/compared but not launched. There is no direct UI automation test for `23.OssEquivalents.Desktop` in the found references.

| Behaviour | Level of the check | Current evidence | Status | Next work order if there is a gap |
|---|---|---|---|---|
| `Program.Main` opens `MainForm` | source/static | `23.OssEquivalents.Desktop/Program.cs:8-12` | source-covered | UI automation gap |
| The list of four demo-runner scenarios | source/static | `23.OssEquivalents.Desktop/MainForm.cs:24-35` | source-covered | UI automation gap |
| MCP known/unknown/malformed behavior | unit tests for core helper | `Tests/OssEquivalentsTests.cs:142-188` | helper-covered, desktop not directly tested | Desktop UI test if needed |
| Frontmatter parse/malformed behavior | unit tests for core helper | `Tests/OssEquivalentsTests.cs:11-68` | helper-covered, desktop not directly tested | Desktop UI test if needed |
| Schema validator and structured retry | unit tests for core helper | `Tests/OssEquivalentsTests.cs:202-255` and surrounding structured-client tests | helper-covered, desktop not directly tested | Desktop UI test if needed |
| State machine checkpoint | unit tests for core helper | `Tests/OssEquivalentsTests.cs:335-455` | helper-covered, desktop not directly tested | Desktop UI test if needed |
| Production plugin/host runtime | none in this project | Desktop source is WinForms harness only | gap/not claimed | Future host-specific work order |

## 6. Anti-false-done checks

| Gate | The check for D4H |
|---|---|
| Human-readable | The document explains the desktop harness in plain language before the details of the code |
| UML | There is a Mermaid class diagram and it can be imported into draw.io |
| UML simulations | Every arrow of the diagram has an example and an expected result |
| Algorithms | `Program.Main`, `MainForm`, `RunSelectedAsync`, the four demo-runner branches are described with the methods and the inputs/outputs |
| Code refs | The quotes are short/medium, with exact line refs and WHY/HOW/WHAT |
| Status honesty | The project is called demo/harness and not a production runtime |
| No JSON-only done | The MCP/schema JSON strings are demo inputs, not evidence of a full runtime integration |
| No hidden deterministic shortcut | The in-memory client, the temp SQLite and the helper demos are not called a trained semantic authority |
| Trainable claim | There is no claim of a trained `ILearningMachine`; the checkpoint demo is not a model asset lifecycle |
| Testability | There are a helper-test mapping and an honest gap on direct desktop UI automation |

## 7. Status table

| Component | File | Status | What really works now |
|---|---|---|---|
| `Program` | `23.OssEquivalents.Desktop/Program.cs` | ✅ Full | `Main()` initializes WinForms and launches `MainForm` |
| `MainForm` | `23.OssEquivalents.Desktop/MainForm.cs` | ✅ Full for the demo harness | Creates the list of demos, the layout, the button, the output/status controls |
| `RunSelectedAsync` | `23.OssEquivalents.Desktop/MainForm.cs` | ✅ Full for the demo runner | Checks the index, switches the button off, launches the runner, writes success/failure into the UI |
| `RunMcpDemoAsync` | `23.OssEquivalents.Desktop/MainForm.cs` | ✅ Full demo branch | Registers a local `ping`, calls known/unknown/malformed JSON |
| `RunFrontmatterDemoAsync` | `23.OssEquivalents.Desktop/MainForm.cs` | ✅ Full demo branch | Parses a sample Markdown and a malformed frontmatter |
| `RunSchemaValidatorDemoAsync` | `23.OssEquivalents.Desktop/MainForm.cs` | ✅ Full demo branch | Validates good/bad dictionaries and a retry through `InMemoryStructuredLlmClient` |
| `RunStateMachineDemoAsync` | `23.OssEquivalents.Desktop/MainForm.cs` | ✅ Full demo branch | Creates a temp SQLite checkpoint, launches three state nodes, reads the latest checkpoint |
| `OssEquivalents.Desktop.csproj` | `23.OssEquivalents.Desktop/OssEquivalents.Desktop.csproj` | ✅ Full project wiring | `WinExe`, `net9.0-windows`, `UseWindowsForms`, a reference to `23.OssEquivalents` |

## 8. Hierarchy / runtime boundary

`23.OssEquivalents.Desktop` does not implement `ILearningMachine`, `ILogicalFlow` or `ILogicalUnit`. This is a Level 0 UI/demo shell around deterministic helpers. No export/import checkpoint for a trainable unit, manifest, locator, fresh-load or continue-training are shown here. The temporary SQLite database in `RunStateMachineDemoAsync()` is a checkpoint demo for the state machine and not the life cycle of a model.

## 9. Sources and drift check

Compared with:

- `23.OssEquivalents.Desktop/Program.cs`
- `23.OssEquivalents.Desktop/MainForm.cs`
- `23.OssEquivalents.Desktop/OssEquivalents.Desktop.csproj`
- `Tests/OssEquivalentsTests.cs`
- `docs/projects/PROJECT-DOCUMENTATION-TEMPLATE.md`
- `docs/projects/PROJECT-DOCUMENTATION-INDEX.md`
- `docs/projects/_status/coverage-matrix.json`

Documentation status: draft pending parent review  
Last verified against source: 2026-06-08  
Known gaps: there is no direct desktop UI automation test; production plugin/runtime evidence is not claimed
