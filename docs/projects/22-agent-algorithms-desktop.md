# 22.AgentAlgorithms.Desktop - implementation documentation

## 1. A human explanation

`22.AgentAlgorithms.Desktop` is a WinForms shell for a manual look at eight demonstrations from `22.AgentAlgorithms`. The project opens a window, shows a list of demo scenarios, launches the chosen scenario by a button and puts out the text result. This is convenient for Luba as a "showcase" of the algorithms: one can see which class is called and which approximate result is returned.

An honest boundary: this is a desktop demo/harness and not a production host, not a IDE/plugin runtime, not an external AI approval path and not a proof of a trained `ILearningMachine`. There are mock/in-memory helpers inside the form (`MockLlmGateway`, `MockSymbolGraphProvider`, `MockSemanticSearchProvider`, `MockAgentMessageBus`), therefore a successful output in the window shows only the work of a demonstration scenario and a call of the underlying infrastructure.

## 2. UML for draw.io

```mermaid
flowchart LR
    User["The user chooses a demo in MainForm"]
    Program["Program.Main"]
    Form["MainForm"]
    Selector["RunSelectedAsync"]
    Demos["8 demo methods"]
    Core["22.AgentAlgorithms classes"]
    Mocks["Mock/in-memory providers"]
    Output["TextBox + StatusStrip"]

    Program -->|"Application.Run(new MainForm())"| Form
    User -->|"choosing a row + button click"| Selector
    Form -->|"fills the ListBox and the button"| Selector
    Selector -->|"takes Func<Task<string>>"| Demos
    Demos -->|"creates AgentPipeline/ReactAgentLoop/etc."| Core
    Demos -->|"substitutes mock providers"| Mocks
    Core -->|"OperationResult or a string report"| Demos
    Demos -->|"result string / exception text"| Output
```

## 3. Simulations of the links

| Link | Example input | What happens | Expected result | What must not be claimed |
|---|---|---|---|---|
| `Program.Main` -> `MainForm` | Launching `AgentAlgorithms.Desktop.exe` | WinForms is initialized and `MainForm` is created. | A desktop window with the demo list opens. | This does not prove a production plugin/host integration. |
| `MainForm` -> `RunSelectedAsync` | The row `03 - ReAct agent loop` is chosen, the button is pressed | The UI switches the button off, sets the status `Running...`, calls the chosen runner. | The result of the chosen demo appears in the text field. | This does not prove that the scenario went through real tools or an external AI. |
| `RunPipelineDemoAsync` -> `AgentPipeline` | `"Refactor the login function to add error handling"` | The form creates a mock symbol/search/LLM and calls the pipeline. | A summary and a list of changed files from the mock LLM are returned. | This is not an applied code rewrite and not the quality of a real plan. |
| `RunRepoMapDemoAsync` -> `RepoMapBuilder` | `AppContext.BaseDirectory` | The builder scans the `.cs` files in the assembly directory. | The count of symbols and the top by simplified PageRank are returned. | An empty or short list is not a full indexing of the repository. |
| `RunReactLoopDemoAsync` -> `ReactAgentLoop` | Prompt `"Read auth.cs..."` and scripted responses | The mock LLM gives `TOOL:read_file`, then `TASK_COMPLETE`. | The history shows a tool call and the final answer. | This is not a real tool sandbox and not a permission for external actions. |
| `RunContextCompactionDemoAsync` -> `ContextCompactor` | 12 synthetic messages | The old messages are folded into a summary, the last 3 stay. | 1 summary + 3 recent messages are in the report. | This is not a guarantee of the summary quality on a real conversation. |
| `RunOrchestratorDemoAsync` -> `AgentOrchestrator` | `"read ... then refactor ..."` | The decomposer divides the task, the mock bus records the sub-agent calls. | The report shows the number of calls and the combined result. | This is not a launch of real sub-agents and not trained orchestration reasoning. |
| `RunPermissionModelDemoAsync` -> `PermissionModel` | `read_file`, `apply_patch`, `delete_file` | The model returns permission levels/prohibitions. | Deterministic decisions are shown in the UI. | This is not Luba's approval and not a production security gate. |
| `RunRulesParserDemoAsync` -> `RulesFileParser` | A text with `# Tools`, `@allow`, `@deny` | The parser extracts the sections and the lists allow/deny. | The sections, allowed tools, denied tools are shown in the UI. | The presence of a rules text does not prove that the rules are kept in the host runtime. |
| `RunDecomposerDemoAsync` -> `ComplexTaskDecomposer` | `"read ... and then refactor ... and verify ..."` | A deterministic splitter/role inference creates sub-tasks. | The UI shows a list of tasks with roles. | This is not a semantic planner and not a trainable unit. |

## 4. Algorithms without code

### Algorithm A: launching the WinForms application

- Where the logic lives: `22.AgentAlgorithms.Desktop/Program.cs`, `Program.Main()`.
- Input: without a user DTO; the process launches the desktop executable.
- Output: an open WinForms window `MainForm`.
- Current behaviour: the method is marked `[STAThread]`, calls `ApplicationConfiguration.Initialize()`, then `Application.Run(new MainForm())`.
- Branches: there is no check of the configuration, choice of a mode or CLI parameters in `Program.Main`.
- What it does not do: it does not launch tests, does not start a plugin host, does not do a runtime smoke for a production IDE.

### Algorithm B: building `MainForm`

- Where the logic lives: `22.AgentAlgorithms.Desktop/MainForm.cs`, `MainForm.MainForm()`.
- Input: a constructor without parameters.
- Output: a form with the internal list `_demos`, where every element has a `Name` and `Func<Task<string>> Run`.
- Current behaviour: registers eight demos: pipeline, repo map, ReAct loop, compaction, orchestrator, permission model, rules parser, decomposer; then calls `InitializeLayout()`.
- Branches: the list is static; the user cannot add a demo through the UI.
- What it does not do: it does not load models, does not connect external services, does not read the project state.

### Algorithm C: the layout of the window

- Where the logic lives: `MainForm.InitializeLayout()`.
- Input: the internal WinForms controls: `_algorithmList`, `_runButton`, `_outputBox`, `_statusLabel`.
- Output: a ready UI: the list on the left, the text output on the right, the status strip at the bottom.
- Current behaviour: sets title/size, creates `SplitContainer`, fills `ListBox` with the demo names, chooses the first element, binds the click handler to `RunSelectedAsync`.
- Branches: if there are demos, `SelectedIndex = 0` is chosen; if the list is empty, the choice is not set.
- What it does not do: it does not check the availability of a production runtime and does not save the results.

### Algorithm D: choosing and launching a demo

- Where the logic lives: `MainForm.RunSelectedAsync()`.
- Input: the current `SelectedIndex` in `_algorithmList`.
- Output: text in `_outputBox` and the status `Done.` or `Failed.`.
- Current behaviour: if the index is out of range, returns without actions. Otherwise switches the button off, writes the header, awaits the runner, appends the result. On an exception writes `[unexpected exception]` and the status `Failed.`, switches the button on in `finally`.
- What it does not do: it does not retry, does not write a report file, does not distinguish a demo failure from a production failure.

### Algorithm E: `RunPipelineDemoAsync`

- Where the logic lives: `MainForm.RunPipelineDemoAsync()`.
- Input: fixed prompt `"Refactor the login function to add error handling"`.
- Output: a string with the number of calls, the top chunk, the LLM calls, the summary, the changed files.
- Current behaviour: creates `MockSymbolGraphProvider`, `MockSemanticSearchProvider`, `MockLlmGateway`, then `AgentPipeline.RunAsync(...)`; with `!IsSuccess` returns `Failed: ...`.
- What it does not do: it does not edit files and does not prove the quality of the plan.

### Algorithm F: `RunRepoMapDemoAsync`

- Where the logic lives: `MainForm.RunRepoMapDemoAsync()`.
- Input: `AppContext.BaseDirectory`.
- Output: a string with the count of symbols and the top 15 by `InDegreeScore`.
- Current behaviour: calls `RepoMapBuilder.BuildAsync`, sorts the found symbols and formats a preview.
- What it does not do: it does not necessarily index the whole workspace; the comment says directly that the demo goes over the directory of the desktop assembly.

### Algorithm G: `RunReactLoopDemoAsync`

- Where the logic lives: `MainForm.RunReactLoopDemoAsync()`.
- Input: scripted mock LLM responses and the prompt `"Read auth.cs and report what it does"`.
- Output: a string with the iterations, the completion flag, the final response and the history.
- Current behaviour: the mock LLM gives thinking, a tool call and `TASK_COMPLETE`; `ReactAgentLoop` receives a fake tool executor that always returns `[mock-... returned: ok]`.
- What it does not do: it does not read a real `auth.cs` and does not call a real tool registry.

### Algorithm H: `RunContextCompactionDemoAsync`

- Where the logic lives: `MainForm.RunContextCompactionDemoAsync()`.
- Input: a synthetic list of 12 `ConversationMessage`.
- Output: a string with the original/compressed count and a compact history.
- Current behaviour: `ContextCompactor(recentTurnsToPreserve: 3)` summarizes 9 old messages by the callback string `summary of ... earlier messages`.
- What it does not do: it does not check the semantic quality of the summary.

### Algorithm I: `RunOrchestratorDemoAsync`

- Where the logic lives: `MainForm.RunOrchestratorDemoAsync()`.
- Input: fixed task `"read the auth module and then refactor the login function"`.
- Output: a string with the number of mock bus calls and the combined result.
- Current behaviour: registers `ReaderBot` and `RefactorerBot`, calls `AgentOrchestrator.RunAsync`.
- What it does not do: it does not launch real agents, does not create a Pull Request, does not apply a patch.

### Algorithm J: permission/rules/decomposer demos

- Where the logic lives: `RunPermissionModelDemoAsync`, `RunRulesParserDemoAsync`, `RunDecomposerDemoAsync`.
- Input: fixed arrays of tool names, rules text, task text.
- Output: formatted strings for the UI.
- Current behaviour: calls core deterministic helpers (`PermissionModel.Check`, `RulesFileParser.Parse`, `ComplexTaskDecomposer.Decompose`) and prints the result.
- What it does not do: it does not become a production policy engine, does not prove that the rules are executed in an external host.

## 5. Short code quotes

`22.AgentAlgorithms.Desktop/AgentAlgorithms.Desktop.csproj:3-16`

```xml
  <PropertyGroup>
    <!-- Windows Forms desktop executable for the eight algorithm demos. -->
    <OutputType>WinExe</OutputType>
    <TargetFramework>net9.0-windows</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>AgentAlgorithms.Desktop</RootNamespace>
    <AssemblyName>AgentAlgorithms.Desktop</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\22.AgentAlgorithms\AgentAlgorithms.csproj" />
  </ItemGroup>
```

Why it matters: this proves that the project is a Windows Forms executable and refers to `22.AgentAlgorithms`. This does not prove a production integration outside the desktop process.

`22.AgentAlgorithms.Desktop/Program.cs:7-12`

```csharp
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
```

Why it matters: this is the whole entrypoint. It only opens `MainForm`; there is no CLI, service host, plugin host or training runner.

`22.AgentAlgorithms.Desktop/MainForm.cs:19-34`

```csharp
    public MainForm()
    {
        _demos =
        [
            ("01 — Pipeline (4-stage agent flow with mocks)",            RunPipelineDemoAsync),
            ("02 — RepoMap indexing (signatures + simplified PageRank)", RunRepoMapDemoAsync),
            ("03 — ReAct agent loop (mock LLM)",                         RunReactLoopDemoAsync),
            ("04 — Context compaction (long history → summary + tail)",  RunContextCompactionDemoAsync),
            ("05 — Multi-agent orchestrator (sub-task routing)",         RunOrchestratorDemoAsync),
            ("06 — Permission model (ReadOnly / WriteWithApproval / Denied)", RunPermissionModelDemoAsync),
            ("07 — Rules file parser (sections + @allow/@deny)",         RunRulesParserDemoAsync),
            ("08 — Complex task decomposition (and/then splitter)",      RunDecomposerDemoAsync),
        ];

        InitializeLayout();
    }
```

Why it matters: the demo list is static and directly shows eight surfaces. The names `mock LLM` and `with mocks` matter for an honest status.

`22.AgentAlgorithms.Desktop/MainForm.cs:36-59`

```csharp
    private void InitializeLayout()
    {
        Text          = "Sub-project 22 — Coding Agent Algorithms Explorer";
        Width         = 1100;
        Height        = 720;
        StartPosition = FormStartPosition.CenterScreen;

        var split = new SplitContainer
        {
            Dock             = DockStyle.Fill,
            Orientation      = Orientation.Vertical,
            SplitterDistance = 380,
            FixedPanel       = FixedPanel.Panel1,
        };

        _algorithmList.Dock           = DockStyle.Fill;
        _algorithmList.IntegralHeight = false;
        foreach (var (name, _) in _demos) _algorithmList.Items.Add(name);
        if (_algorithmList.Items.Count > 0) _algorithmList.SelectedIndex = 0;

        _runButton.Text   = "Run selected algorithm";
        _runButton.Dock   = DockStyle.Bottom;
        _runButton.Height = 36;
        _runButton.Click += async (_, _) => await RunSelectedAsync();
```

Why it matters: the UI wiring is local: a list, a button and a handler. This is not a host command and not a plugin-facing entrypoint.

`22.AgentAlgorithms.Desktop/MainForm.cs:77-102`

```csharp
    private async Task RunSelectedAsync()
    {
        int index = _algorithmList.SelectedIndex;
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

Why it matters: the algorithm of launching a demo has a guard, a success path, an exception path and an always-enable cleanup. It does not save a runtime report and is not QA evidence by itself.

`22.AgentAlgorithms.Desktop/MainForm.cs:106-123`

```csharp
    private async Task<string> RunPipelineDemoAsync()
    {
        var symbols = new MockSymbolGraphProvider();
        var search  = new MockSemanticSearchProvider();
        var llm     = new MockLlmGateway("Plan: read auth.cs, then refactor login()");

        var pipeline = new AgentPipeline(symbols, search, llm);
        var result   = await pipeline.RunAsync("Refactor the login function to add error handling");

        if (!result.IsSuccess)
            return $"Failed: {result.ErrorMessage} ({result.ErrorCode})";

        return $"Stage 1 (index): {symbols.Calls} call(s)\r\n" +
               $"Stage 2 (search): {search.Calls} call(s), top chunk = {search.LastTopChunk}\r\n" +
               $"Stage 3 (LLM): {llm.Calls} call(s)\r\n" +
               $"Pipeline summary: {result.Value!.Summary}\r\n" +
               $"Changed files: [{string.Join(", ", result.Value!.ChangedFiles)}]";
    }
```

Why it matters: the pipeline demo uses mock providers and formats the result. This is not an applied optimization and not a proof of the quality of a real LLM.

`22.AgentAlgorithms.Desktop/MainForm.cs:150-176`

```csharp
    private async Task<string> RunReactLoopDemoAsync()
    {
        var llm = new MockLlmGateway(
        [
            "Thinking about the task...",
            "TOOL:read_file:{\"path\":\"auth.cs\"}",
            "TASK_COMPLETE:Read the file successfully.",
        ]);

        var compactor = new ContextCompactor(recentTurnsToPreserve: 5);
        var loop      = new ReactAgentLoop(
            llm,
            compactor,
            toolExecutor: (name, args) => Task.FromResult(
                $"[mock-{name} returned: ok]"));

        var result = await loop.RunAsync("Read auth.cs and report what it does");
        if (!result.IsSuccess)
            return $"Failed: {result.ErrorMessage} ({result.ErrorCode})";

        var loopResult = result.Value!;
        return $"Iterations: {loopResult.TotalIterations}, complete = {loopResult.IsComplete}\r\n" +
               $"Final response: {loopResult.FinalResponse}\r\n\r\n" +
               $"History:\r\n" +
               string.Join("\r\n", loopResult.FinalHistory
                   .Select((m, i) => $"  {i:D2} [{m.Role}] {m.Content}"));
    }
```

Why it matters: the ReAct demo is specially scripted and uses a fake tool executor. It shows the control flow but not a real reading of a file.

`22.AgentAlgorithms.Desktop/MainForm.cs:342-362`

```csharp
internal sealed class MockLlmGateway : ILlmGateway
{
    public int Calls { get; private set; }

    private readonly Queue<string> _responses;

    public MockLlmGateway(string singleResponse)
        => _responses = new Queue<string>([singleResponse]);

    public MockLlmGateway(IEnumerable<string> responses)
        => _responses = new Queue<string>(responses);

    public Task<OperationResult<string>> SendAsync(
        IReadOnlyList<ConversationMessage> history,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        string response = _responses.Count > 0 ? _responses.Dequeue() : "TASK_COMPLETE:done";
        return Task.FromResult(OperationResult<string>.Ok(response));
    }
}
```

Why it matters: the desktop LLM in the demo is a queue of strings given in advance. This is not an external AI, not an approval path and not a model asset.

## 6. QA/test mapping

A focused search found no direct UI automation tests for `22.AgentAlgorithms.Desktop`: there is no test that opens `MainForm`, presses the button and checks `_outputBox`.

A linked check exists at the core level in `Tests/AgentAlgorithmsTests.cs`: `ReactAgentLoop` is checked in lines 60-120, `ContextCompactor` in lines 126-153, `AgentOrchestrator` in lines 213-239 and 1230-1263, `PermissionModel` in lines 245-292, `RulesFileParser` in lines 301-338, `ComplexTaskDecomposer` in lines 347-424, `AgentPipeline` in lines 433-459, `RepoMapBuilder` in lines 489-520. These tests were read/compared but not launched in this documentation subphase.

What this proves: the underlying deterministic/core classes have unit coverage. What it does not prove: desktop event wiring, WinForms rendering, UI threading, the interactive user flow, the production host runtime or a plugin integration.

## 7. The status of the implementation and the limits

| Area | Current status | Honest boundary |
|---|---|---|
| Desktop entrypoint | `Program.Main` with a WinForms launch is implemented. | Only a desktop exe, not a IDE/plugin host. |
| UI layout | `ListBox`, a button, `TextBox`, `StatusStrip` are implemented. | There is no direct UI automation evidence. |
| Demo selection | `RunSelectedAsync` with guard/success/exception/finally is implemented. | There is no persisted report and no retry policy. |
| Eight demos | Local demo methods for the core algorithms are implemented. | The scenarios are fixed, not product workflows. |
| Mock fabric | In-file mocks for symbol/search/LLM/bus are implemented. | Mocks are not runtime service evidence. |
| Model/training | No trainable `ILearningMachine` lifecycle was found in the project. | There is no checkpoint/export/import/fresh-load/continue-training evidence. |

## 8. Anti-false-done

- A desktop UI screenshot or a successful launch of the form does not replace production plugin/host/runtime evidence.
- JSON, PowerShell, static docs or a smoke check do not prove the quality of agent algorithms.
- `MockLlmGateway` is not an external AI and does not confirm that an external AI is permitted without Luba.
- The `PermissionModel` demo is not a product-owner approval.
- The `AgentPipeline` demo does not apply changes to files; the string `Changed files` comes from the mock/demo result.
- The `AgentOrchestrator` demo with `MockAgentMessageBus` does not launch real sub-agents.
- The deterministic helpers (`PermissionModel`, `RulesFileParser`, `ComplexTaskDecomposer`) must not be passed off as a trained semantic authority.
- `22.AgentAlgorithms.Desktop` is not a `ILearningMachine` asset: there is no manifest, checkpoint, locator, export/import, fresh-load or resume-training evidence.
