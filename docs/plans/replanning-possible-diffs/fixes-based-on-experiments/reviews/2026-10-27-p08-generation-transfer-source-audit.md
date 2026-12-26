# P08: audit of the result and the limits of the generation transfer — 27 October 2026

**Result: P08 gave a narrow positive effect on the distribution on an already trained state; automatic transfer to the product and a quality gain are not proven.** In row T1 the probability of the correct `+` after filtering grew from 0.86879754 to 1; the composition shrank from two candidates to one. On the other three rows the A/B distributions coincided; the actual answers coincided on all four. The main `Sampler` still applies K **or** p. Joint application exists only in the experimental copy. This check found an insufficient check of A/B through the generator, an inaccurate resource wording and a separate static sampling defect at draw=0.

Phase: **READ_ONLY_RESEARCH + this Markdown**. No build, tests, inference, training, repeat of P0801, Git changes or edits of code/old results were performed. The numbers below were read from the already saved experiment, not obtained by a new run. The author of the packet is the only research worker `/root/p08_transfer_audit`; no nested workers were started. This is an addressed source/raw audit of one experiment, not a full audit of all cards and not a repeat of the former 82/83.

## 1. Identity of the sources and the current status

The local `.git/logs/HEAD` and `git show --format=fuller --stat` confirm commit **`f4dcf691cf239b14c428d2efc72a31738f18ec93`** of 27.10.2026 with the result of P08. Its delta has 25 files: 24 under `experiments-v2/RP01-MICRO/P0801` and an entry in `docs/plans/replanning-possible-diffs/required-changes.md`. This delta contains no product files. The commit of queue item Q009 is `051df1f444c0659a4cc0679b989e7b1d47fbbdb0`. The latest local HEAD that was read is `dd5d786879ea0e92d471eb84eb4fa0b252458127`; it is not declared the SHA of the P08 run. Remote publication was not confirmed by this check.

The saved `source-hashes.json` names the source HEAD of the experiment `8370a1f70a990e87e14a26a1f8cdc00aa37078f6` and the design snapshot `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`. Both must be distinguished from the result commit. A direct reading of the current bytes and SHA256 confirmed that all 10 listed source files match this manifest: Sampler, TextGenerator, Trainer, AdamW, BpeTokenizer, LlmModel, bridge, B, diagnostics, Program. This is a check of saved bytes, not an execution of behaviour.

| Saved state of P0801 | Verified SHA256 | What is confirmed |
|---|---|---|
| `S1.weights.bin` | `d4817625ffcd3d5cb5939d2793731881393dd814050f0d9fff6f0585647b1e78` | The bytes match `metrics.learning.saved_state`; 320620 bytes |
| `S1.optimizer.bin` | `7b35c9cf47f601f76d98e6cb8e4fc34a870ef35a5fd1ccc84c2e321f7d458aff` | The bytes match; 7384 bytes |
| `S1.rng.json` | `fd5ebc3cc4be30392246ed07eed86c10dd97b1320a3e3ddf6a8e555c228d206e` | The bytes match; 740 bytes |

Loading/continuing these artifacts in a new model was **not checked** now. The presence and match of a hash do not replace a behavioural restore.

Main primary references:

- [Passport of P08, lines 4–26](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P08-answer-boundary.md:4).
- [Programme H64-RD, lines 22–30](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/36-diagnostic-learning-programmes.md:22).
- [Primary report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/report.md), [before](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/before.json), [after](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/after.json), [arms](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/arms.json), [metrics](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/metrics.json), [status](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/status.json), [source identities](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/source-hashes.json).
- [Candidate in required-changes, 1113–1117](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/required-changes.md:1113): explicitly called a finding, not an edit of the source.

## 2. The real training segment and the admissible conclusion

The recipient of the training is the q/v LoRA of one H64 layer, four trainable arrays; 12 base arrays are frozen. The topic is called «documentation» in the report, but the observed task is much narrower: one sign of a C# difference. This is not proof of writing documentation, of understanding all of C#, of translation or of domain choice. The Unit/Flow levels are not involved.

The transition before A/B is common: restore of S0, AdamW step400 and RNG → T1,T2,T1,T2 → step404. The saved metrics contain 4updates, 4Backward, changes of all four LoRA arrays and of the moments, and an unchanged hash of the frozen state. The largest absolute LoRA delta is 0.004357472. The training losses 1.1465623 /1.2090048 /1.1422932 /1.2038769 are computed before each update of their own and refer to the full next-token objective; these are not four measurements of response accuracy.

| Row | Gold | Greedy S0→S1 | ΔlogP(gold), S1−S0 | Δmargin(gold−other) | What can be said |
|---|---|---|---:|---:|---|
| T1 `9-4` | `+` | `+`→`+` | +0.02023866 | +0.02913260 | An already existing answer is kept; a new acquisition in these 4 steps is not shown |
| T2 `4-9` | `-` | `+`→`+` | +0.02497535 | +0.02633190 | The probability of gold grew, the answer stays wrong; 0→0 is not retention |
| E1 `8-3` | `+` | `-`→`-` | +0.00043908 | **−0.01778531** | LogP(gold) and margin move differently; the deterioration of margin persists |
| E2 `3-8` | `-` | `-`→`-` | +0.02128723 | +0.01750445 | Narrow preservation of the correct answer on this row |

The difference numbers were computed from the saved `before.rows`/`after.rows`; this is arithmetic on historical data, not a new model result. Before/after 2/4, TRAIN1/2 and EXAM1/2. The restored start already had T1. Other tasks, seed, repeat and long answers were not measured. The positive gold probability on T1/T2/E2 is acknowledged within its scope; it does not turn into proof of an improvement from K→p: both samplers read the same S1.

**Mismatch of the passport with the objective.** Passport P08:10 says `exact response masks`, whereas [Program385–395](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/Program.cs:385) passes `Ids(prompt+answer)` to `TrainSupervisedNextTokenStep` without a mask. [Trainer102–125](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:102) builds targets for the whole sequence and performs the full `CrossEntropyLoss`/`BackwardLoss`. This matches the bytes recipe H64-RD:28. Edit of the plan: call the actual objective full-sequence SFT and, separately, the response-only readout; do not change to response-mask training, do not retrain the donor to correct the words. Link with [FIX-SEP/62](../62-supervised-framing-and-learning-readout.md), where the distinction framing/readout already has an owner.

`VALID_FOR_NAMED_UNIT` is a saved label of the experiment's author, not a universal certification. [Program590–601](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/Program.cs:590) checks the write of parameters, 4updates and T1-before; the computed `t1After` is not part of the validity predicate, although the comment says «before and after». In this raw T1-after=true, so no loss of T1 was found here. In the next receipts save qualification-before, retention-after and regressions separately; one must not read from a single VALID label that all after skills are kept, nor forbid an honestly measured regression for the sake of PASS.

## 3. A/B: the factor, its benefit and its limits

[The current Sampler20–38](C:/Projects/llm_mvp_core/09.Inference/Sampler.cs:20): temperature≤0 returns Argmax before the filters; at a positive temperature first Scale, then `if topK>0 … else if topP<1 …`. [Copy B32–66](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/src/B/P0801SequentialTopKTopPSampler.cs:32) keeps the greedy branch and applies TopKMask→TopPFilter. TopP itself renormalizes the remaining logits, accumulates mass and keeps the token that crosses the threshold. This is a change of the stochastic decoding policy, not of the learning algorithm.

A really calls the native sampler through [bridge30–38](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/src/P0801SamplerBridge.cs:30). Both arms get clones of the same S1 logits; the settings temp1,K2,p0.6 and `new Random(20261027)` are the same for each row ([Program473–493](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/Program.cs:473)). The only random number used is 0.12251277506468482. This is a paired comparison, but not several independent random samples and not an estimate of the frequency of changes.

| Row | A: token ID and probability | B | Actual answer A/B |
|---|---|---|---|
| T1 |43 `+`:0,86879754;45 `-`:0,13120241 |43:1 |`+`/`+`, both correct |
| T2 |43 `+`:0,54291773;45 `-`:0.45708230 |The same |`+`/`+`, both wrong |
| E1 |45 `-`:0.53978211;182:0.46021786 |The same |`-`/`-`, both wrong; gold43 is already absent from topK |
| E2 |45 `-`:0.53939402;182:0.46060604 |The same |`-`/`-`, both correct; an extraneous byte stays possible |

The measured local benefit: on T1 the mass of the wrong `-` is removed and the selected requirement of cumulative p inside topK is met. On E1 the filter cannot restore the correct `+` that was excluded earlier. On T2/E2 the correct alternative/main candidate gained no new advantage. «Fewer candidates» by itself is not quality: if the main candidate is wrong, the reduction can remove the correct alternative. A countercontrol is needed with an independently set gold on the removed candidate, without redeclaring gold according to the winner.

For fixed finite logits, a positive temperature and a unique maximum, topK and p>0 keep the maximum; its **rank** is unchanged. Greedy here bypasses the filters altogether. This does not mean equality of stochastic outputs at any draw: T1 can give A=`-`,B=`+` at a draw inside A's interval for `-`. The small draw used selected the first positive mass in all rows, so the coincidence of the answers is expected for this draw. One must not conclude from this «the factor does not affect the answers» or «it will necessarily improve generation».

The two component controls `[5,4,0]` and `[10,0,-10]` confirm the narrowing 2→1 at K2,p0.6. p1 parity is recorded for **two component vectors**, not for all future logits/domains. [one-factor.diff](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/one-factor.diff) is built from the deciding block; [Program712–761](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/Program.cs:712) does not make a full semantic diff of the helper methods. B TopKMask74–88, TopP91–118, Multinomial121–131 and the native analogues 42–99 were read independently: no additional intentional change of semantics was found in them. The block report generator alone does not prove this conclusion.

The composition of A is reconstructed by a separate [diagnostics 23–36,63–99](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/src/P0801FilterDiagnostics.cs:23). The check of the predicted token at one draw in Program486–488 is insufficient to prove full equality of the distributions: different distributions can return the same token. The source of the numbers support/probabilities must therefore be labelled a **reconstruction with matched code**, not a direct observation of the internal native tensor. A future admission needs an independent numerical oracle and a check of interval boundaries/cut-off IDs, not only one token.

## 4. Confirmed defects and gaps

| Finding | Proof | Classification and action |
|---|---|---|
| The A/B generators were only created | [Program462–467](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/Program.cs:462); [bridge40–50](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/src/P0801SamplerBridge.cs:40); report39 | A confirmed divergence from passport18: the native path `_sampler` for these A/B was not executed. Keep the useful sampler result, label `A_B_GENERATOR_ROUTE_NOT_RUN`; constructor != effect |
| A categorical denial of a resource effect | [report126](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/report.md:126) says «does not give and cannot give»; B42–47/96–117 performs an additional sort/softmax/cumsum and allocations | A wrong generalization. Correct: sampler latency/allocation A/B are **not measured**. The absence of a model Forward does not make the sampler free; the sign/size of the resource delta is unknown |
| A zero probability can be selected at draw0 | [Sampler89–98](C:/Projects/llm_mvp_core/09.Inference/Sampler.cs:89), B121–130: `acc += p[i]; if (r <= acc) return i` | A separate defect confirmed **by static analysis**. For logits `[0,3,1]`,temp1,K1,p1, id1 remains; with an injected draw0 the first iteration has `0 <= 0` and returns the excluded id0. The counterexample was not run; this is not a measured result of P08 and not a consequence of the new factor |
| The words Framing/mask diverge from the consumer | P08:10, Program385–395, Trainer102–125 | A confirmed inaccuracy of the objective documentation. Correct the wording according to the donor; do not change the paid training retroactively |
| The common VALID can be read as retention-all | Program590–601, metrics acquired_t1_before/after and zero_to_zero_rows | A limitation of the oracle/comment; the observed T1 is kept, no hidden loss was found. Separate qualification and the result per row |
| There is no measurement of sampler A/B and no execution through the selected generators | report39/132, metrics.cost | Blocks the claimed general transfer in quality/resources; does not cancel the observed benefit on T1 |

EOS in P08 is set to null, maxNewTokens=1. [TextGenerator213–249](C:/Projects/llm_mvp_core/09.Inference/TextGenerator.cs:213) has a stop/EOS/decode path, but it is not covered by this A/B. Long answers, EOS preservation, multiple draws, UTF-8 byte182 as the only token, the limits of topK ties and extreme parameters stay outside the result. Do not declare them broken without separate primary evidence.

## 5. What the product already covers: do not create duplicates

The following three test files were read in full; no test was run now:

| Existing source | Already checks | Addressed gap of P08 |
|---|---|---|
| [SamplerTests16–78](C:/Projects/llm_mvp_core/Tests/SamplerTests.cs:16) | Greedy, topK1 with a unique maximum, the range under temperature, a very small p | No joint K>0,p<1 with an independent expected support/token; no draw0 with a leading zero probability |
| [SamplerTests82–136](C:/Projects/llm_mvp_core/Tests/SamplerTests.cs:82) | `SequenceRandom` with several draws, isolation of seeded/unseeded, greedy does not consume RNG, null-RNG guard | Reuse this infrastructure for draw0 and thresholds; do not create a second RNG framework |
| [TextGeneratorFirstDecisionTests18–55](C:/Projects/llm_mvp_core/Tests/TextGeneratorFirstDecisionTests.cs:18) | A real call of the injected sampler, ordinary/captured receipt parity, immutable snapshot, Forward counts at budget1/3 | The fixture is zeroed/temp0; it is not a learned-S1, K+p bridge proof |
| [TextGeneratorFirstDecisionTests59–67](C:/Projects/llm_mvp_core/Tests/TextGeneratorFirstDecisionTests.cs:59) | Cancellation before cache/sample | Keep the existing guard |
| [TextGeneratorSeededSamplingTests22–112](C:/Projects/llm_mvp_core/Tests/TextGeneratorSeededSamplingTests.cs:22) | Exact replay of two seeds, one Random per decode, injected sampler, null seam, isolation | The existing seam works according to the test source; P0801 still did not call it with A/B |

A search for `Sampler`, P08/P0801, topK/topP in both `fixes-based-on-experiments` directories and in the historical `fixes-based-on-experimentsperiments`, plus a read of the registry, found no previously assigned owner of composition-transfer. The candidate required-changes1113 was found. Do not assign a new FIX on the basis of this absence alone: the parent links the new bounded transfer plan to the existing P08, and the common framing/learning-readout errors to FIX-SEP/62 and paired evidence/63. The full raw directory was not looked through here.

## 6. Concrete strengthening of the future programme: all NOT_RUN

1. **First resolve the product contract.** Record whether the public API supports the composition K→p or the legacy precedence. P08 shows a difference and a local improvement of the mass on T1, but does not give the right to silently change the default for all callers. Record version/settings identity; until the decision and the missing resource evidence: HOLD of the general transfer. Do not turn the narrowing of candidates into a universal qualityPASS.

2. **Separate three results.** `learning_state_transition` = S0→S1; `learning_behavior` = actual outputs/logP/margin per row before/after; `decoder_factor` = A/B on one S1. For an after-only A/B, do not fill «A-before/B-before sampling accuracy» with the same greedy baseline without explicitly marking the different mode. Keep actual response2/4 separately from the reconstructed candidate probability. E1-regression, T2/E1 errors and the extraneous 182 are mandatory.

3. **Use the already paid S1.** For an additional check of the native consumer, restore this `S1.weights.bin` and the model/tokenizer/RNG identities that belong to it; keep optimizer404 as provenance, without new updates. The original 4updates stay the training segment of this paid attempt; a read-only recovery is not called a new acquisition programme. Before a possible execution, check the current receipts so as not to repeat a restore that has already been done. Assign neither the 400prepare nor the 4SFT anew for the sake of the report. In case of incompatibility, record the concrete missing artifact; do not tune checkpoint/seed.

4. **Close exactly the missing consumer call.** A proposal of a separate bounded recovery after direct permission: four source prompts×A/B, `GenerateWithFirstDecision(max1,temp1,K2,p.6,seed20261027,EOS=null)` through the injected native generator; 8Generation/8prefillForward/8samples, 0Backward/0updates. Save callback count1 for each generation, actual settings/RNG draw/token/receipt, source logits and equality with the logits of the saved S1. Do not replace the call with a check of the constructor. No extension to long answers in this budget. The result does not have to show different answers: for this seed the former coincidence is expected. If runs are not permitted, this step stays NOT_RUN.

5. **Protective tests without a repeated neural Train.** Extend the existing `SamplerTests` with deterministic component cases, keeping the old asserts: `[5,4,0]`,K2,p.6; p1 control; K0/p-only;K1; greedy(temp0) with ThrowingRandom; draw0 with leading zeros; draws on different sides of the cumulative boundary; equality of logits at the K boundary. Before implementing the oracle, define separately whether the ties policy must keep all values equal to the threshold (the present source does exactly that: `>= threshold`,Sampler48–53). Do not claim support≤K for ties on the basis of the method name. For learned evidence use the saved four after logits; compare an independent float64 oracle and the actual native selected IDs on the predefined draws0,.1,.5,.9,`1−2^-24`, without seed search and without model calls. New assertions before execution are proposals, not PASS.

6. **Negative control of the benefit.** On the component logits `[5,4,0]` take an independent training label id1: K2,p.6 cuts it off in B. This is not a new model regression and not gold for T1; it is an algebraic control that forbids the scorer to declare a reduction of support an automatic improvement of the answer. On savedE1, explicitly count gold-in-support=false for both arms.

7. **Saving and resources separately.** Reuse must not be replaced by a hash: the 8 consumer calls above must read the real savedS1 and its tokenizer. For sampler performance, a separate budget fixed in advance on saved logits, 0Forward/0updates; the same inputs, order AB/BA, one number warmups/repeats, wall/CPU/allocation and process peak in the correct scope. Do not derive the delta from the total cost of training 187.4317 ms/10941712bytes or from the peak of the whole host. Gain/deterioration is UNKNOWN now. The number of repeats, the deadline and the admissible resource thresholds are assigned by the author of the full plan before execution; this evidence file does not execute them and does not add a hidden benchmark.

8. **The draw0 defect as a separate repair item.** Do not mix it with composition and do not attribute it to B. Proposed scope after permission: `09.Inference/Sampler.cs` and the existing `Tests/SamplerTests.cs`; the invariant «never select a zero-mass ID», correct half-open draw intervals and a fallback to admissible mass. First save the static counterexample, then separate expected/actual evidence. Do not rewrite the expected value to the present wrong id0 and do not delete the test to suit the new code. Do not edit the historical B/raw.

9. **EOS and a long rollout are a separate assignment.** A single-token recovery step does not prove end-of-answer correctness. If the full transfer requires it, the author allocates in advance finite cases/budget, the correct EOS identity and the expected stop reason; the author first reuses the existing generator/cache tests. Do not extend P0801 on the fly and do not merge subject topics on the basis of the name D01.

## 7. Coverage, limitations and the reading of the rules

Read were the first screen of the canonical AGENTS/CLAUDE, RTK.md, the first fragments relating to authority/readout of seven project skills: architect-behavior-classifier,planning-session-startup,plan-review,generated-code-review,output-readability-gate,human-readable-architecture-audit,task-slice-golden-rule; human-communication-GLOSSARY was read in full. This is a **targeted read**, not a full load of the 8640/4282 lines of governance or of the whole library of skills. The current research work order limited Git actions to reading; historical push/build prescriptions were not executed.

Read in full were Sampler, bridge, B, filter diagnostics, the primary report and the three existing test sources; Program was read in its full relevant definitions/blocks of restore, readout, the training segment, sampler, validity and diff-builder, not in all 932 lines. The native TextGenerator was read in its consumer/constructor/receipt/stop/capture blocks; Trainer in the definition of the current supervised step. All before/after logits and JSON objects were read by machine during parsing, and selected lines and fields were shown to the user; no independent numerical implementation of the model or the filters was run. Both csproj files were also read: the references point to the real product projects; the saved build.log and run.log were read. build.log:17 records `Build succeeded`, run.log:49–52 the old COMPLETED and exit0; this is not a run in the current audit. The training/Forward counters are saved readings of the old host; no new execution process was observed.

The searches of the sources were done with `rg`; the first search for required-changes with a wrong `docs/plans/required-changes.md` returned a missing-path error, after which it was repeated with the real `docs/plans/replanning-possible-diffs/required-changes.md`. The path error was not interpreted as the absence of the candidate. Context-mode was not used in the current environment; after delays, reading was done with Node fs and limited shell output. No savings of tokens/money and no full raw audit of the whole queue are claimed.

```text
claim_scope: one addressed P08 source/raw audit and repair proposals
evidence_scope: the saved P0801 attempt-0001, native Sampler/TextGenerator/Trainer, three existing test sources, the local commit/stat and hashes
count_claimed: one audit packet; zero new runtime checks
independent_evidence_count: not a series of cycles; a separate external review of this packet has not been received yet
subagent_id_or_NONE: /root/p08_transfer_audit
downgrade_needed: product transfer NOT_APPLIED; A/B generator route NOT_RUN; sampler resources UNKNOWN; other domains/the full catalogue NOT_AUDITED
```
