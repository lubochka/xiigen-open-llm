# The historical E05/E20/E21: what was measured and what was replaced at the transfer

16 October 2026. READ_ONLY_RESEARCH. The source, the git history and the saved JSON are read; no experiment/script/test was launched here. The new helper materials N30 are matched with the primary sources.

**A concrete lost mechanism is found:** E21 really tuned the threshold on the training examples. On 6 May it was replaced by another Decomposer, and the name `tuned_threshold` was kept. **One more difference of the transfer:** E05 earlier ranked the allowed continuations by the same trigram as the baseline; the present GrammarMaskFilter uses unigram/bigram. These are changes of the algorithm and of the meaning of the comparison, not measured causes of the bad generation of RP01.

## E21: the positive result belongs to the real former threshold tuning

In [the receipt of 1 May](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E21-PROMPT-SPLITTER/results/run-2026-05-01-001.json) kept are 36.84%→89.47%, 19 validation cases, the chosen threshold0.30. This is the accuracy of **the number of segments**, and not a proof of the right position of each boundary or of the quality of the final execution of the task.

The history of the result file indicates the publication `530c1e0581fa854574bd8608a7576a80236f2ebd` and the mirror lineage `4db575b1c6…` of 1 May. The read E21 source in the first of these commits coincides with the source before the change of 6 May. This links the published result with the neighbouring source, but is not an attestation of the really launched binary.

In that source:

- `TuneThreshold` creates `PromptSplitter(t)` for each point 0.20…0.90 and assesses it on train.
- Enhanced creates `PromptSplitter(bestThreshold)` and applies it on val.
- The historical `35.ExperimentsV2/Infrastructure/PromptSplitter.cs` really uses `_changeThreshold`: it computes the cosine distance of the `_OP` profiles over two windows and compares it with the threshold. This is a real tunable parameter.

The exact read-only diff of commit **`10364aef4016ceeb66877f0f62dac8cf6fecd43d` of 6 May** (`wire canonical semantic sources through orchestration`) shows both replacements:

| Before | After |
|---|---|
| In tuning: `new PromptSplitter(t)` | `ProductionSplitCount(ex.Prompt)`, without t |
| In val: `new PromptSplitter(bestThreshold).Split(...)` | the same `ProductionSplitCount(...)`, without a threshold |

The present [E21,215–231](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E21PromptSplitter.cs:215) repeats one and the same computation inside the loop and keeps the first best point. At a stable deterministic splitter it will be 0.20. The difference from the archive 0.30 **is explained by the found source delta**, and does not prove an error of the old result.

### The two present Decomposers are not equivalent

[12.SemanticCompiler.Decomposer,17–48](C:/Projects/llm_mvp_core/12.SemanticCompiler/Planning/Decomposer.cs:17) keeps the cosine window and changeThreshold. [29.SemanticCompiler.Decomposer,19–54 and 67–89](C:/Projects/llm_mvp_core/29.SemanticCompiler/Planning/Decomposer.cs:19), which E21 now calls, uses given lists conjunction/verb/noun/pronoun and a fixed check of the form of the task. Its header still contains the old reference `E21:+142.9%`.

The usefulness of the rules cannot be denied: a refusal to split "find the objects and process them" may be the right subject behaviour. But the number of the former cosine-window experiment cannot confirm the quality of another set of rules. At the same time the old splitter is also not unconditionally better: it gets the boundaries after Normalize/FamilyCollapser, then applies the indices to rawWords. At a change of the number of tokens the binding of the boundaries requires a separate check. Carrying the old code over again entirely on the strength of one PASS is not proposed.

**A future short experiment:** a frozen panel of tasks, two saved implementations, in the former one the threshold is chosen only on train. Show the text spans and the independence/dependence of the parts, and not only the number of parts. First keep the separate results of the two algorithms; further change one factor. A run of the present TuneThreshold by itself does not train the splitter. No new implementation or execution is authorized by this report.

## E20: 27.78% does not mean a loss of 72% of the present features

The primary [E20,37–46](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E20StackDetector.cs:37) divides the number of markers found after the normalization by `6 × number of examples` for three stacks. It does not count which of the six markers were present before the normalization.

In [the synthetic generator,96–114](C:/Projects/llm_mvp_core/35.ExperimentsV2/Infrastructure/StackDetector.cs:96) C# contains Task/IEnumerable, TypeScript — Injectable/Promise, Python — def. By this list 5 present of 18 potential are obtained; **even at the preservation of all originally present ones** the old indicator will be 5/18≈27.78%.

[The receipt of 1 May](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E20-STACK-DETECTOR/results/run-2026-05-01-001.json) really contains 0.2778, accuracy1→1, Passed=false, ShouldScaleUp=true. False here does not mean a bad classification: there is no new gain over the 100%baseline. [ShouldScaleUp,85–86](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E20StackDetector.cs:85) also reacts to a small val panel.

Both compared branches [55–64](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E20StackDetector.cs:55) get **Normalized**, therefore this experiment by itself is not an A/B of the order of StackDetector before/after the normalization. It compares marker voting with kNN on an identical already transformed input. Forbidding/allowing a permutation of the stages by this fraction is not possible.

A future check: on one corpus show the marker identity before/after and the share of kept ones **out of the present ones**, separately the routing error. Changing the order of the stages is a separate intervention. Not launched; the source normalizer over the whole synthetic corpus was not computed here.

## E05: the admissibility table sees the holdout, and the transferred predictor is changed

In the present [E05,20–43](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E05SyntaxFilter.cs:20) train/validation are split by AST positions, but grammarSources by default contain the whole csharpSource. [GrammarMaskFilter.BuildGrammarTable,104–125](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/GrammarMaskFilter.cs:104) records the observed triples from all passed sources. This is a table of **seen continuations**, not an independently given full grammar of C#.

So a future validation target may enter the mask before the assessment. The baseline is trained only on train. The full vocabulary is also built before the split, but the presence of a vocabulary and the presence of target triples are different kinds of information; their effects must not be mixed. [The receipt of 1 May](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E05-SYNTAX-FILTER/results/run-2026-05-01-001.json) keeps 50.79%→65.97%. The size of the contribution of the holdout mask into these 15.18 percentage points is not measured. The usefulness of train-only structural masks remains an open positive hypothesis.

The read E05 in snapshot `530c1e0581` directly builds the table from train+val and chooses `argmax trigram.Probability(prev2,prev1,next)` in it; the baseline uses this same trigram. Consequently, the risk of an information advantage was also in the former source, and not only in the new transfer.

**An additional difference which is not in the narrow helper formulation:** the transfer commit **`d2b04be03454c90fc57ef21cdfd9679e04a9c5f5` of 7 May** creates the present GrammarMaskFilter. In it [25–30](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/GrammarMaskFilter.cs:25) `NgramPredictor` is trained, and [44–47](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/GrammarMaskFilter.cs:44) the ranking depends on `Probability(prev1,token)` and a tie by token ID. [NgramPredictor,323–370](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/NgramPredictor.cs:323) chooses unigram or bigram by the density of observations, not trigram. The present E05 baseline is still TrigramModelV2.

That is, the current baseline/enhanced differ at the same time by the mask and by the internal ranking. `prev2` participates in the choice of the mask, but not in the probability of the candidate. This may be a useful protection against sparseness, or may lose a discriminating context; the influence by domain/data is not measured. It cannot automatically be declared a degradation.

### A correction to the future protocol

In [micro E05-LK](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/30-MICRO-EXPERIMENT-HISTORICAL-QUALITY-RECHECK-2026-10-16.md>) the arm of the present GrammarMaskFilter is named `archive parity`. This is too wide: the present NgramPredictor is not the former trigram ranker. Such an A/B correctly checks **the influence of the mask sources in the current algorithm**, if the rest is identical; it does not reproduce the whole archive experiment.

For a future check one must separately fix two factors: the mask source (train-only/full) and the ranking (the old trigram/the present adaptive unigram-bigram). First one factor on one frozen panel, then the other; do not execute the full big matrix automatically. The vocabulary, OOV and fallback must be identical in the compared arms and explicitly described. The cleanliness of the new research does not require rewriting the old receipt.

## E07 and other people's proxies

N30 again describes the token-index/char-index mismatch and the unused parent/scope in the tier. This is already considered at the primary level in [06,H-01](06-helper-findings-reconciliation.md); a new file name does not create a new cause. The proposed Python uses manually given pieces `public`, space, `class` etc. Its 7/8 mismatches are not a measurement of a real BPE/Roslyn corpus.

[The Python source](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/30-historical-seams-microproxy.py>) and [the receipt](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/30-historical-seams-proxy-result.json>) are read fully. They demonstrate arithmetic/lookup, they do not launch the considered .NET methods. The E21 value score10 in the proxy is given manually; the git lineage found above is stronger than this demonstration for the question of the real past. The proxy was not executed here.

## What remains open

The found changes of 6–7 May establish differences of implementations, but not runtime causality. Needed are matched saved data or separately allowed future checks, a confirmation of the ordinary consumer and the area of applicability: C# AST, stack routing and the splitting of composite requests differ. The independent neural generation of RP01 is not established as a consumer of these mechanisms. The old successful results are kept with their real limited meaning.

Read are the concrete helper N30-E05/E07, E20/E21, the historical micro-design and both Python artifacts. The other new files are listed in 48 and are not considered processed by this dossier. The source snippets/current history is checked; the completeness of the binary provenance is not claimed. Only the Markdown is changed.
