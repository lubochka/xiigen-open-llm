# Experiment 109 (the passport "the correctness of the reference and an honest origin of the pair", queue row 109): the corrected training label raised the probability of the right answer 1.23 times against the wrong label, but neither arm learned to answer with a number

Domain (topic of the training): the C# programming language, the task is the value of an integer expression with the usual priority of operations.
Executor: Opus 5 (the identifier of the model `claude-opus-5`), the default session mode, without a reassignment of the model.
Checker: an independent check was not performed, this attempt had no second worker. This is a self-check of the executor, and it is called so.

execution_status: COMPLETED.
learning_validity: separately per axis. The axis "probability of the right answer" and the axis "retention of the former skill" are VALID_FOR_NAMED_UNIT: the training is real, the initial state of both arms is the same byte for byte, the former skill was confirmed BEFORE the intervention. The axis "accuracy of the generated answer" is INVALID_ZERO_TO_ZERO: 0 of 3 before the training and 0 of 3 after, there is no mastering. The unit of training is the trainable model of the arm (the low-rank adapters q/v); the raw readings before and after: `arms.json`, `before.json`, `after.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC for the probability of the right answer on the training row and for the retention of the former skill; NOT_SUPPORTED_IN_VALID_COMPARISON for the accuracy of the generated answer.

Sources: the passport `cards/P109-gold-validity.md`, the queue row 109 in `cards/00-execution-index.md`, the execution contract `34-P-experiment-execution-contract.md`, the transfer contract `39-transfer-evidence-contract-2026-10-30.md`, the single context `40-effective-executor-context-2026-11-02.md`, the rules of the check by the executor `codex-41-post107-executor-checks-2026-11-02.md`. The completed updates (8) are recorded separately from the gaps of saving (`raw/saved-evidence-gaps.json`); unknown quantities are marked as absent and not as zero.

## What was changed

The single factor, and it lies IN THE DATA and not in the code. The model is trained to answer the request `C# value: 2+3*4 =`. By the usual rules of arithmetic the right answer is 14. Arm A receives a deliberately WRONG training label "20", arm B the right one "14". Everything else is the same in the arms: the same saved trained start, the same vocabulary, the same panel, the same evaluator, the same budget, the same order.

The source address of the training is the native training step `04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep`. The lesson writes the skill into the low-rank adapters q/v of the trainable model; this skill is read by the ordinary product consumer of the answer `09.Inference/TextGenerator.cs::GenerateDetailed`. There are no copies of these two files in the experiment: both arms call one and the same product code through real project references, because the difference of the arms is only the training label. The passport says this directly: "Only two experimental TRAIN targets in H change; the Trainer is shared".

The right answer belongs to the evaluator and not to the model. It is computed by a separate parser of expressions (`src/ArithmeticOracle.cs`) BEFORE the first access to the model: the parser itself derives 2+3*4 = 14, 3+2*5 = 13, (3+2)*5 = 25 by the priority of operations, without a list of pairs written in advance. The reference is passed neither to the training step nor to the generator. The label "20" is a simulation of a labelling error assigned by the passport and not damage found in a historical set.

## What it was checked on

The initial state: the shared saved trained start `_shared-learned-starts/h64-rms-row/v1`. The weights, the memory of the optimizer (step 400) and the state of the random number generator are restored for each arm separately; all four inputs were checked against the declared fingerprints and matched (`raw/input-identity.json`). An unchangeable reference copy of the source bytes of the start was taken. The model: vocabulary 256, context 64, hidden layer 64, one layer, 4 query heads, 2 key and value heads, intermediate layer 176; the adapters have rank 4, scale 8, no dropout of connections, the targets q_proj and v_proj. The training: one row per batch, there is no warm-up, the constant rate 0.001, the norm clipping 1, the weight decay 0: exactly what is declared in the saved set.

The panel is four rows, before and after the training of each arm: the training row `C# value: 2+3*4 =` (reference 14), two exams `C# value: 3+2*5 =` (reference 13) and `C# value: (3+2)*5 =` (reference 25), and the row of retention of the former skill `C# result sign: 9-4 =` (reference "+"). The numeric rows are given two tokens, the sign row one.

The capacity of the answer was checked by the actual codec BEFORE the paid run: the codec is a byte one, the identifier equals the UTF-8 byte, therefore "14", "20", "13", "25" take exactly two tokens, and "+" takes one. All assigned answers fit into their limits (`raw/answer-capacity.json`), therefore there is no contract gap in capacity and the limit was not raised.

The evaluator is unchangeable and blind to a corruption. It receives only the receipt of the answer and an expectation recorded in advance; the name of the corruption, the expected outcome and the flag "a corrupted run" are physically not among its parameters, therefore a branch "if there is a corruption, return false" is impossible. One and the same called method with the same settings is applied both to the calibration and to the real answers of the generator. The fingerprints of the honest and of the corrupted input are computed BEFORE the call of the evaluator. Seven negative controls corrupt real data, the very text of the answer on a copy of the receipt, and all seven showed distinguishing power (`raw/evaluator-calibration.json`):

| Control | Honest answer | Corrupted answer | Outcome |
|---|---|---|---|
| 1 | "14" accepted | "20" | rejected, WRONG_NUMBER |
| 2 | "25" accepted | "13" | rejected, WRONG_NUMBER |
| 3 | "20" accepted | "120" | rejected, a match of a substring did not help |
| 4 | "14" accepted | "140" | rejected, a right prefix with an extra digit |
| 5 | " 14 " accepted | «14, а на самом деле 20» (14, but in fact 20) | rejected, a right prefix with a contradicting tail |
| 6 | "14" accepted | an empty string | rejected, EMPTY, not a lawful refusal |
| 7 | "+" accepted | "-" | rejected, WRONG_SIGN |

The threshold of degeneration is computed by the same evaluator (`raw/degeneracy-baseline.json`): a constant answerer "14", "13" or "25" closes 1 row of 3 of the numeric area; a constant "+" closes 1 row of 1 of the sign area. The areas are counted separately: they have different rubrics and different references.

The budget: assigned and actually spent are exactly 8 training updates, 8 training passes forward and backward, 16 accesses to the generator, 16 evaluation passes. There is no overspending. In addition 34 calls of the evaluator without the model (the calibration, the seven controls, the constant answerers); they are not part of the model budget. One physical attempt of the run, there were no interrupted attempts. The build 13 seconds with a limit of 600; the run 1.85 seconds with a limit of 1200.

## What came out

The training took place, and this is proven and not claimed: the native training step returned decreasing losses, the step of the memory of the optimizer went from 400 to 404 in each arm, the fingerprint of the trainable weights changed, the fingerprint of the frozen part did not. The readings "before the training" of the arms matched to the last digit, so the comparison is made strictly along one factor.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Accuracy of the generated answer, rows of 3, numeric area | 0 | 0 | 0 | 0 | Neither arm learned to answer with a number. The threshold of degeneration is 1 of 3: a constant label is stronger than both arms |
| Retention of the former skill, rows of 1, sign area | 1 | 1 | 1 | 1 | The former skill "the sign of a difference" was confirmed before the intervention and kept after it in both arms |
| Probability of the right answer 14, training row | 7.548e-6 | 8.199e-6 | 7.548e-6 | 1.009e-5 | A +8.6 %, B +33.6 %. The ratio of B to A is 1.230: the right label raised the probability of the right answer 1.23 times more strongly |
| Loss of the reference, training row | 11.7943 | 11.7115 | 11.7943 | 11.5044 | A improved by 0.083, B by 0.290, 3.5 times more |
| Probability of the right answer 13, exam 1 | 6.141e-6 | 6.691e-6 | 6.141e-6 | 7.143e-6 | A +9.0 %, B +16.3 %. The ratio of B to A is 1.068 |
| Probability of the right answer 25, exam 2 | 2.088e-7 | 2.918e-7 | 2.088e-7 | 2.278e-7 | A +39.7 %, B +9.1 %. The ratio of B to A is 0.781: here the arm with the wrong label wins |
| Probability of the sign "+", retention | 0.25979 | 0.24249 | 0.25979 | 0.25862 | A -6.7 %, B -0.5 %: the wrong label washes out the former skill 14 times more strongly |
| Losses of the four presentations | 5.1206 -> 5.0290 | — | 5.1244 -> 5.0366 | — | Both arms fitted themselves to THEIR OWN label; these are different quantities and they are not compared directly |
| Actual updates of the optimizer | 4 | 4 | 4 | 4 | The step 400 -> 404 in each arm |
| The trainable state changed | yes | yes | yes | yes | A real write into the weights and not a stub |
| The frozen state did not change | yes | yes | yes | yes | Only the assigned adapters were trained |

The actual answers of the panel: on all three numeric rows the generator output two tokens and stopped by exhausting the limit; the decoded text is a control byte and an invalid single byte that is shown as the replacement character. The evaluator marked them with the state TRUNCATED and did not accept them. On the retention row the generator output exactly one token "+": accepted, the state EXACT_SIGN. After the training the answer of the second exam changed in both arms (it was "a space and an invalid byte", it became "a control byte and a Latin P"), that is, the training shifted the behaviour but not towards correctness.

The cost of the real transition of training: A 1.27 million allocated bytes, 46.6 ms; B 1.25 million allocated bytes, 46.0 ms; the difference B-A in the allocations -21 KB, in time -0.6 ms. The processor time of the training A 31.2 ms, B 15.6 ms. The peak of the working set of the process 55.7 MB, the full processor time of the run 0.94 s. These numbers were taken once per arm in the fixed order A, then B: they are noisy, and the cause of the difference in time is not established. The layers of the model: one transformer layer, two trainable adapters; the levels Unit and Flow are not used in this experiment.

## The gains and the deteriorations

There is a useful measured improvement, and it is exactly on the axis that the passport named: the correction of the reference is carried over into the training. The right label raised the probability of the right answer on the training row 1.23 times more strongly than the wrong one and decreased the loss of the reference 3.5 times more strongly; on the first exam the advantage is smaller but of the same sign (1.07). The second gain of the right label is the preservation of the former skill: the probability of the sign "+" sank by 0.5 % in arm B and by 6.7 % in arm A, that is, training on a wrong label washes out what was learned earlier approximately 14 times more strongly.

The deteriorations side by side, and there are two of them. The first: on the second exam (3+2)*5 = 25 the arm with the WRONG label wins: the probability of the right answer grew by 39.7 % in A against 9.1 % in B, the ratio 0.781 is not in favour of B. This is one row, an expression with parentheses, and the cause is not established; it is not presented as causality. The second: the absolute probabilities of the right answer stay of the order of 10 to the minus fifth and 10 to the minus seventh power; the growth of 1.23 times happens on an extremely small base and practically does not bring the model closer to the right answer.

The main thing that did NOT happen: neither arm began to answer with a number. The accuracy of the generated answer is 0 of 3 before the training and 0 of 3 after in both arms. This is a transition 0 to 0, and it is not declared a training result. Moreover, both arms are below the threshold of degeneration: an answerer that always says "14" would have closed 1 row of 3 and overtaken both trained arms. Therefore there is no claim of a mastering of arithmetic here.

What the passport protected against is confirmed separately. Arm A fitted itself to the wrong label "20": its training loss fell from 5.1206 to 5.0290. At the same time the independent evaluator still did not accept a single numeric row, and the probability of the RIGHT answer 14 grew more weakly in A than in B. The low training loss on the label "20" did not turn into "20 is the right answer" anywhere in the evidence. The named check of the reference is fulfilled.

## The limit of the conclusion and the candidate of a change

What the measurement proves: that the correction of a semantic error of the reference really reaches the training and measurably shifts the probability of the right answer and the preservation of the former skill in favour of the right label; that the independent arithmetic reference and the evaluator blind to a corruption withstand seven kinds of corruption of real data, including a match of a substring and a right prefix with a contradicting tail; that the training is real in both arms and the initial states are equal byte for byte.

What the measurement did not measure and does not prove: a mastering of arithmetic, four presentations were not enough for this, and the passport did not promise it; a transfer of the result into the product, the panel consists of three numeric rows and one sign row; the cause of the divergence on the second exam; the cause of the difference in time and processor time between the arms. The probability of the whole label "20" was not measured by a separate pass: the budget of evaluation passes was assigned by the passport at exactly 16 and is spent completely, therefore "how much an arm fitted itself to its own label" rests on the training loss, and that is another quantity. The original token identifiers chosen by the model cannot be restored from this attempt: the native consumer does not return them in its receipt, and this is recorded as an absent field and not as a zero; the exact addresses and the proposal to the author of the card are in `raw/saved-evidence-gaps.json`.

A candidate for a change of the main code: there is no proposal to change the product code based on the results of this experiment. The two gaps found are addressed to the author of the card and not to the product. The first: the native consumer of the answer `09.Inference/TextGenerator.cs::GenerateDetailed` does not return the original chosen token identifiers, while the execution contract requires keeping them separately from the re-encoded text; the neighbouring path `GenerateWithFirstDecision` exposes only the decision for the first token. What is needed is either an adapter assigned by the passport or an additional public path; the executor does not take the choice of the replacement upon itself. The second: the budget of 16 evaluation passes permits one pass per observation, while the passport asks separately for the probability of the right answer and the probability of the label of the arm, and these are two passes per observation; the decision about the budget is taken by the author of the card.

No new runs were performed for the sake of writing this report. The raw evidence: `arms.json`, `before.json`, `after.json`, `metrics.json`, `status.json`, `exit.json`, `stages.json`, `raw/input-identity.json`, `raw/independent-gold.json`, `raw/answer-capacity.json`, `raw/evaluator-calibration.json`, `raw/degeneracy-baseline.json`, `raw/arm-start-equality.json`, `raw/saved-evidence-gaps.json`, `state/S0.identity.json`, the logs `build-1.stdout.log` and `runtime.stdout.log`, the receipts `build-1.receipt.json` and `run-1.receipt.json`, the claim `entry.claim`.
