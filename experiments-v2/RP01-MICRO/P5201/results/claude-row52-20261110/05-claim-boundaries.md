# The limits of the claims: question 9

An analysis of the fifty-second row of the queue of experiments (identifier Q052). Four baskets; in each one, a claim and what it rests on.

## Proven by an observation of this build (of a concrete run on a concrete code snapshot)

1. On the snapshot 703e3c5dd3a (30.10) the product builder of the training package took the rule tag from the rejected side and wrote it into the address of the lesson; for the two pairs about tense both labels pointed to the opposite tense (A: 0 correct of 2). Replacing the source alone by the verified tags gives 2 of 2 with the rest of the package equal byte for byte.
   Evidence: `attempt-0001/after.json` `address_labels` -> A: `RULE:TENSE_PRESENT` for the past row, `RULE:TENSE_PAST` for the present one; B: the other way round; `arms.json` `copy_fidelity_batch_identical=true`.
2. The base tokenizer on that snapshot did not distinguish the tenses of these two rows: the signatures of «Он проверил файл» ("He checked the file") and «Он проверяет файл» ("He checks the file") matched to the last character.
   Evidence: `before.json` `base_tokenizer_train_readback` -> two identical signatures; `run-stdout.log` -> «базовая разбивка различает времена сама по себе: нет» (the base split distinguishes the tenses by itself: no).
3. The full address with the appended tag is unreachable by any exam row in any arm (0 of 4 and 0 of 4), and the prefix and structural cells of the neighbour memory hold both translations under one key.
   Evidence: `metrics.json` `full_signature_reachable_a=0`, `full_signature_reachable_b=0`, `PrefixTargets` for e1–e3 -> both translations.
4. All the trained answers of both attempts (16 of 16) are obtained from the exact text memory of the executor, which does not read the address of the lesson; therefore the permutation of the tags drops the address 2→0 and does not change the answers 4→4.
   Evidence: all `AdapterId`/`AnswerAdapter` are equal to `executor-ru_en-exact-source`; `mutation_sensitivity.dropped_on_answers=false`, `dropped_on_address=true`.
5. On the snapshot of the second attempt (the parent of 8095693765f, 09.11), where the transfer already stands in the product: the reproduced "old" source of the tag gives 1 correct tense of the address of 4 (below the limit of a constant answer 2 of 4), the verified side gives 3 of 4; the answers are 4 of 4 in both arms; the cold panel is 0 of 4 with refusals.
   Evidence: `attempt-0002/arms.json` `TenseAddressesCorrect` 1 and 3; `before.json` `верных_ответов 0` (the number of correct answers).
6. The exit code 9 of the first attempt is the firing of two guards of the program and not a failure: the status is COMPLETED, the error stream is empty.
   Evidence: `Program.cs:891`; `run-stderr.log` 0 bytes.

## Proven for the named unit (it carries over to the unit, not to the build)

1. For the product builder `TranslationStructuredBatchBuilder.BuildGeneralBatch`: the source of the rule tag reaches the address of the lesson and determines its tense label entirely; since the base tokenizer did not distinguish the tenses, the appended tag was the ONLY thing that distinguished the addresses of the two lessons. This is a property of the unit, confirmed by both attempts on different code snapshots.
2. For `SemanticTokenizerUnit` after the training: the correction of the parse is read at the same address, therefore in arm A the product tokenizer returned a signature with the opposite tense (0 of 2), and in arm B the correct one (2 of 2).
   Evidence: `attempt-0001/report.md` section "The actual addresses of the lessons"; `after.json` `pattern_correction_signatures`.
3. For `ExecutorUnit`: the first branch of the reading is the exact memory by the key "the words of the source + the topic" without rule tags (live code lines 391–399), therefore the axis of the answer is blind to the factor by construction and not by chance. This is confirmed both by an observation (16 of 16 answers from this branch) and by a reading of the live code.
4. For `TranslationSemanticTokenizer.BuildRuleTags`: the tag "past tense" is put on a verb by an unconfirmed guess («проверяет» ("checks") receives `RU:TENSE:PAST`): on the snapshot of the first attempt unconditionally, on the live code through the reading `VerbWithUnverifiedTenseGuess` with the comment "the previous guess, not corrected here".
   Evidence: live code lines 303–307; the cold panel of the second attempt -> `TrainedSignature` of the row «Он проверяет файл» ("He checks the file") contains `RU:TENSE:PAST`.

## Not proven at all

1. That the correction of the source of the tags improves the translation: the answers are identical in both arms of both attempts (4 of 4), and the panel is blind to the factor by construction.
2. That the factor is harmless: the panel is insensitive, so "nothing breaks" does not follow from it.
3. That the collision of both translations in one cell of the neighbour memory does real harm: not one request got as far as this cell.
4. That the lessons are saved to and restored from disk: the state is recorded only as fingerprints and counters (the criterion P52-CHECKPOINT-BYTES is not fulfilled).
5. That the arm "before the correction" of the second attempt equals the historical product: the extracted tags passed through the present canonicalization and reconciliation, which the old product did not have; "the disappearance of two grammatical facts" from the address is a property of the present reconciliation that received a wrong tag, and not of the old path (in the first attempt the old address kept these facts next to the contradicting tag).
   Evidence: `attempt-0001/after.json` `address_labels.a[0].StoredSignature` = `SOV|RU:SUBJECT:MASC|RU:TENSE:PAST|RU:VERB_GENDER:MASC|RU:AGREEMENT:SUBJECT_MASC_PAST_MASC|RULE:TENSE_PRESENT`; `attempt-0002/arms.json` the arm "before", row 1 -> `SVO|DATA_ENTITY|RU:SUBJECT:MASC|RU:TENSE:PRESENT|RULE:TENSE=PRESENT`.
6. That the full address with a verified tag is reachable by an ordinary request on the live code: line 138 of the builder still appends the tags to the key; whether it is read is not checked by this analysis, the card (supplement 116) calls this a remaining defect.

## Not measured at all

1. Generalisation: there are no held-out rows, the panel is the training rows and their variants with a full stop.
2. Other directions, topics, families of pairs, languages: one domain, one direction RU→EN, one family "tense", two rows.
3. The neighbour memory without the exact memory in front of it: what a search by neighbours will return for a row that is not in the exact memory.
4. A continuation of the training from a saved point, writing/reading the state from disk, the product tests and the common cycle of checking.
5. The cost of the factor in time and memory: the arms went in a fixed order in one process, there are no repeated runs; the numbers of the resources are observations without an established reason (said in the report, item 6).
6. An independent check: neither of the attempts had an independent checker (both reports admit this).
