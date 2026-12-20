# E24: why the old negative result must not be carried over to the new route

16 October 2026. READ_ONLY_RESEARCH. Read are the historical documents, nine saved results and the addressed source/history. Experiments, builds, tests and training were not launched. This is a continuation of the search for a case which was first considered failed and then applied differently. **E24 really was revised, but it is not yet established as that very successful transfer of a mechanism from a matrix into kNN which Luba speaks of.**

## The found difference

The library has a direct decision A50: the former ban A46 is lifted, because instead of a simultaneous distribution of fragments over data sets one domain per segment is chosen. This is a meaningful change of the architecture contract. It does not mean that the former negative experiment became positive retroactively.

Additionally a divergence of the present measuring code is found: E24 trains `PredicateDatasetRouter`, but then assesses **another** `AttributedSegmentRouter`, to which the trained object is not passed. Therefore the current E24 must not be used as a measurement of the usefulness of these training examples. This concerns the concrete E24 runner, and not the whole system and not a proven cause of the failure of RP01.

## 1. What was really measured earlier

All 9 JSON in [the E24 catalogue](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E24-ATTRIBUTED-ROUTER/results) are read. The first is [30 April 001](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E24-ATTRIBUTED-ROUTER/results/run-2026-04-30-001.json), the last is [1 May 001](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E24-ATTRIBUTED-ROUTER/results/run-2026-05-01-001.json).

| Field | In all 9 saved records |
|---|---:|
| Main metric | avg_noise_ratio; less is better |
| Baseline | 0.4121 |
| Enhanced | 0.5626 |
| Change | −36.51% |
| Additional indicator | 11/16 correctly attributed pairs, 68.75% |
| Number of fixed cases | 5 |
| routerExamples in notes | 17 |
| Passed / ShouldScaleUp | false / false |

These are 9 saved repeats, and not 9 independent families or 9 modern checks. The enhanced time varies approximately 3.1–6.2 ms; the main assessment is identical. The free answer of the Student, LoRA or a transfer of skill are not measured here. The source of the binary and the full environment of each archive launch are not restored.

## 2. What exactly was revised in A50

The primary document evidence:

- [SESSION-STATE v16, A46/A49/A50,275–308](<C:/Users/usr01/Documents/xiigen/llm mvp/session-state-extracted/SESSION-STATE-2026-05-06-v16.md:275>): the former ban is replaced by per-segment-per-domain; the previous context must enrich the existing classifier, without a second independent classifier.
- [PROJECT-HISTORY v7,231–240](<C:/Users/usr01/Documents/xiigen/llm mvp/session-state-extracted/PROJECT-HISTORY-v7.md:231>): the same rehabilitation is described.
- [WHAT-TO-DO v13,354–357](<C:/Users/usr01/Documents/xiigen/llm mvp/WHAT-TO-DO-WHAT-NOT-TO-DO-v13.md:354>) forbids carrying the former decision «unsafe» over to the new construction. In the current research this is a historical decision, not a launch instruction.

The old/current compatibility [AttributedRouter,37–59](C:/Projects/llm_mvp_core/35.ExperimentsV2/Compatibility/AttributedRouter.cs:37) uses a bool vector from the trained dataset router: one segment may be added into several dataset lists, then the texts are merged by dataset. The present [AttributedSegmentRouter,82–100](C:/Projects/llm_mvp_core/23.SemanticCompilerAdapter/AttributedSegmentRouter.cs:82) returns one Domain for each segment and keeps its text separately. These are really different operations.

But the phrase of the historical document «wrong slice structurally impossible» must not be considered a universal proof: one domain per segment excludes a concrete multichannel mixing, **without excluding a wrong segment boundary, a wrong domain, a loss of the link between segments or a skipped meaning**. A positive matched quality receipt of exactly A50 is absent in the nine read E24 results; all of them precede the document revision. This is an open search, not a statement of the absence of a result in all archives.

## 3. How the E24 runner itself changed

In the read-only history the commit `c8dde8d038ef403dba076adbe7ede0004325956b` of 7 May is found: `Implement compiled prompt KNN integration and SIMD matmul`. Its E24 diff replaces `new AttributedRouter(router)` with `DevelopmentPromptCompiler` and `new SemanticCompilerAdapter.AttributedSegmentRouter()`. The call `router.Train(...)` remains.

The current [E24AttributedRouter.cs,28–48](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E24AttributedRouter.cs:28):

1. From the C# files the predicates and the AutoLabel dataset target are extracted.
2. On 80% of the examples `PredicateDatasetRouter(k:3)` is trained.
3. Separately a new segment router is created without this object.
4. [76–80](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E24AttributedRouter.cs:76) assesses the compiled prompt through the new router.

Its default constructor creates a new `DomainClassifierUnit`: [34–37](C:/Projects/llm_mvp_core/23.SemanticCompilerAdapter/AttributedSegmentRouter.cs:34). For that one `_trained` is enabled only through [Train,64–68](C:/Projects/llm_mvp_core/23.SemanticCompilerAdapter/DomainClassifierUnit.cs:64); the trained kNN is used at `_trained && Predicates.Length>0`: [158–181](C:/Projects/llm_mvp_core/23.SemanticCompilerAdapter/DomainClassifierUnit.cs:158). In this E24 there is no call of such a Train. The other keyword/predicate-affinity paths exist and are able to give useful decisions, but they do not use the dataset router trained in line 45.

Besides, [BuildSegmentInputs,192–202](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E24AttributedRouter.cs:192) passes the Domain already chosen by the compiler. At a known ExistingDomain the new router [89–98](C:/Projects/llm_mvp_core/23.SemanticCompilerAdapter/AttributedSegmentRouter.cs:89) keeps exactly it. Therefore even a separate training of the injected classifier does not necessarily change the result of this branch. Such a preference of the existing domain is directly provided by [the test source,230–240](C:/Projects/llm_mvp_core/Tests/PromptRoutingInputCompilerUnitTests.cs:230); the test is only read here.

**Conclusion:** the presence of 17 examples in notes, of a Train call and of the word KNN in the commit message does not prove the participation of the trained state in the measured answer. The historical FAIL and the present code must be kept with a separate lineage. One must not declare that a repeated modern E24 reproduces the old trained system without checking this link.

## 4. Limitations of the metric and one more identity limit

The baseline [57–66](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E24AttributedRouter.cs:57) is a computation of the ratio of the lengths of the expected relevant text to the full prompt, without a call of the trained router. Enhanced [82–101](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E24AttributedRouter.cs:82) uses `max(0,1−expectedLength/actualLength)` and a check of the presence of the first word of the expected text.

This is not a coverage of meaning: a very short wrong fragment may get noise0, and the presence of the first word does not prove the correctness of the whole segment. [ForDataset,205–227](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E24AttributedRouter.cs:205) chooses only the first suitable segment; Generic always gets the first. Therefore a lost second relevant segment does not automatically become visible. The indicator is useful only with its own narrow interpretation, and not as an accuracy of training the answer.

`AttributedSegmentDocument` has one more conditional divergence: if ExistingDomain replaced classified.Label, the fields Confidence/Evidence are still taken from the rejected classification. This follows from [89–98](C:/Projects/llm_mvp_core/23.SemanticCompilerAdapter/AttributedSegmentRouter.cs:89). The found caller [PromptRoutingInputCompilerUnit,145–150](C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/PromptRoutingInputCompilerUnit.cs:145) prints the final Domain next to these confidence/evidence. A record "domain A, justification B" is possible. The harm to a downstream decision is not measured; the intended right of ExistingDomain is kept, the problem here is the consistency of the origin of the fields.

## 5. A real consumer and a counter-evidence to "everything is disabled"

`PromptRoutingInputCompilerUnit` really [calls the segment router,121–155](C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/PromptRoutingInputCompilerUnit.cs:121) at several compiled segments and carries the result into SubPhaseRouterSourceDocument. [ResolveAttributedSegmentRouter,160–169](C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/PromptRoutingInputCompilerUnit.cs:160) can take a learned Unit from the registry if the flags allow it and a suitable record exists. In the absence of these conditions the default wrapper is taken.

This is a positive existing possibility of a learned replacement, not a proof that a concrete saved RP01 run used it. The default wrapper, the registry learned Unit and the E24 experiment runner are three different consumer configurations. The local/remote snapshot of each read file is not carried over to the old binaries. The standalone neural RP01 examiner is not established as a caller of this path.

## A future short check — do not launch now

For a cheap executor after a direct permission:

1. On one set of segments saved in advance compare exactly the consumption of the trained state: the former dataset router; the present default segment router; the same segment router with a trained DomainClassifierUnit. Separately hold ExistingDomain=UNKNOWN and a known ExistingDomain. Do not change the segmentation at the same time.
2. Keep the expected text spans and Domain, the full returned text, the ID of the called Unit, the source of the final domain/confidence. Count the completeness of the needed spans and the foreign text separately. Leave the old noise as an additional indicator, do not change the historical receipts.
3. A positive control: a conflict of a keyword and a predicate mapping learned in advance at UNKNOWN must distinguish the trained/untrained consumer, if this mapping is really used. The control of a known ExistingDomain must show the intended priority of the compiler, and not be counted as a failure of training.
4. Only then a separate ordinary orchestrator request checks whether the subject decision changes from a right routing. Do not equate a routing success with a growth of the free C# generation of the Student.

This design distinguishes a non-working learned consumer and a limited metric. It does not promise to return the former success and does not require a new big DPO cycle.

## Open primary traces

An archive quality run of the new per-domain path after A50 with a binding to the code and the same subject oracle is needed. The history of the class shows the introduction on 6 May (`1917945c…`/the neighbouring lineage`1779e883…`), the transfer of contracts on 7 May (`eed8672…`/`a8553cb…`), then a header-only change. Their names with the number of passing tests are not considered a proof of quality training. The numbers 27 positive from SESSION-STATE are also not accepted as 27 read independent experiments.

The limit of reading: addressed sections of the listed documents, the whole small segment router, the beginning/classification of DomainClassifierUnit, the caller and source-test fragments; not the whole compiler/orchestrator. Nine JSON are read; part of the wide search outputs was truncated and not counted as a full reading. Only this Markdown is changed. The direct matrix→kNN donor continues to be searched for, and E24 is kept as a separate example of revising a negative conclusion at a change of the contract.
