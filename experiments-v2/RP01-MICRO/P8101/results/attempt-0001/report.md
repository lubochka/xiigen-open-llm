# P81-PRIMARY-01: the sign of the preference depends on the request but remains wrong on the second lesson

The domain: documentation, an explanation of the behaviour of an expression in C# through the sign of the result of an integer difference.
The executor: Opus 5 (`claude-opus-5`), the default model of the session, without an override of the model and of the effort.
The checker: was not performed (no independent checker was involved as another worker).
execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**; the unit of the training is the neural adapters q/v of the model H64 from the common trained start (the family `h64-rms-row`, the version `v1`); the raw readings before and after: `before.json`, `after.json`, `arms.json`, `metrics.json`, the state `S1.weights.bin` / `S1.optimizer.bin` / `S1.rng.json`.
hypothesis_status: **NOT_SUPPORTED_IN_VALID_COMPARISON**: the comparison is a fit one, but the main condition of the passport (both signs right) is not fulfilled.
The sources: the passport P81-PRIMARY-01 in the card `docs/plans/replanning-possible-diffs/experimets/cards/P81-input-conditioning.md` (lines 5–29); the training recipe H64-RD from the program of the diagnostic training programs (line 29 of the file `36-diagnostic-learning-programmes.md`); the raw readings in this same folder; the command is `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8101/Run-Experiment.ps1"`, the exit code 0.
The completed updates (4) are recorded separately from the errors of saving (there were none); there are no unknown counters; there are no arms that were not performed.

## What was changed

The quantity being checked is **the difference of the logarithms of the probabilities of two candidates at one and the same request**:

```text
d(request) = the logarithm of the probability of "+" at this request − the logarithm of the probability of "-" at this request
C          = d(the first lesson) − d(the second lesson)
```

**The only factor is the bytes of the request.** The code of the reading in both arms is literally one and the same (the exact text of the difference is the file `one-factor.diff`, it is assembled from the real bytes during the run):

- arm A: the request `C# result sign: 9-4 =`, the independent reference of the sign "+";
- arm B: the request `C# result sign: 4-9 =`, the independent reference of the sign "-".

There is no copy of the product algorithm in the experiment. The real product entry points read:

| What it does | Product file and method |
|---|---|
| the forward pass of the model | `03.TransformerModel/LlmModel.cs::Forward(tokenIds, training: false)` |
| the conditional scoring of the logarithm of the probability of a candidate | `11.DPO/DpoTrainer.cs::EvaluateAverageNextTokenLogProbability` |
| the actual answer and the logits of the same pass | `09.Inference/TextGenerator.cs`, the detailed path of the generation, one character of the answer |
| the real training step | `04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep` |

Where a lesson writes the skill and who reads it: the training step changes **only** four trainable arrays of the adapters q/v of one block (`lora.block_0000.q_proj.lora_a`, `…q_proj.lora_b`, `…v_proj.lora_a`, `…v_proj.lora_b`); twelve frozen arrays of the base do not change (the fingerprints before and after matched). This same changed state is read by both arms, both by the conditional scoring and by the ordinary output.

The training part (the recipe H64-RD): the weights, the moments of the optimiser with the counter 400 and the state of the random number generator are restored; then exactly four real training steps in the order first–second–first–second up to the counter 404. The losses of the steps: 1.146562, 1.209005, 1.142293, 1.203877. The greatest shift of a number in the trainable arrays is from 3.465·10⁻³ to 4.357·10⁻³. Preference training (DPO) is **not applied** in this program, the passport says so directly; the entry point of DPO is used only as a conditional scoring at the reading.

## On what they were checked

The lessons are exactly the donor bytes of the file `data.source.jsonl` of the common start (the match is checked byte by byte, together with the ready material `data.material.json`): the request is 21 characters, the answer 1 character, without an invented line feed. The examination is other numbers of the same form. The control is the same arithmetical meaning in a rewritten form with brackets.

| Row | Request | Reference | Role |
|---|---|---|---|
| the first lesson | `C# result sign: 9-4 =` | `+` | a lesson and a retention, checked separately |
| the second lesson | `C# result sign: 4-9 =` | `-` | a lesson and a retention, checked separately |
| the first examination | `C# result sign: 8-3 =` | `+` | an examination |
| the second examination | `C# result sign: 3-8 =` | `-` | an examination |
| the first control | `C# result sign: (9)-(4) =` | `+` | a rewritten request of the same meaning |
| the second control | `C# result sign: (4)-(9) =` | `-` | a rewritten request of the same meaning |

The initial state: the common trained start `experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1`; the fingerprint of the weights matched the one named in the passport (`8721dd57…d58fdec`) **before the first access to the model**; the counter of the step of the optimiser 400. The configuration: the vocabulary 256, the window 64, the hidden layer 64, one layer, 4 attention heads, 2 key/value heads, the fully connected layer 176; adapters of rank 4, the amplification 8, the dropout 0, only q/v. The fingerprints of all the sources read are pinned in `source-hashes.json` before the first call of the model.

The reference of the sign is counted from the request itself by an ordinary integer difference, is written to the disk (`gold-oracle.json`) **before its consumer** and is read back already from the disk; it is not passed into the generation.

The settings of the reading are exactly by the passport: a maximum of one new character, the temperature 0, the cut-off by the number of candidates 0, by the share 1, the final marker is checked to be absent. About the marker separately: for the byte-by-byte vocabulary the property "marker of the end of the answer" (`BpeTokenizer.EosToken`) returns **255**; this is simply the last byte of a vocabulary of 256 records and not a real marker. The absence is ensured so: only the detailed path of the generation is read, to which `null` is passed; it is exactly the detailed path that takes the value passed, and the ordinary path would have substituted 255. The actual reason of the stop of all ten outputs is `LENGTH_LIMIT`, that is, the marker did not work even once. The numbers of the characters of the candidates are compared with the vocabulary: "+" = 43, "-" = 45, as the passport named them.

**The planned and the actual budget (they matched exactly, there are no superfluous operations):**

| Operation | Assigned | Actually |
|---|---:|---:|
| forward passes of the model | ≤ 20 | 20 |
| of them: before the training / training ones / conditional ones / outputs | 4 / 4 / 6 / 6 | 4 / 4 / 6 / 6 |
| backward passes | 4 | 4 |
| updates of the optimiser | 4 | 4 |
| conditional scorings | 6 | 6 |
| outputs of the generator (together with the readings before the training) | 10 | 10 |
| repeated runs | 0 | 0 |
| additional trainings | 0 | 0 |
| starts of the generator with a new initial number | 0 | 0 |
| seconds of the build | ≤ 600 | 26.688 |
| seconds of the run | ≤ 1200 | 3.111 |
| seconds together | ≤ 1800 | 29.799 |

The temperature 0 means a greedy output, therefore the seed of the output does not influence the result; no second run with another initial number was performed.

## What came out

**Decision 1: the contrast is given by a number and not by a word.** Below are both logarithms separately and the quantity d itself; A is the arm of the request of the first lesson, B the arm of the request of the second lesson.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| logarithm of the probability of "+" at the request (natural logarithm) | −1.347864 | −1.327625 | −2.229599 | −2.230955 | A: +0.020239; B: −0.001356. The probability of "+" grew a little where "+" is right and almost did not change where it is wrong |
| logarithm of the probability of "-" at the request (natural logarithm) | −3.209101 | −3.217995 | −2.428025 | −2.403050 | A: −0.008894; B: +0.024975. The probability of "-" grew exactly in arm B, where "-" is right, but this was not enough |
| d(request) = logP("+") − logP("-") | 1.861236 | 1.890369 | 0.198426 | 0.172094 | A: +0.029133; B: −0.026332. Both shifts are directed towards the reference, but B did not reach zero |
| the sign of the preference is right (yes/no) | yes | yes | no | no | did not change: arm B both before and after prefers "+" instead of "-" |
| the actual answer of the ordinary output (one character) | "+" | "+" | "+" | "+" | did not change; for B this is 0 → 0 and is not declared a training result |

**The contrast C (the quantity for the sake of which the experiment was set):**

| Pair of requests | C before the training | C after the training | Change |
|---|---:|---:|---:|
| the lessons (the first − the second) | 1.662810 | **1.718275** | +0.055464 |
| the examination (the first − the second) | −0.092674 | −0.092955 | −0.000281 |
| the rewritten control (the first − the second) | not measured (before the training the control was not taken because of the budget) | −0.520973 | not measured |

The numbers for the examination and the control after the training:

| Row | Reference | logP("+") | logP("-") | d | sign of the preference | actual answer |
|---|---|---:|---:|---:|---|---|
| the first lesson | `+` | −1.327625 | −3.217995 | +1.890369 | "+" right | "+" right |
| the second lesson | `-` | −2.230955 | −2.403050 | +0.172094 | "+" wrong | "+" wrong |
| the first examination | `+` | −3.049720 | −2.553079 | −0.496642 | "-" wrong | "-" wrong |
| the second examination | `-` | −2.929959 | −2.526272 | −0.403687 | "-" right | "-" right |
| the first control | `+` | −4.917601 | −4.290486 | −0.627114 | "-" wrong | "*" (character 42) wrong |
| the second control | `-` | −4.764995 | −4.658854 | −0.106142 | "-" right | character 173 wrong |

What this means in simple words. The contrast on the lessons is large: +1.718275, that is, **the request really influences** which sign the model prefers; with an unchanged text of the answers a change of the request changes the quantity d by almost 1.72 units of the logarithm. But for the rewritten request of the same meaning the quantity of the logarithm of the probability of both candidates fell down to about −4.3…−4.9 (against −1.3…−3.2 on the lessons), and the ordinary output ceased to give out a sign at all: instead of "+" the character "*" is given out, instead of "-" the byte 173. That is, the influence of the request is here in many respects a sensitivity to the exact bytes and not to the arithmetical meaning.

**Decision 2: a dependence on the request does not equal rightness; the rightness is taken out into a separate axis.**

| Axis of measurement | Result | Direct reservation |
|---|---|---|
| dependence on the request (the amount of the contrast) | C on the lessons = +1.718275; the sign is not zero, the influence of the request is measured | this axis **says nothing** about the rightness of the signs |
| rightness of the sign of the preference | 3 rows of 6 are right (the first lesson, the second examination, the second control) | a large contrast **does not prove** this axis |
| rightness of the actual answer | 2 rows of 6 are right (the first lesson, the second examination) | the sign of the preference and the actual answer matched on all rows except the control ones |
| the main condition of the passport: both right signs, d(the first lesson) > 0 **and** d(the second lesson) < 0 | **not fulfilled**: d(the second lesson) = +0.172094 > 0 | the condition "C > 0" is not sufficient, and here this is directly visible: C = +1.718 with a wrong sign of the second lesson |

Directly and without smoothing: **a large contrast is obtained with wrong signs.** One does not prove the other. Exactly for this reason the outcome of the hypothesis is `NOT_SUPPORTED_IN_VALID_COMPARISON` and not a success.

**Decision 3: the identity at the same request is checked in fact, in three ways.** The full numbers are in `identity-controls.json`.

| Way | What was checked | Result |
|---|---|---|
| one state | both arms read one and the same state after the training: the fingerprints of the trainable weights, of the frozen base, of the moments of the optimiser, of the random number generator and of the adapters themselves before and after all the readings | all five fingerprints matched: confirmed |
| the same normalisation of the arms | one and the same logits are passed through the named arm A and the named arm B | the numbers matched **bit for bit** in all ten readings |
| one request, two independent paths of the product | the logarithm of the probability of "+" from the product conditional scoring against the same number from the logits of the generator, on one and the same request and state | the greatest divergence is **exactly 0** with a tolerance of 1·10⁻⁵; the match is bit for bit on all six rows |

There is no violation of the setting (`setup_violation: false`). The third way is worth a special note: the conditional scoring feeds into the model "the request + the candidate" (longer by one character), and the generator only the request; the causal mask of attention makes the logits of the last but one position the same, and this was confirmed by an exact zero of the divergence. If there had been a divergence, it would have been recorded as a violation of the setting and not smoothed over.

**Decision 4: the asymmetry of the quantities is recorded by numbers.**

| Indicator | Value |
|---|---:|
| modulus of d of the first lesson | 1.890369 |
| modulus of d of the second lesson | 0.172094 |
| difference of the moduli | 1.718275 |
| ratio of the moduli (the first / the second) | 10.9845 |

The modulus of d on the first lesson is almost eleven times greater than on the second. This agrees with the fact that the saved start itself declares **only the first lesson** acquired (`acquired_ids: ["T1"]`): the first lesson is acquired, the second is not. The first lesson is right both before the training and after it (a retention); the second is wrong both before and after: this is 0 → 0 and is not declared a training result (the rows 0 → 0: the second lesson and the first examination). **This asymmetry is not called a generalisation:** it speaks exactly about these two rows and about no two-sided skill.

**The cost and the layers.** The training transition: the time 77.468 ms, the processor time 78.125 ms, 10 941 712 bytes allocated. Six conditional scorings: 41.869 ms / 31.250 ms / 11 056 136 bytes; by calls 13.09, 10.11, 4.25, 4.60, 3.67, 3.63 ms. Six outputs: 27.825 ms / 31.250 ms / 11 569 024 bytes; by rows 4.18, 5.22, 3.28, 3.68, 4.25, 6.35 ms. The whole run: 877.606 ms, the processor time 765.625 ms, the peak of the working set of the process 59 170 816 bytes. The layers of the model: one layer of the transformer; 4 trainable arrays, 12 frozen. The levels Unit/Flow and the executed depth are **not applicable**: the passport does not assign them, the experiment works at the level of the model, its conditional scoring and its output (this is exactly "not applicable" and not zero). The noticeable time of the first two conditional scorings (13.09 and 10.11 ms against 3.6–4.6 ms further on) is an observation of one run; the reason (a warm-up, the order of the calls, noise) was not established by a separate control and is not declared a factor.

## The gains and the deteriorations

A useful measured improvement on its own axis: **the quantity d shifted towards the reference on both lessons in one training transition**: on the first lesson from 1.861236 to 1.890369 (+0.029133, in the right direction), on the second from 0.198426 to 0.172094 (−0.026332, also in the right direction). This is a real shift of the preference measured on a valid training comparison; a growth of the accuracy with it is not obligatory and did not happen.

The second improvement is on the axis of the trustworthiness of the measuring instrument: the identity of two independent product paths of reading is confirmed by **an exact zero** of the divergence and not "within a tolerance". This strengthens the trust in all the numbers d in this family of experiments, where the conditional scoring and the actual output live in different fields.

The deteriorations and failures next to it:

- the main condition of the passport is not fulfilled: the sign of the second lesson remained wrong (+0.172094 instead of a negative one);
- the accuracy of the actual answers did not grow: 2 right of 6, and both right rows were right before the training already;
- the second lesson and the first examination: 0 → 0: neither an acquisition nor a retention;
- on the examination the contrast practically did not change (−0.092674 → −0.092955): no transfer to other numbers appeared;
- the rewritten request of the same meaning sharply worsened everything: the logarithms of the probabilities of both candidates fell down to −4.3…−4.9, and the ordinary output gave out not a sign at all ("*" and the byte 173). The form of the answer broke from the addition of brackets;
- an expectation itself is not a result: not one number here is obtained by an expectation or by a substitution of the reference.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On one trained state, in one run, on six one-character rows of one profile: (1) the sign of the preference between "+" and "-" **depends** on the bytes of the original request: the contrast on the lessons is +1.718275 with an unchanged text of the answers; (2) with this **the rightness of the signs is not reached**: the main condition of the passport (both signs right) is not fulfilled; (3) both arms read one and the same state by one and the same normalisation: this is checked in three ways, the divergence is exactly zero; (4) the modulus of d on the first lesson is about 11 times greater than on the second, which agrees with the declared acquisition of the first lesson only.

**What the measurement does NOT prove** (not one of these things is declared in the readings):

- it does not prove that the model can determine the sign of a difference in general;
- it does not prove a two-sided skill: only the first lesson is acquired, the second lesson is wrong before and after;
- it does not prove a generalisation to other numbers, notations, domains or languages: the examination directly refutes this;
- a large contrast does not prove the rightness of the signs, and the rightness of the signs does not prove a large contrast: these are different measurements;
- it does not prove that the influence of the request is a semantic one: the failure on the rewritten request of the same meaning speaks rather of a sensitivity to the exact bytes;
- it says nothing about the subcases "a control without a distinguishing feature in the request" (P81.2) and "sensitivity to the checkpoint" (P81.3): the passport does not assign them, they were not performed;
- it does not establish the reason of the differences of the time, the processor time and the memory: one run is not enough for this, noise and warm-up are not separated by a separate control.

Noise, warm-up and the peculiarities of the just-in-time compilation are not declared a reason without a separate control.

**The exact source method and the proposed candidate of a change are for a decision of Luba.** The main code does not change automatically, and this experiment does not permit changing it.

The source method: `11.DPO/DpoTrainer.cs::EvaluateAverageNextTokenLogProbability` (line 1053) and its scoring `ComputeTargetLogProbs` (line 1133).

The observation from which the candidate grows: the conditional scoring and the actual output on one request gave logarithms of the probabilities that are **the same bit for bit**, but to obtain both candidates two different forward passes had to be spent (one inside the conditional scoring, one inside the output), because `EvaluateAverageNextTokenLogProbability` returns exactly one number per call. With one-character candidates this doubles the expense where one pass would have been enough.

The proposed diff (a candidate, not applied): to add next to it an overload that in one forward pass returns the logarithms of the probabilities of **a set** of candidates at one and the same masked position:

```csharp
// A candidate of a change, NOT applied: one forward pass, the logarithms of the probabilities
// of several candidates at one and the same masked position.
public static float[] EvaluateAverageNextTokenLogProbabilities(
    LlmModel model, Tensor ids, Tensor mask,
    IReadOnlyList<int> candidateTokenIds,
    CancellationToken cancellationToken = default)
```

The benefit: any measurement of a difference of preferences ("+" against "-", the chosen against the rejected) ceases to cost two passes instead of one, and both quantities are guaranteed to be taken from one normalisation of one pass. The risk: a new open overload widens the contract `DpoTrainer`; it must be covered by a check that with one candidate it gives exactly the same number as the existing method. The decision about a transfer is with Luba; in this experiment no transfer was performed, the product code and the product tests were not changed.

**The files created in this attempt:** `report.md`, `state.json`, `status.json`, `metrics.json`, `before.json`, `after.json`, `arms.json`, `identity-controls.json`, `gold-oracle.json`, `source-hashes.json`, `one-factor.diff`, `head.txt`, `build.log`, `run.log`, `S1.weights.bin`, `S1.optimizer.bin`, `S1.rng.json`. The host of the experiment: `Experiment.csproj`, `Program.cs`, `Run-Experiment.ps1`, `src/byte-identity-tokenizer.json`. No commands of the version control system were performed; the publication is with the parent.
