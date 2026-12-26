# P122-PRIMARY-01: the digits and the operation sign from the lesson reach the update of the weights, but only as a quantity and not as a meaning

Domain: the symbolic notation of formulas, the sign of the result of an integer difference written with digits and an operation sign (the check profile D14 of this same card). Executor: Opus 5 (the exact name of the model is `claude-opus-5`), the default mode of the current session, without a reassignment.
Checker: the check was not performed. An independent checker was not launched for this experiment; a self-check is not independence, and it is named as such.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is the overlays q/v of the trainable policy H64 (4 trainable arrays with 12 frozen ones). The raw before/after: the fingerprint of the weights `afe35449337930f9…` in both arms before the update; after the update the fingerprints of the two arms differ from each other, the physical shift of the weights is 1.0793984990888959e-4 in arm A and 1.0862732874249646e-4 in arm B. The frozen reference is unchanged byte for byte in both arms.
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON for the literal hypothesis of the passport "the training consumer distinguishes Unicode roots". The comparison is valid, and the answer is negative: the known consumer of the training vector distinguishes only the NUMBER of occupied places and not which roots occupied them. Separately and in the same valid comparison two confirmed indicators are measured: the preservation of the critical distinctions of the input grew from 1 of 10 to 10 of 10, and the preserved distinction really reached a real update of the weights.
Sources: the passport is card P122, the section P122-PRIMARY-01 (`docs/plans/replanning-possible-diffs/experimets/cards/P122-root-channel-unicode-digits-operators.md`; the fingerprint of the content of the card at the start of the run `1C2C993901B6B9EFA5D0353C000A45E71F8F24431FE8BCA939F8513D665884DC`, 599 lines, 142,746 bytes, the working tree of the card is clean at the start, the head of the tree `809d2317dc583cc9170d84fcf349b10e1eedc2c7`). The raw data: `before.json`, `arms.json`, `after.json`, `pure-controls.json`, `metrics.json`, `evidence-self-check.json`, `exit.json`, the logs `build-preflight.*`, `run.*`, the states `state/` and `state-after/`. Completed updates are 2 of 2 assigned; there were no errors of saving; what was not measured is named with words and not with a zero.

## What was changed

The single factor: the extraction of roots from the text of the lesson. The source address is `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:104-134`, the method `NormalizeRoots`.

Arm A is today's product behaviour: the text is converted to lower case and split by the pattern `[^a-z]+`, pieces shorter than two letters are discarded. Everything that is not a Latin letter disappears.

Arm B is the repair assigned by the card: the text is read in order once; a connected sequence of letters, diacritic marks and digits of any script gives one root, and every operation sign (`+ - * / % = < > ! & | ^ ~`) gives a separate root; spaces and other punctuation stay separators. Everything that goes after the parsing, the replacement of synonyms, the list of stop words, the truncation of endings, stayed the product's own and unchanged in arm B.

Where the lesson writes the skill and who reads it: the roots of both arms are assembled into a training vector by the PRODUCT builder (`TrainingVectorBuilder.cs:77 BuildVector`), the vector goes into the product preference batch and is read by the trainer in `11.DPO/DpoTrainer.cs:1031`; it is read by the function `VectorSignal` (`11.DPO/DpoTrainer.cs:1359-1366`), and that takes exactly one number from the vector: how many places of the vector are occupied. This number multiplies the contribution of the pair to the loss, and after that the ordinary weight optimizer works (`DpoTrainer.cs:898 StepVector`). The ordinary answerer is the product text generator (`09.Inference/TextGenerator.cs:139 GenerateDetailed`).

One clarification inside the factor, which I named myself. The rule "pieces shorter than two characters are discarded" is what, together with the cut by `a–z`, destroys a single digit and a single operation sign. In arm B I left this rule for purely letter pieces and exempted the digits and the operation signs from it. Had I kept the rule for them too, the repair would not have changed anything on the assigned lesson, and the experiment would have shown an invented absence of a difference instead of a measurement. Had I removed it altogether, the treatment of one-letter words would have changed too, that is, a second factor would have appeared. The variant "remove it altogether" was computed separately, without training: it would have added a seventh root "c" from "C#" and a tenth occupied place (the block `teaching_vector_arm_b_variant_no_min_length` in `before.json`).

The copy of the measuring instrument is compared with the product: on 12 inputs the product `NormalizeRoots` and my copy gave the same lists of roots byte for byte, divergences 0 (the block `extractor_parity` in `before.json`).

## What it was checked on

The lesson (TRAIN) is exactly one, from the bytes of the donor file: `C# result sign: 9-4 =`, the preferred answer `+`, the rejected one `-`, without a line feed. The exam (EXAM) is `C# result sign: 8-3 =`, the reference `+`. The check panel consists of these two rows, one and the same before and after in both arms.

The initial state: the saved trained start `_shared-learned-starts/h64-rms-row/v1`, the fingerprint of the weights matched the one declared by the passport (`8721dd57…`); the passport of this card does not declare the other five inputs of the donor set by fingerprints, therefore they were checked for identity with the same set against the values observed by experiment 121, and all five matched. The model V256/C64/H64/L1/Q4/KV2/FF176, the overlays q/v of rank 4, the step of the optimizer 400, the donor state of randomness. The vocabulary is identical to the UTF-8 bytes, this was checked on Hebrew and Russian too. Both arms started from one state: the fingerprints of the policies and of the references matched before the update.

The common dictionary of the roots is pinned in advance, as the card requires: the union of the roots of the two arms over the training row only, 6 records with a limit of 32, one and the same order of the places for both arms (the block `axis_manifest`). The numbers of the tokens of the pair, the mask of the answer and the reference are the same in both arms: only the training vector differs.

The budget: planned are 0 warm-ups, 1 preference update per arm (2 in total), 2 presentations of the pair, 8 accesses to the answerer (2 arms × 2 rows of the panel × before and after). In fact exactly the same was performed: updates 2, presentations 2, accesses to the answerer 8, rights to change the weights taken 4, accesses to the model in the checks without the model 0. Nothing was performed beyond the budget. A separate evaluation of the logits is not assigned by the passport and was not performed at all, therefore the evaluation passes are 0. The preference coefficient 0.1 is pinned in the product as a private constant (`11.DPO/DpoTrainer.cs:334`): the host of the experiment cannot read it at run time, therefore it was checked against the source text and not measured; this is named as a counter that was not read and not as something measured.

The threshold of degeneration of the panel is named directly: both references are `+`, therefore a constant answerer that always answers `+` takes 2 of 2. So the correctness of this panel cannot prove training in principle, and below it is not called an improvement.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Roots from the lesson, pcs | 2 | 2 | 6 | 6 | `result, sign` against `result, sign, 9, -, 4, =`: both digits and the subtraction sign arrived |
| Significant characters of the lesson lost, pcs | 5 | 5 | 1 | 1 | `c, #, 9, -, 4, =` were lost (five distinct significant ones); one letter `c` stayed lost |
| Occupied places of the training vector, pcs | 5 | 5 | 9 | 9 | there are 4 more places |
| The signal read by the trainer | 1.0833334 | 1.0833334 | 1.1500000 | 1.1500000 | +0.0666666, that is, +6.15 % |
| The loss at the step (scaled) | — | 0.75090945 | — | 0.79711926 | the ratio 1.061538, exactly the ratio of the signals |
| The loss before the scaling | — | 0.6931472 | — | 0.6931472 | matched byte for byte: the pair really is one and the same |
| The preference difference at the step | — | 0 | — | 0 | exactly zero in both arms: the policy and the reference match at the first step |
| The shift of the trainable weights, the length of the vector of the difference | 0 | 1.0793984990888959e-4 | 0 | 1.0862732874249646e-4 | +6.874788e-7, that is, +0.637 % |
| The fingerprint of the weights after the update | — | its own | — | its own | the fingerprints of the two arms are different: the distinction of the roots reached the weights |
| The fingerprint of the frozen reference | did not change | did not change | did not change | did not change | the update touched only the policy |
| Right rows of the panel, of 2 | 1 | 1 | 1 | 1 | did not change anywhere; the threshold of degeneration is 2 of 2 |
| The answer on the lesson / on the exam | `+` / `-` | `+` / `-` | `+` / `-` | `+` / `-` | not one visible answer changed |
| Critical distinctions of the input preserved, of 10 | 1 | 1 | 10 | 10 | the main subject indicator |
| Collisions (two inputs gave one list of roots), of 10 | 9 | 9 | 0 | 0 | nine collisions disappeared |
| Inputs without a loss of significant characters, of 10 | 0 | 0 | 9 | 9 | the tenth loses the single letter `C` |
| Places for roots occupied of 32, pcs | 2 | 2 | 6 | 6 | the occupancy 6.25 % against 18.75 % |

The cost of the real transition of training: A is 120.7 ms by the wall clock and 11,990,400 bytes allocated; B is 97.7 ms and 11,886,376 bytes; B − A = −23.0 ms and −104,024 bytes. Causality is NOT established here and B is not called faster: arm A was executed first and paid for the initial compilation, there was no separate control of the order of the launch in the budget. This is an observation with a fixed order and not a measured speedup.

The time, the CPU, the allocated bytes, the retained heap and the peak of the process over the whole run are recorded in `exit.json`. The layers of the model: 1 in total; trainable arrays 4, frozen ones 12. The levels of Unit/Flow were not changed: the experiment works at the level of the builder of vectors, the preference trainer and the ordinary answerer, without the wrappers Unit/Flow.

The actual answers of the panel and the references in full: on the lesson `C# result sign: 9-4 =` the reference is `+`, the answer is `+`, before and after, in both arms. On the exam `C# result sign: 8-3 =` the reference is `+`, the answer is `-`, before and after, in both arms.

The table of the critical distinctions in full (the inputs are taken from this same card's own check profiles, the fields "Input/gold"; the model was not called even once in this table):

| Profile | Two inputs | Arm A: roots on the left and on the right | A distinguished | Arm B: roots on the left and on the right | B distinguished |
|---|---|---|:---:|---|:---:|
| D14 formulas | `2+3` / `2*3` | empty / empty | no | `2 + 3` / `2 * 3` | yes |
| D02 C# boundaries | `x1 < 10` / `x1 <= 10` | empty / empty | no | `x1 < 10` / `x1 < = 10` | yes |
| D03 SQL boundaries | `amount >= 10` / `amount > 10` | `amount` / `amount` | no | `amount > = 10` / `amount > 10` | yes |
| D01 parameters | `x1` / `x2` | empty / empty | no | `x1` / `x2` | yes |
| D13 coordinates | `x10` / `x20` | empty / empty | no | `x10` / `x20` | yes |
| D09 thresholds | `порог 20 C` / `порог 30 C` (the Russian word for "threshold") | empty / empty | no | `порог 20` / `порог 30` | yes |
| D05 negation | `не пусто` / `пусто` (Russian "not empty" / "empty") | empty / empty | no | `не пусто` / `пусто` | yes |
| D06 number | `кот` / `коты` (Russian "cat" / "cats") | empty / empty | no | `кот` / `коты` | yes |
| D11a Hebrew | `לא` / `כן` | empty / empty | no | `לא` / `כן` | yes |
| D12a diacritic mark | `niño` / `nino` | `ni` / `nino` | yes | `niño` / `nino` | yes |

The only distinction in arm A is accidental and comes with damage: from `niño` it leaves `ni`, having discarded the letter with the diacritic mark and the `o` that follows it; the distinction is preserved because the word is mutilated and not because the arm understood it.

The controls and the edges:

- An honest control in Latin script: the input `result sign`, in which there is nothing to lose. The two arms gave one and the same list of roots and byte for byte one and the same vector. So the factor touches exactly digits, operation signs and a script outside Latin, and nothing more.
- The limit of the consumer, checked directly without the model: two DIFFERENT vectors with the same number of occupied places (5 and 5) gave byte for byte one and the same signal 1.0833334. This is the direct ban of the card in action: the same number of occupied places with different roots is not an improvement.
- A corruption of the origin: in a copy of the receipt of arm B the saved digit root `9` (place 29) is deleted with the declared list of roots and the declared fingerprint unchanged. The unchanged checker recomputed the vector from the raw bytes and detected the break. Accesses to the model 0.
- The edge "empty text": both arms gave an empty list of roots, but the vector is not empty even so: 2 places are occupied, because the place of the subject area and the last place of the vector are always set. So the signal never falls to the minimum from an absence of roots alone.
- The edge "diacritic mark": arm B keeps both the composed form `niño` (4 characters, `U+00F1`) and the decomposed form of the same word (5 characters, `U+006E U+0303`) but does NOT bring them to one form. To the eye it is one and the same word, while in the dictionary of roots they are two different keys, because the comparison in the product is byte by byte. The card did not assign bringing to one form separately, therefore this is not a deviation from the recipe, but the price is named: words that look the same can occupy two different places.
- The edge "many roots": an input of 40 roots with a common dictionary of 6 records added 0 occupied places: roots outside the training dictionary pinned in advance do not get into the vector at all. The limit of 32 places is NOT checked by this and is not declared checked: the card itself refers the question of the limit 32 to another experiment.

The evidence was reread after the writing: all 25 mandatory blocks in four files are nonempty, both blocks of fingerprints contain fields and not an empty object; empty or absent blocks 0 (`evidence-self-check.json`). This is a direct check against the past error, when the blocks of fingerprints were saved as `{}`.

## The gains and the deteriorations

The gain in the preservation of the subject distinctions, measured: the preservation of the critical distinctions of the input grew from 1 of 10 to 10 of 10, the collisions fell from 9 to 0, the inputs without a loss of significant characters became 9 of 10 instead of 0 of 10. On the training lesson itself the number of lost distinct significant characters fell from 5 to 1. This is a success on the indicator "preservation of the information at the input of the training" and by the subject topic of the symbolic notation of formulas.

The gain in the reachability of the training, measured: the preserved distinction really reached a real update of the weights. The signal that the trainer reads grew by 6.15 %, the scaled loss by exactly the same, and the fingerprints of the weights of the two arms after the update are different.

The deteriorations and the price, right next to the gains:

- The training step on the same lesson became larger: the shift of the weights +0.637 %. A larger step by itself is not an improvement, and in training on many pairs it changes their relative contribution.
- The occupancy of the places for roots grew from 2 to 6 of 32, that is, from 6.25 % to 18.75 %. On long texts this raises the pressure on the limit of 32 places and the risk that a part of the roots will not get into the vector at all (as the edge "many roots" showed).
- The subject accuracy did not grow: 1 of 2 before and after, in both arms, with the threshold of degeneration 2 of 2. Not one visible answer changed. An improvement of the quality of the answer was not measured on this panel and is not claimed.
- Arm B still loses single letters: `c` from `C#` in the lesson and `C` from `порог 20 C` in the table of distinctions. This is a direct consequence of the kept rule of the minimum length for letter pieces.
- The composed and the decomposed form of one letter become two different roots in arm B.
- The effect of the scale is almost completely eaten up by the weight optimizer: the loss grew by 6.15 %, while the actual shift of the weights only by 0.637 %, that is, approximately ten times less. This is expected for AdamW, which normalizes the step by the second moment, but it means that the benefit of the preserved roots reaches the weights in a strongly weakened form.

An expectation is not called a result: the preference difference at the step is exactly 0 in both arms, because the policy and the reference match at the first step; no "the preference improved" was measured here.

## The limit of the conclusion and the candidate of a change

What the measurement proves. The product extraction of roots destroys digits, operation signs and every script outside Latin before the lesson gets to the trainer: on nine of the card's own ten contrast pairs two different inputs give one and the same list of roots. Keeping these characters removes all nine collisions and reaches a real update of the weights.

What the measurement does NOT prove. The literal hypothesis of the passport was not confirmed: the training consumer does NOT distinguish Unicode roots. It reads one number from the vector, how many places are occupied, and the same signal comes out for any other set of roots of the same size; this is shown by a direct control without the model. Therefore an understanding of operators, an understanding of a script outside Latin and a distinction of WHICH roots are kept are not proven by this experiment. The quality of the answer is not proven either: a panel of two rows with the same reference is degenerate, and not one answer changed. I do not call noise, the order of the launch and the initial compilation the cause of the difference in time and memory: there was no control for this.

A separate finding about the product, not about the experiment. The permission to change the weights cannot be issued from outside: the interface of the issuer and the issue itself are internal (`11.DPO/DpoMutationAdmissionCapability.cs`), the trainer takes the permission inside `StepVector` (`11.DPO/DpoTrainer.cs:997`), and the list of its own assemblies `11.DPO/DPO.csproj:19-27` opens the internal members to exactly three names: `ContinuousLearning`, `CapabilityTraining` and the test project. I did not weaken the product barrier: the host of the experiment declared the assembly name `ContinuousLearning` from this very list, therefore the product checks of the recipient of the update, of the snapshot of the admitted set and of the exact material of the pair ran unweakened, and only the source of the permission was replaced. The project of the host is not part of the solution `LlmFromScratch.sln` (checked before the files were created), and the product project `14.ContinuousLearning` is not connected to it, therefore there is no collision of assembly names. The same finding is already recorded by experiment 121; here it is confirmed by a second independent case.

The candidates for a change, for the decision of Luba: two independent ones, in the order of importance.

The first, the main one, and it is NOT in the builder of vectors. Correcting `NormalizeRoots` alone is pointless while the only consumer of the training vector reads only a quantity from it: the preserved digits and operators will reach the training as +6.15 % of the scale and nothing more. The exact address is `11.DPO/DpoTrainer.cs:1359-1366`, the method `VectorSignal`. The proposed change: either honestly rename it and the field `DpoVectorBatch.TeachingVector` so that the name does not promise a meaning that is not there (today the name "training vector" is read as "a vector of meaning" and is used as one scalar of density), or add a consumer that really reads the identities and the places of the roots, and then return the whole vector to it. The choice between these two ways is a product decision of the owner and not a technical one: the first way describes today's behaviour more honestly, the second changes it.

The second, independent one. If the first way is chosen, the repair of the extraction of roots itself becomes meaningful: `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs:106`: replace `Regex.Split(..., "[^a-z]+")` by a sequential parsing that keeps connected sequences of letters/diacritic marks/digits and gives every operation sign as a separate root, with the rule of the minimum length only for purely letter pieces (line 108). The exact form of the proposed parsing is the method `RootExtractor.PreserveUnicodeDigitsOperators` in `Program.cs` of this experiment. Two items that the experiment found itself are to be added to the transfer: bring the diacritic marks to one form, otherwise words that look the same occupy two different places; and reconsider the rule of the minimum length for letters, otherwise single letters such as `C` in `C#` are lost as before. With the digits and operators kept the limit of 32 places is exhausted three times faster, therefore its sufficiency is a separate question that this card itself refers to another experiment.

A transfer into the main code was not attempted and is not permitted by this experiment: it is the decision of the owner. No new launches were made for the sake of writing the report.
