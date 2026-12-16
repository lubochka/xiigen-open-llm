# LlmFromScratch

> An LLM and full ML stack built from scratch in pure C# (.NET 9) — no PyTorch,
> no TensorFlow, no ML.NET training. Every algorithm is implemented, tested, and
> benchmarked on its own.

![License: AGPL v3](https://img.shields.io/badge/License-AGPL_v3-blue.svg)
![Language: C#](https://img.shields.io/badge/language-C%23-512BD4.svg)
![.NET 9](https://img.shields.io/badge/.NET-9-512BD4.svg)
![Built from scratch](https://img.shields.io/badge/ML-from--scratch-success.svg)
![No PyTorch](https://img.shields.io/badge/no-PyTorch-critical.svg)

<!-- demo.gif: a short screen capture of a from-scratch run (tokenizer -> model
     -> inference) goes here as docs/assets/demo.gif -->

## Quick start

    dotnet test        # build the whole solution and run the test suite

That single command compiles every subproject and runs the xUnit suite. No
network access, no model downloads, and no external ML runtime are required — the
tensor math, the tokenizer, the model, and the training code are all in this
repository.

## Why this exists

This is a learning-first, dependency-light codebase. It contains a BPE
tokenizer, a transformer, a training loop, a LoRA adapter, and a from-scratch DPO
trainer, alongside search, graph, and a small orchestration and agent layer — all
written as readable C# that you can step through end to end.

It is a study and reference stack, not a finished product. Some parts are trained
and exercised for real; others are honest skeletons that establish an interface
and a shape without a working model behind them. The project labels each
component for what it is rather than for what it aspires to be: parts that only
sketch an interface are called skeletons, and quality gates that run a fixed set
of deterministic checks are described as gates, not as adaptive intelligence. If
you want to know exactly which is which before you read the code, the FAQ is the
fastest way to calibrate your expectations.

## Documentation

- Architecture and subprojects: `docs/`
- Trends FAQ (how this maps to current AI trends): [`docs/FAQ/`](docs/FAQ/README.md) (15 topics)

One page per topic — pick the question you came with:

**Model and training capabilities**

- [Self-checking agents](docs/FAQ/A1-self-checking-agents.md)
- [Hybrid architectures / continual learning / catastrophic forgetting / edge distillation](docs/FAQ/A2-hybrid-architectures-continual-learning.md)
- [AI inventing algorithms (AlphaEvolve / DeepSeek moment)](docs/FAQ/A3-ai-inventing-algorithms.md)
- [New training methods (activation sparsity / credit assignment)](docs/FAQ/A4-new-training-methods.md)
- [Progress in narrow domains (AlphaGeometry / FunSearch / AlphaProof)](docs/FAQ/A5-progress-in-narrow-domains.md)

**Developer workflow and agentic tooling**

- [Agentic AI / multi-agent / Agent HQ](docs/FAQ/B1-agentic-ai-multi-agent.md)
- [The developer role shift (orchestration over coding)](docs/FAQ/B2-developer-role-shift.md)
- [The tooling race (Claude Code / Copilot / Cursor)](docs/FAQ/B3-tooling-race.md)
- [Adoption scale (statistics)](docs/FAQ/B4-adoption-scale.md)
- [Vibe coding / expressing intent](docs/FAQ/B5-vibe-coding.md)

**Local-first and ecosystem**

- [OpenClaw / on-device, no cloud](docs/FAQ/C1-on-device-no-cloud.md)
- [Local LLMs (llama.cpp / Ollama / Open Interpreter)](docs/FAQ/C2-local-llms.md)
- [CLAUDE.md as behavioral rules](docs/FAQ/C3-claude-md-behavioral-rules.md)
- [Agentic frameworks (Langflow / Dify / CrewAI / AutoGen)](docs/FAQ/C4-agentic-frameworks.md)
- [Shift to "better AI apps", MCP servers, AI gateways](docs/FAQ/C5-better-ai-apps-mcp-gateways.md)

Alongside the 15 topics, and not counted among them, there is a licensing note:
[Why AGPL / why copyleft](docs/FAQ/why-agpl.md).

## Where to start reading

New to the codebase? Read these five, in order:

1. `docs/ARCHITECTURE.md` — what this project is and how the layers fit together.
2. `docs/SUBPROJECT-MAP.md` — which of the numbered subprojects are real and which are skeletons, with status.
3. `docs/COMPONENT-INTERFACES.md` — the interface contracts each layer implements.
4. `01.Tokenizer/` — a small, fully implemented subproject (a BPE tokenizer) with tests in `Tests/`, to read the code style end to end.
5. `docs/FAQ/` — how the stack maps to current AI trends, and what is deliberately out of scope.

## Repository map

Subprojects are numbered by layer (`00.*`–`44.*`). Grouped by theme, with a
representative example from each group rather than the full list:

- Core & model — e.g. `00.TensorCore`, `01.Tokenizer`, `03.TransformerModel`, `05.Embeddings`, `09.Inference`.
- Training — e.g. `04.TrainingLoop`, `10.LoRA`, `11.DPO`, `14.ContinuousLearning`, `26.TrainableRouter`.
- Search & graph — e.g. `06.VectorSearch`, `07.GraphEngine`, `08.GraphRag`, `12.SearchEngine`.
- Semantic & compiler — e.g. `13.CodeOptimizer`, `28.SemanticNlp`, `29.SemanticCompiler`.
- Orchestration & agents — e.g. `15.OrchestratorModel`, `21.AgentInfrastructure`, `22.AgentAlgorithms`, `25.ModelServer`.
- Domains — e.g. `17.DynamicDomains`, `27.TranslationDomain`, `42.ProjectWikiDomain`, `44.DesignConversionDomain`.

Plus `docs/` (architecture, maps, and the trends FAQ), `Tests/` (the xUnit test
suite), and `tools/` (developer utilities). `AGENTS.md` and `CLAUDE.md` describe
the project's internal development methodology (a session-driven, agent-assisted
way of working) and are not the product manual — start at `README.md`.

## Contributing

See `CONTRIBUTING.md` and the issues labelled `good first issue`. Because the code
is meant to be read, contributions that improve clarity, tests, and documentation
are as welcome as new algorithms.

## Related projects

**xiigen-open-llm** (this repository) is the trainable core of the XIIGen
ecosystem: from-scratch models, DPO and LoRA training, and a small orchestration
layer, in pure C#.

**XIIGen (xiigen-mvp)** is the sibling application layer of the same ecosystem. It
collects and cleans the training signal and consumes the finished manifests
produced here; it does not train model weights itself.

Both projects are released under the same license (`AGPL-3.0-only`). A link to the
public xiigen-mvp repository will be added here once it is published; until then
this is a described relationship, not a link.

## License

GNU Affero General Public License v3.0 (`AGPL-3.0-only`). The full text is in
`LICENSE`, which also carries an additional-terms note under section 7(b): keep
the attribution to the original project intact in copies and derivatives.
Copyright and third-party attributions live in `NOTICE`, and the inventory of
third-party components ships in `THIRD-PARTY-NOTICES.md`.
