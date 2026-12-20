# The transfer: question 10

An analysis of the fifty-second row of the queue of experiments (identifier Q052). The rule of the owner: a transfer is allowed if (a) there is a significant improvement, more than 5 percent, in useful parameters without a significant deterioration of others (a growth of processor time is not considered an obstacle), OR (b) an obvious logical error of the diagnostics, the saving or the restoration of correct answers is corrected.

## Is the ground fulfilled

**Yes, by item (b).** A correct lesson was saved at an address marked with the opposite tense: the tag was taken from the side "how it is wrong". This is an obvious logical error in the saving of correct answers, not a statistical one but a deterministic one: 0 correct labels of 2 in the product against 2 of 2 with the corrected source, with the rest of the package equal byte for byte (the control of the fidelity of the copy) and with the reverse effect from the permutation of the labels (2→0). The second attempt on the present code repeats the direction: 1 of 4 (below the limit of a constant answer) against 3 of 4.

Evidence: `attempt-0001/metrics.json` -> `address_label_correct_a=0`, `address_label_correct_b=2`, `address_label_correct_b_mutated=0`, `copy_fidelity.batch_identical=true`; `attempt-0002/arms.json` -> `TenseAddressesCorrect` 1 and 3.

**By item (a): no.** The parameter that is useful to the user, the text of the translation, did not change (4 of 4 in both arms of both attempts); there is an improvement only by the internal parameter "correctness of the address label". There are no deteriorations on the measured axes (the answers, the number of records, the size of the state match).

Evidence: `metrics.json` `contrast.answers_differ_between_arms=false`; `attempt-0002/metrics.json` `ответы.изменение=0` (the change of the answers).

Limitation: "0 of 2 → 2 of 2" on two rows is a complete correction of a deterministic error and not statistics; I do not count percentages on such a sample.

## Does the transfer ALREADY stand in the product

**Yes, it has stood there since 01.11.2026.** Commit 1c6eb412af3 "The rule tag with which a correct lesson is saved was collected from the side "how it is wrong"; … (a transfer by plan 105, address P52)": `TranslationStructuredBatchBuilder.cs` was changed (34 lines), `TranslationVerifiedRuleTags.cs` was added (149 lines), the tests `TranslationVerifiedRuleTagTests.cs` (294 lines), the oracle and the documentation. The live code of the builder, lines 112–138: the source of the tag is only `pair.VerifiedRuleTags` (the verified side), with canonicalization and a refusal of the batch at a wrong annotation; the call `BuildRuleTags(pair.Rejected)` is no longer in the file. In addition, on 09.11 (commit 0213a843012) the reconciliation of the set of tags `ReconcileTrainedTags` and the reassembly of the key by the shared composer `ComposeSignatures` were added.

Evidence: `git show --stat 1c6eb412af3` -> the list of files above; `grep -n 'BuildRuleTags(pair.Rejected)' 27.TranslationDomain/TranslationStructuredBatchBuilder.cs` -> empty; lines 112–115, 125, 138 are read; `git log -S'ReconcileTrainedTags'` -> 0213a843012.

The card knows this: the block "Clarification after experiment 88" says "The transfer 1c6eb412 corrects the chosen/rejected provenance of the tag: the correctness of the tags 0/2→2/2 with the former answers 4/4→4/4. This result must not be turned into a gain of the accuracy of the translation".

Limitation: I did not launch the tests of the transfer (`TranslationVerifiedRuleTagTests`) and did not check their result; the fact of the transfer is established from the live code and the history.

## A proposal on the candidates (the decision is the owner's; the code does not change)

1. **The transfer for this row is closed, there is nothing to repeat.** The ground (b) is fulfilled, the edit is in the product, the second attempt confirmed it on the present code. What remains is documentary (see `09-findings.md`).

2. **A candidate for a NEW experiment, not for a transfer now:** the proposal of the second attempt is to bring the reconciled set of training tags into the address of the exact memory of the executor (`ExecutorUnit`, `_exactTopicSourceMap`, live code lines 371, 391–399; the key `TranslationExactSourceKey.Create(слова источника, тема)` (the words of the source, the topic)), so that a wrong tag of the tense becomes visible on the axis of the answer. The ground by the rule of the owner is NOT measured for this candidate: neither of the attempts showed an improvement of the answers, and a change of the key of the exact memory can break the finding of lessons by a request (a request has no rule tags: this is exactly the reason why the full address of the neighbours is unreachable, 0 of 4). A separate experiment with held-out rows is needed.

3. **A separate defect found along the way, without a measured ground:** the tokenizer puts "past tense" on a verb by an unconfirmed guess (`TranslationSemanticTokenizer.cs` lines 303–307, «проверяет» ("checks") → `RU:TENSE:PAST`). The live code itself says "it has its own work row". As long as this is so, the distinction of the tenses in the address rests only on the verified tag. It must not be transferred without an experiment: this is a change of the parse and not a correction of the saving.

4. **The reachability of the full address with a tag** (0 of 4 in the first attempt): the live builder still appends the verified tags to the key of a lesson (line 138); the card (supplement 116) calls the reading of these four representations in the unit a remaining defect. I have not checked this on the live code, and it was not measured by any attempt after the transfer: a candidate for a separate row.

Limitation: items 2–4 are proposals of the checker from the code that was read; they have no measured ground by the rule of the owner, and they must not be transferred under this row.
