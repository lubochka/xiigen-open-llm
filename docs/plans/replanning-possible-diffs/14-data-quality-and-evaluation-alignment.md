# The training data C#500 and EN→RU500: composition and semantic contrast

16.10.2026. The research continues. Phase `READ_ONLY_RESEARCH`: reading of the saved data and sources, without new training, a tokenizer/probe run or a change of JSONL.

The line numbers of the product code are tied to `0eccbdc3c4efb90adf1d699806cbfa9f5610998d`; the historical numbers in D-05 to the explicitly indicated `27aee6b44ff`. At the final reading HEAD is already the external `f2dea8e67781c54a29ef407b40efcc46dc4f9363`. The targeted diff from 0ecc for `01.Tokenizer`, `11.DPO`, the simulation Experiment, `27.TranslationDomain` and both train500 is empty; these sources did not change. The original statistics at the beginning were recorded by the parent; the substantive continuation and the repeated reading of the SHA by the researcher `/root/rp01_diff_investigation_astra`. There were no nested executors.

## What was counted directly from the files

| Indicator | C#500 | EN→RU500 |
| --- | ---: | ---: |
| Records | 500 | 500 |
| Unique IDs | 500 | 500 |
| Unique source prompts | 500 | 500 |
| Unique chosen texts | 403 | 500 |
| Unique rejected texts | 389 | 500 |
| Bitwise identical chosen/rejected in one record | 0 | 0 |
| Chosen longer than rejected | 174 | 210 |
| Rejected longer than chosen | 175 | 171 |
| Equal length of the sides | 151 | 119 |
| Declared metadata groups | 25, of 20 records each | 20, of 25 records each |

This is a result of parsing JSONL and comparing strings, not a run of a training algorithm. The length here was measured by `String.length` when reading in JavaScript, that is in UTF-16 units, **not in tokens of the model**.

| Length: minimum / median / maximum | C#500 | EN→RU500 |
| --- | --- | --- |
| Prompt | 99 / 104 / 140 | 52 / 68 / 91 |
| Chosen | 48 / 73 / 79 | 13 / 34 / 58 |
| Rejected | 48 / 72 / 79 | 10 / 33 / 66 |

Sources:

- [C# train500.jsonl](../../../training-data/dpo/csharp-code-documentation/simulation-csharp-500-v1/train500.jsonl), SHA256 of the read UTF-8 content `c78a620a01cd2ab1d35962eb3521a9e87ee51deeedc325dfc809112b0e035935`; matches the read `input-manifest.json`.
- [EN→RU train500.jsonl](../../../training-data/dpo/translation-en-ru/simulation-enru-500-v1/train500.jsonl), SHA256 `39e462279314d1b4076a8ac25ebf4f46b4ade5649dc022f16b5425277bdffb03`.

A repeating correct answer for different inputs is not by itself an error of the set. The number of different prompts also does not prove the independence of the semantic tasks. A comparison of raw strings does not replace a check of the preservation of the difference after the real tokenization; the current exact-v2 path is traced separately in 12.

## The first directly read examples

In C# `simulation-csharp-doc-f06-008` the chosen answer explains `int x=10; int y=x++;` through the old value 10, the rejected one through the new 11. Here a subject difference exists: the postfix increment returns the former value. This is one read example, not a manual check of the content of all 500. The metadata field `csharp_runtime_verified=false` does not cancel a separate oracle report saved earlier; the presence and the boundaries of that report are taken into account separately.

In EN→RU `enru-0385` the source `Wear either the blue shirt or the white shirt` is matched with the chosen «либо … либо» (either … or) and the rejected «и … и» (both … and). This is a substantive contrast of an alternative and a joint action. It also does not prove the correctness or the independence of the whole set.

## D-01. The relative goal does not single out the common correct beginning of the answer

This is the most concrete found limitation of the combination **of the data and the current goal**, and not a detected error of the computation of DPO. When reading the whole C# JSONL a string property was checked: **500/500 pairs start both sides with `It writes `**. For the semantic evaluation one representative of each of the 25 categories was read manually; this is not a manual check of all 500. The hashes of both train500 were read again from disk and matched the ones given above.

In ENRU there are even longer common beginnings. For example, `enru-0285`, line 412: `A metal spring inside the toy pushes the lid up.` → both sides start with «Металлическая пружина внутри игрушки толкает крышку» (“A metal spring inside the toy pushes the lid”), then chosen has «вверх» (up), rejected «вниз» (down). Both sides already render `spring` correctly as «пружина» (a coil spring). `enru-0286`, line 413: in both sides `book a room` is already translated as «забронируйте комнату» (“book a room”), the difference is tomorrow night versus tonight. For these two pairs the correct meaning of the ambiguous word is in the common part.

**Why this is essential.** The current exact objective compares the sums `log π(chosen|prompt) − log π(rejected|prompt)` relative to the frozen reference: [DpoTrainer.cs](../../../11.DPO/DpoTrainer.cs):879–904,1036–1068. If the two sides have an identical token prefix `c`, then the common term `log π(c|prompt)` is subtracted. The two backward passes get upstream values equal in magnitude and opposite in sign; the exact branch does not divide them by different lengths (`:1088,1115,1119`). In other words, the comparison teaches distinguishing the tails **with the correct beginning already given**, but does not set a separate goal of making this beginning itself probable.

This is a conclusion from the formula and the sources, **not a zero gradient measured here**. The exact conditions: an identical prompt, identical prefix IDs, a causal full forward, one policy, zero dropout and a summed objective. The last runner requires dropout=0. [BpeTokenizer.cs](../../../01.Tokenizer/BpeTokenizer.cs):73–81 encodes separate regex chunks; [RegexSplitter.cs](../../../01.Tokenizer/RegexSplitter.cs):16–21 separates words and numbers. Such a source contract supports the assumption of identical IDs of full initial words; **a raw common text by itself is not yet a proof of identical segmentation**. The exact material encodes each response separately, which allows checking this exactly later. A new tokenization and a comparison of the token prefix were not run here. The gradients from the differing tails can still **indirectly** change the common prefix through common parameters. One must not say “no training of the beginning is possible”.

**The link with the recipient.** `Experiment.cs:114–124` passes the raw prompt/chosen/rejected into the exact material and the trainer; family/law/expected_stdout from metadata do not become an additional task for Student. Free generation from [12](12-student-update-to-generation-path.md) gets only the prompt and has to choose the beginning itself. In all three saved C# answers the beginning is not a coherent `It writes …`; the ENRU outputs are also not an understandable translation. So the difference between a conditional preference of the correct tail and an independent forming of the whole phrase refers to the actually failed ability.

**Status:** a confirmed property of the data and of the mathematical goal; the causal contribution to RP01 is a hypothesis so far. This is not a proof of bad chosen or of the need to replace DPO. Applying DPO to a base that already confidently builds such beginnings can be appropriate. Here the fitness of this base is not proven separately.

**The narrowest future contrast, without a run:** one C50 and three existing C# free3 prompts; the only factor is whether the model is given the common beginning of the answer, without the number and the law. A starts the answer itself, B gets the same prompt-ID prefix and the separately encoded common response beginning from the exact material, then continues. One must not simply glue the raw prompt and the answer and unnoticeably change the BPE framing. At most six generation calls with an identical common 48-token response budget, zero updates/Teacher calls; a future small wrapper of the existing consumer for the exact token prefix is needed. There is no new caller here. Count separately the correct numerical/semantic tail and the ability to start an own answer. If B gives correct tails and A does not, this supports the narrow explanation about the beginning of the sequence. If both sides remain incoherent, the explanation “only the correct beginning is enough” is not supported; the quality of the data and of the base is not distinguished by this. The provided prefix is not to be passed off as an own skill of the model.

**A conditional later comparison of the goal, also only a design:** identical B0/reference, tokenizer, q/v-LoRA, seed and the first 10 physical rows of C# train500; one minibatch/one update in each branch. The only factor is the coefficient of an additional chosen-only next-token loss (`λ=0` versus a `λ>0` set in advance, for example 0.1). These are two updates, 80 internal DPO forward calls with four forwards per pair; the chosen forward for the additional goal should be reused. Observe separately the NLL of the common prefix, the state, the preference and the own answers on TRAIN controls/separate new substitutions. This will require a separate permission and a future small loss hook from a cheaper executor. An improvement of only NLL/the gradient is not a useful answer. The absence of a free improvement after one update on a weak base carries little information. Neither warm-up nor λ was tried here; λ must not be chosen by the check answers.

## D-02. A part of the C# diversity is substitutions, and some answers and features are constant

The analysis of the rows inside a metadata family showed: f10 (`integer_division_before_double_assignment`), f11 (`double_operand_before_division`) and f14 (`integer_bitwise_and`) have only **one unique chosen text per 20 rows**. f10/f11 always answer `True`, f14 — `3`. These are not erroneous answers: the existing oracle supports them on these inputs. But the number 500 does not mean 500 different ways of explaining the law.

Exact examples: f10 `simulation-csharp-doc-f10-016`, line 38 (`double x=35/2; … x==17`); f11 `…f11-020`, line 19 (`(double)43/2>21`); f14 `…f14-017`, line 45 (`79&3`). The first two families admit a template correct answer without computing a new number; the AND family admits a constant `3`. On heldout `near-014`, line 14 in `heldout25.private.jsonl`, there is already `109&5` and the answer `5`, therefore the constant 3 does not transfer. This is a limitation of the control of the ability, not a proof that Student actually learned the shortcut.

Additionally all inputs f12/f13/f19 were read: the value `b` changes, therefore the claim “the opposite boolean branch is not shown” is wrong. However, the numerical parameter and the boolean are linked: in f12/f13 an even x is accompanied by true, an odd one by false; in f19 the same link exists for the first numerical operand. For example, lines 9/51 (`x=12,b=true` / `x=7,b=false`) and 18/81 (`14,true` / `17,false`). Distinguishing the boolean by an irrelevant numerical parity remains an admissible shortcut hypothesis. The current `near-012` (`31,false`), `near-013` (`32,true`), `near-019` (`31,false`) keep this link, that is, they do not check its breaking.

**The boundary of causality:** the free C# cases are f04/f12/f22, and not f10/f11/f14. Therefore the constant chosen in three other families do not explain 0/3 directly. And an incoherent output does not yet look like a mastered shortcut. An own correct answer at least on a familiar structure is needed before attributing the errors of transfer to a concrete heuristic.

**A future minimal contrast, not performed:** for one f12 keep everything, including x and the decoder, identical, change only the literal `b=false↔true`. On two x set in advance, one even and one odd, get four own answers of one saved checkpoint. A correct change of the result in both pairs refutes the shortcut “the boolean is determined by the parity” in these cases. Four unreadable answers give INCONCLUSIVE on the shortcut, and not a confirmation. For f14 a contrast of the mask with one left operand is needed separately; do not mix it with the boolean check.

## D-03. The read representatives of all categories and the boundaries of their contrast

The tables give **the physical rows of the corresponding train500.jsonl** with the SHA from the beginning of the document, the full row IDs and the content of the read example. For these representatives chosen is better than rejected on the given question; no explicitly inverted label was detected. This is a subject reading, and not a new external grader and not a certificate of all 1000 pairs. Additional targeted readings are stated below.

| C# family | Line / ID | Observed contrast |
|---|---|---|
| f01 precedence | 6 / `simulation-csharp-doc-f01-005` | `7+3*2`: 13 versus 20; order of operations |
| f02 parentheses | 33 / `simulation-csharp-doc-f02-006` | `(8+4)*3`: 36 versus 20 |
| f03 positive division | 4 / `simulation-csharp-doc-f03-016` | `35/2`: 17 versus 18 |
| f04 negative division | 29 / `simulation-csharp-doc-f04-001` | `-8/3`: −2 versus −3; toward zero versus downward |
| f05 remainder | 8 / `simulation-csharp-doc-f05-001` | `-8%3`: −2 versus +2; sign of the dividend |
| f06 postfix | 1 / `simulation-csharp-doc-f06-008` | `x=10; y=x++`: y=10 versus 11 |
| f07 prefix | 17 / `simulation-csharp-doc-f07-003` | `x=5; y=++x`: y=6 versus 5 |
| f08 numeric→string | 27 / `simulation-csharp-doc-f08-014` | `16+4+"6"`: 206 versus 1646 |
| f09 string→numeric | 5 / `simulation-csharp-doc-f09-001` | `"3"+3+3`: 333 versus 36 |
| f10 double assignment | 38 / `simulation-csharp-doc-f10-016` | The int division happens before the assignment to double |
| f11 cast before division | 19 / `simulation-csharp-doc-f11-020` | The cast of the operand keeps the fractional part |
| f12 && | 9 / `simulation-csharp-doc-f12-010` | true on the left permits the increment on the right |
| f13 \|\| | 53 / `simulation-csharp-doc-f13-003` | false on the left permits the increment on the right |
| f14 bitwise AND | 45 / `simulation-csharp-doc-f14-017` | `79&3`: 3 versus 79 |
| f15 bitwise OR | 12 / `simulation-csharp-doc-f15-010` | `51\|3`: 51 versus 3 |
| f16 XOR | 7 / `simulation-csharp-doc-f16-009` | `47^3`: 44 versus 47 |
| f17 left shift | 22 / `simulation-csharp-doc-f17-016` | `18<<2`: 72 versus 36 |
| f18 signed right shift | 3 / `simulation-csharp-doc-f18-010` | `-41>>1`: −21 versus −20 |
| f19 conditional | 18 / `simulation-csharp-doc-f19-012` | true chooses 14, not 21 |
| f20 loop bound | 13 / `simulation-csharp-doc-f20-009` | `j<11`: 11 iterations, not 12 |
| f21 array indexing | 2 / `simulation-csharp-doc-f21-001` | Index 1 is the second element 10, not the first 3 |
| f22 reference alias | 14 / `simulation-csharp-doc-f22-008` | The assignment to y[0] changes the array visible through x |
| f23 value copy | 16 / `simulation-csharp-doc-f23-017` | A change of y does not change the separately kept int x |
| f24 unchecked byte | 35 / `simulation-csharp-doc-f24-020` | 276 turns into 20, does not saturate to 255 |
| f25 char promotion | 128 / `simulation-csharp-doc-f25-006` | `'F'+4`: the number 74, not the character J |

These are plausible erroneous laws/outputs, and not a random unrelated rejected. The reverse families f01/f02, f06/f07, f08/f09, f10/f11 and f14/f15 are partially linked; the table does not make them statistically independent tasks.

| ENRU metadata.family | Line / ID | Meaning of the chosen and the rejected |
|---|---|---|
| polarity_negation | 22 / `enru-0013` | cannot print in color → «не может» (cannot) / «может» (can) |
| agent_and_recipient | 5 / `enru-0047` | The brother shows to the sister, not the other way round |
| ownership_and_reference | 13 / `enru-0053` | The pen of the student, not the teacher's own pen |
| number_and_amount | 8 / `enru-0098` | Most of the windows, not the smaller part |
| tense_and_time | 2 / `enru-0111` | Goes every day, not went once |
| temporal_order | 42 / `enru-0133` | After dinner, not before |
| conditions | 4 / `enru-0168` | The key is a necessary condition of opening |
| obligation_and_permission | 9 / `enru-0198` | Recommends the book, does not require it |
| comparison_direction | 17 / `enru-0203` | The new road is wider than the old one, not the other way round |
| spatial_location | 30 / `enru-0229` | The cat is under the chair, not above it |
| spatial_direction | 7 / `enru-0269` | From the tank into the basin, not back |
| concrete_word_senses | 15 / `enru-0283` | The glass is filled with water, not with milk |
| modifier_attachment | 3 / `enru-0323` | The boy is hungry, the dog is fed; rejected changes both states |
| referent_agreement | 18 / `enru-0347` | The boy is cold, not his parents |
| quantifier_scope | 48 / `enru-0368` | Only the blue box, not only the boy |
| coordination_and_alternatives | 1 / `enru-0385` | Either the blue or the white shirt, not both |
| cause_and_purpose | 10 / `enru-0404` | The found dog is the cause of the smile, not the other way round |
| duration_and_frequency | 37 / `enru-0445` | Three times a week, not a single occasion |
| state_change_and_continuation | 19 / `enru-0458` | The rain stopped, not started |
| information_requested | 52 / `enru-0483` | The question “when”, not “where to” |

**A new boundary of the categories.** Additionally all 25 `concrete_word_senses` and all 25 `quantifier_scope` were read. The label of the first group does not equal 25 contrasts of choosing the meaning of an ambiguous word. `enru-0277`:155: both sides correctly translate bat as the animal, they change night/day; `enru-0282`:107: both translate bat as the club, they change the material; `enru-0285`:412 and `0286`:413 are considered in D-01. At the same time real contrasts exist: `enru-0276`:121 and `enru-0281`:60 oppose bank/river bank. Therefore this is a **mixed composition of the family**, not a proof of the absence of training of the meanings of words and not an erroneousness of all its pairs.

`quantifier_scope` has both placements of only: `enru-0363`:200 “Only the boy opened the blue box” and `enru-0368`:48 “The boy opened only the blue box”. The rejected variants mutually show the other scope. This is a counterargument to the version “in TRAIN there is no distinction of the scope of only at all”. The sentences themselves do not have to be logically incompatible in every world; for translation the preservation of the asserted restriction matters. Therefore the possibility of both facts in one situation does not automatically turn rejected into an equivalent translation.

The check of ambiguity is limited to the read examples. No explicitly wrong chosen translation was established in them. Variants of gender, aspect, word order and natural synonyms should be distinguished from role/scope errors; the existing ENRU rubric allows this. The comparative difficulty of rejected for the actual Student was not measured: grammatical plausibility for a reader does not mean a close probability for the model.

## D-04. The training laws occur in the exam; the answers do not express a coherent statement

### C#: the existing oracle and three own answers

[semantic-validation.json](../../../.kiro/xiigen-slices/work/results/RP01-simulation-exact-review-and-heldout-20261015/semantic-validation.json) was read and the saved [oracle-results.jsonl](../../../.kiro/xiigen-slices/work/results/RP01-simulation-exact-review-and-heldout-20261015/oracle-results.jsonl) was parsed, SHA `32fe91b717476a74962ef1c3ce9d1883d6c22a612f8d3930476e6ace542803f2`: **526 rows, 526 expectedMatch=true, 526 rejectIsWrong=true, exceptions=0**. These are 500 TRAIN + 1 excluded calibration + 25 heldout. [Oracle.cs](../../../.kiro/xiigen-slices/work/results/RP01-simulation-exact-review-and-heldout-20261015/Oracle.cs):9–14 really captures the stdout of the execution of an Action, compares it with expected/rejected and records the result. `oracle-runtime.log` ends with the saved `total=526, failures=0, studentCalls=0`.

This supports the correctness **of the observed output of the programs**, and not every wording of an explanation or the trainability of the neural model. `Oracle.csproj` uses C#12/net9.0, the prompt says .NET8. A successful attestation of exactly .NET8 was not presented. The old metadata `csharp_runtime_verified=false` in the JSONL does not cancel the separate sidecar; new runs of the oracle were not performed here.

[free3.private.jsonl](../../../.kiro/xiigen-slices/work/results/RP01-simulation-exact-review-and-heldout-20261015/free3.private.jsonl), SHA `e74640c615eef8ae661d7f9141d0bc05ecd63304dc3937fc4dc3592eba30c158`:

| Line / case | Link with TRAIN | What the own answer has to state |
|---|---|---|
| 1 / near-004 | f04, the same law; `-103/6` instead of TRAIN `-8/3` and other substitutions | −17 and truncation toward zero |
| 2 / near-012 | f12, the same program and false branch; x=31 outside the shown x=3…22 | 31, the right increment is not executed |
| 3 / near-022 | f22, the same alias; other initial/new values | 47 and a common array |

All six saved `generation-0000…0002.json` in the [C0 run](../../../training-artifacts/experiments/code-documentation-simulation/simulation-csharp-c0-free3-20261015-01/intent.json) and the [C50 run](../../../training-artifacts/experiments/code-documentation-simulation/simulation-csharp-t-free3-20261015-01/intent.json) were read. Each contains 48 generated tokens and `LENGTH_LIMIT`. The texts are incoherent Latin/code fragments and U+FFFD/control characters; for example near-004 starts with `\uFFFD\uFFFD function`, near-012 with `pinetublicin`, near-022 with ` exis}`. The paired texts are identical. These are not neat answers with one confused law. The [closed rubric](../../../.kiro/xiigen-slices/work/results/RP01-simulation-exact-review-and-heldout-20261015/closed-rubric.private.json), field `grading`, accepts paraphrases, requires the correct output and the law; it does not require the exact chosen text. Consequently, the found 0/3 are not explained by a strict exact-string comparison.

### ENRU: combinations of familiar distinctions, and not four completely new laws

[panel-free4.jsonl](../../../.kiro/xiigen-slices/work/results/RP01-enru500-independent-panel-20261016/panel-free4.jsonl), SHA `e5f7a31f28cad6d0dd2de31843bb1efa55d06f57cf881cce84d9418f288861a8`:

| Line / case | Checked combination | Primary close TRAIN anchors |
|---|---|---|
| 1 / enru-e01 | Neither guest + ticket + after lunch | `enru-0018`:111, neither Anna nor brother + ticket; `0019`:498, neither of two lamps; temporal order `0133`:42 |
| 2 / enru-e02 | Mira gave Oleg the key; it was Oleg who returned it | `enru-0032`:489, father lent son bicycle; `0065`:352, the second participant in the second phrase; this is not the same lexical instance |
| 3 / enru-e03 | The cup is lighter than the lid, but heavier than the spoon | `enru-0203`:17 shows the direction of one comparison; in this free case two relations are needed at once |
| 4 / enru-e04 | The parcel is on the mat; only the mat is wet | `enru-0317`:198, bag/chair/books/wet; `0363`:200 and `0368`:48, scope only |

The search over the source rows also found two-phrase TRAIN examples `enru-0062`:426, `0064`:230, `0316`:167. Therefore the hypothesis “TRAIN consists exclusively of single sentences, the exam introduces a reference between sentences for the first time” **does not correspond to these sources**. But separate new combinations, names, words and relations really make the task harder. We do not declare the full semantic equivalence of TRAIN and heldout proven.

Eight own texts from `generation.trace.generation` in the [C50 ENRU run](../../../training-artifacts/experiments/code-documentation-simulation/simulation-enru-C0-free4-20261016-01/intent.json) and the [C100 run](../../../training-artifacts/experiments/code-documentation-simulation/simulation-enru-T-free4-20261016-01/intent.json), files `generation-0000…0003.json`, were read. All reached 128 tokens/`LENGTH_LIMIT`, but do not contain an understandable Russian translation. e01 starts with ` public>`, e02 with `ppZ`, e03 — `ig` with U+FFFD, e04 with ` Read d res`. e01/e02/e03 has an identical saved text; e04 changes later in the sequence and remains unfit. This is additional counter-evidence to the general claim “an update never changes the free text at all”; a useful quality does not follow from the change.

The [rubric](../../../.kiro/xiigen-slices/work/results/RP01-enru500-independent-panel-20261016/rubric.private.json) contains 3/3/2/3 semantic points for e01…e04, allows synonyms, word order, a natural aspect and a gender not set by the source. The [saved grades](../../../.kiro/xiigen-slices/work/results/RP01-enru-blind-output-20261016/grading/grades.json) evaluate the eight answers as invalid because of the absence of an understandable Russian proposition. A concrete error of negation or of roles must not be derived from an incoherent text; the grade states this separately. There is no new evaluating model call here.

**The change of the goal of the evaluation between the stages.** The C# [frozen-protocol.json](../../../.kiro/xiigen-slices/work/results/RP01-simulation-exact-review-and-heldout-20261015/frozen-protocol.json), `primaryMetric`, names the 25-case normalized preference margin the main one, and free3 a separate check. The ENRU [protocol.public.json](../../../.kiro/xiigen-slices/work/results/RP01-enru500-independent-panel-20261016/protocol.public.json), `outcomes.primary`, puts the four semantic clause fractions first, preference20 is secondary. Both limit the conclusions in advance; these are different goals of the report, not automatically contradicting verdicts. The formulas of the DPO/reference margin, the candidate preference and the free answer are analyzed in [12](12-student-update-to-generation-path.md).

**Conclusion and future control.** An error of a pair or a new domain law is not established as the cause of all seven failures. On the saved panel a coherent statement is absent even before the evaluation of a subtle law. To distinguish “a familiar answer is not mastered” and “the law does not transfer”, a future small control must keep one checkpoint/decoder and put side by side the exact TRAIN prompt and one existing heldout substitution of the same family; the report is separate for the memorized answer and transfer. An own correct answer on TRAIN is useful training even with zero transfer. Unreadable answers on both inputs do not confirm the hypothesis exclusively about the OOD composition. Now these additional calls are not performed; D-01 gives a narrower first contrast on the beginning of the phrase.

## D-05. The old successful memory consumer got explicit correspondences of phrases, the current neural consumer gets another training signal

The commit `27aee6b44ffbd32cc2f2b53549f12e7e933247ff`, [product-prompt-b001-all-directions-train-ready.jsonl](../../../27.TranslationDomain/TrainingData/product-prompt-b001-all-directions-train-ready.jsonl):6,7,16, was read directly. For example `product-b001-006` contains the source `Just launched my first MVP! Feeling pumped 🚀`, chosen «Только что запустила свой первый MVP! Очень заряжена 🚀» (“Just launched my first MVP! Feeling pumped 🚀”), and the field rejected holds **annotations** `[PHRASE: Just launched => Только что запустила]`, `[PHRASE: Feeling pumped => Очень заряжена 🚀]` plus the type of error. This is not an independent wrongly translated sentence intended for a likelihood comparison.

Actual historical chain at the same SHA:

- `TranslationStructuredBatchBuilder.cs:86–97` extracts `BuildPhraseMappings(pair.Rejected)`;
- `:271–283` parses explicit source→target mappings;
- `TranslationTrainedUnits.cs:285–318` reads the chosen ExecutorOutput, adds it to KNN under signatures and records word/phrase maps through `AddPhraseMapping`;
- the [training guide](../TRANSLATION-DOMAIN-TRAINING-GUIDE-v1.md):534–567 keeps the result 16 train rows → 48 Unit examples → product/exact accuracy 1.0 on 16 requests, bootstrap rate 0, and directly links this with `[PHRASE]` training.

This is positive historical evidence of a subject trainable memory. The boundary of the proof: the saved guide/its data example and the code were read, a new process was not run; a separate raw stdout with an executable SHA was not found in this section. The composition of the check and the 16/16 match of TRAIN/check input+chosen found by the parent are already documented in detail in [13](13-domain-context-and-dpo-subunits.md). This limits the **unseen claim**, and does not cancel the acquisition and application of the memory through the real consumer.

Now the simulation reader [Experiment.cs](../../../14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs):65,114–124 keeps prompt/chosen/rejected as texts; the metadata family, the C# law and the expected stdout do not become trained sub-units or word alignments. For C# the law is still present in the chosen sentence: saying that the information about the law disappeared entirely is wrong. But the old explicit phrase mappings and the current relative goal of LoRA are **a different form of supervision and another mutable state**. A good training of the first does not guarantee the free generation of the second. The chosen old example is not declared the sought only donor “matrix→kNN”.

**A conditional future contrast, without a run:** one translation Executor, the same old source/chosen and identical KNN/word material; change only the presence of `PhraseMappings` in the prepared chosen ExecutorOutput. Check the full familiar sources separately from the short trained fragments that are absent among the full source keys, for example `Feeling pumped` and `Let's connect`. Save the actual tier/neighbor/map hit, the correctness of the text and the state after save/load. The exact memory can hide the effect on a full source, therefore only an exact reproduction of the full 16 rows will not distinguish the hypothesis. If both variants use the useful fragments equally, the assumption about the need for exactly this explicit markup is weakened. A comparison of raw DPO with a memory run without such holding of the factors is not a causal control.

## The coverage of reading and the next primary leads

The first encountered representatives of all 25 C# and all 20 ENRU metadata categories were read in substance; separately all 60 C# prompts f12/f13/f19, 50 ENRU pairs word_senses/quantifier_scope and the found rows close to the four exam cases. All 25 C# heldout pairs, all 7 free prompts and 14 saved generated texts of the two stages were read. All 1000 TRAIN rows were parsed as JSON for the chosen string properties; **there was no full manual semantic revision of every row**. The large nested route/rubric JSON were read by selected fields; their full graph was not audited. The oracle was checked by the saved data, not by a new run. New tests/builds/inference/training/tokenizer calls: zero.

The SHA of the current corpora are recorded above. The history of appearance: the C# corpus is visible in `58d12ecfe7af05e3221f984bf6c4c67d82fe3b96` (15 October); ENRU in `a338cea10660871967568c8b3bf6ced1d2857709` (16 October). This is a targeted git log that was read; not all changes of both commits were examined. The origin of the new data is simulation.

The next bounded sources: (1) the saved exact material/token-prefix receipts, if they contain the IDs themselves and not only the lengths, to refine D-01 without a new tokenizer call; (2) the original assembly and manual edits of ENRU500, to understand why another semantic feature was changed in word_senses; (3) historical neural checkpoints with actually changed weights and own generation on trained/new inputs. The parent researches E25/E26 separately; this section does not repeat them. The existing preference20 per-case score files can separate more precisely the change of the sum, the mean and the length, but new answers or a recomputation on the model are not permitted for this.

This is a bounded packet about the data/the goal/the exam. The general search continues; not a single future contrast was executed here. Only this Markdown was changed.
