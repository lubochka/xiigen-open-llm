# The conversion of a lesson into a Unit: roles, keys and word correspondences

Date: 2026-10-16. Phase `READ_ONLY_RESEARCH`. A continuation of the check of the new intake [42](42-helper-f4d79705-new-intake.md). Read are helper N28/N29 and the corresponding sections of the current C# sources. There were no native checks, proxy, training or changes of the product.

## The main conclusion

A right full pair of translations does not yet guarantee the right material for each sub-Unit. Between the pair and the trained recipient the program itself creates features, dictionary correspondences and the requirements of the checker. Exactly here errors are possible which the subsequent saving of the checkpoint honestly saves. This is an independent path of structured training; it must not be mixed with the direct DPO gradient of RP01.

## 1. The parser may swap the concept and the context

[TranslationTrainedUnits.cs](../../../27.TranslationDomain/TranslationTrainedUnits.cs): `Verify` 1071–1080 creates the string `expected 'ready' for concept LAUNCH_OP in context ADD_OP`. `TryParseIssue` 1216–1247 does not extract these named fields. It iterates over the enum names, searches for them through `Contains` and assigns the first found as source, the second as context. [TranslationUnitContracts.cs](../../../27.TranslationDomain/TranslationUnitContracts.cs), 59–77: ADD_OP is located before LAUNCH_OP.

By the source the indicated string turns into `(ADD_OP, LAUNCH_OP)`, although it means the opposite. `TrainOnExample` 1094–1119 writes the pair into `_conceptRules`. `Verify` additionally checks the presence of the source concept only and does not require the context. These are two different defects, for which different comparisons are needed.

A limitation of reachability: [TranslationStructuredBatchBuilder.cs](../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs), 128–141, in the ordinary `BuildGeneralBatch` creates an issue of the form `for translated quality marker`, without two concept names. Therefore one cannot claim that each present DPO pair trains a swapped rule. For this mechanism a real lesson with such a concept/context issue or a saved rule is needed. On the same signature a separate `_requiredTermsBySignature` may hide the error; a new source is needed.

A consumer exists: [TranslationDirectionAdapters.cs](../../../27.TranslationDomain/TranslationDirectionAdapters.cs), 124–139 calls the trained tokenizer, executor and verifier. A refusal of the verifier leads to a fallback, except for a sufficiently confident phrase-map candidate. This caveat must be kept in the future experiment.

The sent `28-ROLE-PARSER-MECHANISM-PROXY-RESULT.json` contains 5 artificial cases: current 4/5, parser-only 4/5, parser+context 5/5. The file is read as another's saved observation, the script was not launched. It itself shows: one fix of the parser moves a false refusal between two cases, but does not improve the overall score on this set. Calling parser-only a proven improvement is not allowed. Besides, the proxy omits the signature/marker rules and the adapter fallback.

A future experiment: one exact concept/context lesson, a new signature, variants source-only/context-only/both, a right and an erroneous answer; separate arms "parser" and "context check". Keep the real rule and the refusal of the ordinary adapter. **Not launched.**

## 2. A key extracted from rejected may be absent on a new user request

Builder 94–98 computes the source signature, then adds `BuildRuleTags(pair.Rejected)`. The resulting key goes into the semantic, executor and verifier examples (106–141). An arbitrary annotation of the negative side becomes part of the key of the chosen answer.

In `SemanticTokenizerUnit` 94–100 and 130–140 there is an exact correction for the same text: it really may return the trained signature. Therefore "the runtime will never see such a key" is too strong a statement. But on a new text an arbitrary teacher-only label does not have to be derivable from the original sentence. The Prefix/structure fallback may also hide the difference.

This specifies the already found [inconsistency of RuleTags and keys](23-language-context-and-learned-rule-scope.md), and does not prove a new general failure of kNN. For a correct architecture one must distinguish the explanation of why rejected is wrong from the features really available when accepting a new request.

A future experiment: identical source/chosen and an identical subject error of rejected, only the service label `[RULE:...]` changes; the keys of three Units and the route exact/new-source are recorded. The meaning of the negative answer must not be changed at the same time. **Not launched.**

## 3. The trained tokenizer and the measured executor use different representations

Executor `TrainOnExample`, 413–422, keeps the full `example.SemanticSignature`, but gets prefix/structure through a new basic `TranslationSemanticTokenizer`. `Executor.MeasureAccuracy`, 460–481, also creates a basic tokenizer. The ordinary adapter, on the contrary, applies the trained `SemanticTokenizerUnit`.

At a really corrected pattern/signature these are different execution conditions. But the ordinary builder takes `sequence.Pattern` from the basic tokenizer as chosen; such a self-signature often does not create a real change of the pattern. Therefore the presence of two tokenization implementations by itself does not prove that this launch lost the correction.

This source check supplements [36: the Unit metrics and the real consumers](36-helper27-state-replay-and-quality-review.md). The tokenizer score checks the pattern, and not the whole signature; the Executor score — the exact text through the basic tokenizer; the verifier source-marker helper 1265–1266 explicitly uses `ru`. No such local accuracy is automatically equal to the quality of the whole multilingual Flow.

A future experiment: one independently grounded lesson really changing the pattern; compare the basic/trained token sequence and the index keys on a new source. Further, the same answer through the local scorer and the ordinary adapter. Keep exact, prefix, structure and fallback separately. **Not launched.**

## 4. The first words of a right translation do not have to correspond to each other

Builder 328–383: after the explicit/inferred/marker mappings the first source token, except PREP/CODE_IDENTIFIER, is added in a pair with the first word of chosen. `seen` protects only from a repeated record inside one pair. The check `IsTargetWordCompatible`, 480–493, distinguishes the script/direction, but does not establish a meaning correspondence.

Executor 424–455 accepts these mappings; `AddWordMapping`, 744–755, replaces the dictionary entries with the last value. This mechanism was already described in [13](13-domain-context-and-dpo-subunits.md). The new useful proposal of the helper is to compare the order of two right lessons with swapped roles of the words.

Conditional RU→EN examples: «Книгу долго читал я» ("I read the book for a long time", with the object first) → «I read the book for a long time», then «Книгу долго читал он» ("He read the book for a long time") → «He read the book for a long time». The positional heuristic may write `книгу → I` (`книгу` is "the book"), then `книгу → He`. This is a forecast, not an actual output. The earlier triggering marker heuristic may separately write `долго → I/He` (`долго` is "for a long time"); it must not be changed unnoticed at the same time with the positional arm.

A future experiment: first show the actually built mappings and their origin; then the same two lessons in two orders, with/without only the positional fallback. New source-family-disjoint requests; keep the chosen branch, since exact/phrase/kNN may hide a dictionary error. The subject assessment is who performed the action and on what; grammatically admissible variants of the translation are not to be counted as an error. For positional machine formats such a heuristic may be useful, for a free word order — not. **Not launched.**

## A check of the proposed future protocols

The matrix `28-MICRO-N28-CASE-MATRIX.json` really contains 4 train candidates and 16 heldout candidates, of which 12 are supposed to be chosen. In its `actual_counts` all values are zero: there is no admitted set, no frozen exam and no established key divergence yet. This is a preparation of a choice, and not an executable approved benchmark. Some archive expected add an emoji that is not in the input (TR-HO-34/36), or a question mark to a non-question (TR-HO-38/42). Before applying the exact/emoji criterion one must separately determine the admissibility of such a change, without fitting the gold to a future answer.

There is a technical specification to E0/E1 from `28-MICRO-N28-CAUSAL-AB-EXPERIMENT`: the ordinary `TrainedTranslationAdapter.TranslateAsync` itself gets the candidate from the executor and does not accept a translation prepared in advance. Therefore the panel 8 valid + 8 invalid should be checked through the real `Verify(candidate,tokens)` with the same trained tokens; assess the ordinary adapter separately on the answers really obtained by it. Otherwise different outputs are compared and a change of the assessor is mixed with a change of the answer. This is a conclusion from the signature and the body of the adapter 117–139, and not an executed experiment.

For N29 the right separation is kept: a change of only the service annotation shows the dependence of the key, but not the quality; a separate treatment changes the way of building the key at unchanged bytes of both sides. For word alignment a control of the marker heuristic is mandatory. Changing the marker and the positional fallback at the same time would mean checking two factors.

The labels `READY-TO-IMPLEMENT`, `CURRENT TASK` and the commands in other people's cards are not a permission to launch. Their old restrictions on writer/model roles also do not change the current direct order: here only search, analysis and these Markdown; the simulation material is not renamed and not re-attributed.

## What should not be concluded yet

These source differences do not establish the cause of the low result of the direct neural RP01. It is not proven that exactly they explain the memory of a successful transfer of the matrix experiment into kNN. Both open questions are kept: the actual consumer of a concrete lesson and the exact historical donor. A fix of the mechanism and a growth of quality are separate future measurements.
