# The preparation of experiment 102: what is measured BEFORE the launch

Experiment: "Teacher forcing and own decoding" (passport `P102-PRIMARY-01`,
row 102 of the queue of the single index). Executor: Opus 5 (the internal name of the model is
`claude-opus-5`), the default session mode. Checker: **the check was not performed.**

**State: the training step and the measurement were NOT EXECUTED.** There was no build, there is no inventory
of fingerprints, weight updates 0, forward passes of the model 0, generations 0, git
commands 0. The cause is external and was named by the owner in advance: a parallel permitted
transfer is editing right now `01.Tokenizer/BpeTokenizer.cs` and
`09.Inference/TextGenerator.cs`, and both files belong to the measured path of this experiment.
By the contract the inventory is taken immediately before the first build and is built into
`Run-Experiment.ps1`, therefore the launch of the script will cover the inventory, the build and the run
by one sequence.

## Why this experiment needs exactly these two files

| File | What it is in the measured path |
|---|---|
| `09.Inference/TextGenerator.cs` | The passport assigns the native path `GenerateDetailed`. This is exactly arm B, the model's own decoding |
| `01.Tokenizer/BpeTokenizer.cs` | The detailed generation rebuilds the vocabulary at the input through `BpeTokenizer.ValidateAndLoadCanonicalArtifact` (lines 176–180 of the generator); plus a separate control of the boundary of word pieces |

## A recheck of the numbers of experiment 101 against the live code

**10** line bindings were checked, divergences **0**, one refinement.

| Statement of the predecessor | Check against the product | Result |
|---|---|---|
| The public calculation of the training objective, lines 850–894 | `11.DPO/DpoTrainer.cs:850` `public DpoMetrics EvaluateMany` | matched |
| The memory of the answers of the reference with a capacity of zero, line 433 | `11.DPO/DpoTrainer.cs:433` `new DpoReferenceScoreCache(0)` | matched |
| The step of the weight optimizer, line 57 | `04.TrainingLoop/Optimizers/AdamW.cs:57` `public void Step` | matched |
| The training objective, lines 1010–1037 | `11.DPO/DpoTrainer.cs:1011–1024` the margin and two backward passes | matched |
| The density of the training vector, lines 1290–1296 | `11.DPO/DpoTrainer.cs:1290–1296` `VectorSignal` | matched, **refined** |
| The loss of the evaluation path, lines 886–889 | `11.DPO/DpoTrainer.cs:886–890` the density is not applied | matched |
| The penalty coefficient 0.1 | `11.DPO/DpoTrainer.cs:334` `Beta = 0.1f` | matched |
| The learning rate 1·10⁻⁵ | `11.DPO/DpoTrainer.cs:380` `DefaultLearningRate` | matched |
| The weight decay 0.01 | `11.DPO/DpoTrainer.cs:381` `DefaultWeightDecay` | matched |
| The seven closed links | the access modifiers were read directly, see below | matched |

**The refinement.** The number 60 in the density is a hard-coded divisor in the code
(`1 + active/60`, line 1296) and not the length of the training vector. The value
1.0833334 is right but requires exactly 5 active slots regardless of the length of the vector.
The wording of the predecessor "a vector 60 slots long" is inaccurate; the number itself is not.

**A confirmation of the mechanism and not only of the numbers.** Lines 1018–1024 of the product: the backward
pass is received by exactly the two named answers (`+gradMargin*Beta` by the preferred one,
`−gradMargin*Beta` by the rejected one). The third answer, not named in the pair, is held by
nothing; this is exactly the cause of the loss of the exam answer in experiment 101,
read in the live code and not taken on trust.

## The seven closed links: confirmed by a second independent method

Experiment 101 proved that the links are closed **by compilation**. Here it is **by a direct reading of the
access modifiers**, that is, by another method.

| Link | Address | Modifier |
|---|---|---|
| The issue of the server permission | `14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs:1126, 1149, 1183` | `internal static` |
| The creation of the trainer of project adapters | `11.DPO/DpoTrainer.cs:478` | `internal static` |
| The recipient of training | `11.DPO/DpoTrainer.cs:190` | `internal sealed class` |
| The capture of the execution profile | `11.DPO/DpoTrainer.cs:134` | `internal static` |
| The assembling of the exact pair | `11.DPO/Models/DpoExactPairMaterial.cs:64` | `internal static` |
| The issue of the permission to change the weights | `11.DPO/DpoMutationAdmissionCapability.cs:33` | `internal static` |
| The internal interface of the issuer | `11.DPO/DpoMutationAdmissionCapability.cs:12` | `internal interface` |

## The cause that the predecessor did not have is found

Experiment 101 established that the chain is closed. Here it is established **why** and
**where exactly the one point is**.

- The friends of the preference library (`11.DPO/DPO.csproj`): `ContinuousLearning`,
  `CapabilityTraining`, `LlmFromScratch.Tests`.
- The friends of the continuous learning library
  (`14.ContinuousLearning/ContinuousLearning.csproj`): `42.ProjectWikiDomain`,
  `27.TranslationDomain`, `TrainableRouter`, `LlmFromScratch.Tests`.
- **The overlap is exactly one name, and it is the assembly of the tests.** Therefore no external
  host of an experiment, except the test one, can pass the chain in full.
- The only implementation in the product of the issuer of the permission is the server issuer
  (`14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs:29`).
  In capability training (`18.CapabilityTraining`) there is no issuer at all: the search gave
  **0** matches.
- At the same time the public server request for training
  (`14.ContinuousLearning/Training/CodeDocumentationServerOwnedDpoTrainingExecutor.cs:41, 96, 110`)
  **is public** and accepts both the number of training steps and the intermediary of the lease through a
  **public** interface (`IServerOwnedDpoTrainingLeaseBroker`, line 17).

**The conclusion about the mechanism:** what is closed is not "the chain in general" but exactly one link, the issue
of the permission to change the weights. Everything else is open. Therefore there is only one legitimate
way: the code of the training step must be executed **inside** the assembly with the name
`ContinuousLearning`. The exemplary host is built exactly so, and exactly this is
prescribed by program 36.

**The dependency closure is checked:** not one needed project (preferences, capability
training, generation, the model, the vocabulary, the tensor base, the training loop,
the adapters) refers to `14.ContinuousLearning`, therefore the narrow assembly of the experiment
can carry this name without a collision.

## The budget of the passport is derived from the live loop of generation

`09.Inference/TextGenerator.cs:238–266`: one pass for the prompt plus one for
every following token. With a limit of 46 tokens and the end-of-answer mark switched off
(`verifiedEosToken = null`, lines 236, 257) this is exactly 46 passes per generation.

| Component | Number |
|---|---:|
| 4 generations of 46 passes each | 184 |
| The prompted continuation: 2 rows × 2 stages | 4 |
| The policy and the reference over the two sides inside the training step | 4 |
| **Total** | **192** |

It matches "≤192 Forward" of the passport exactly. The stop reason of all four
generations must be "length limit" and not "end of the answer".

## The main difference from experiment 101, established before the launch

In experiment 101 the policy and the reference received **the same** weights, therefore
the initial preference margin was exactly 0 and the loss exactly the natural logarithm
of two (0.6931472). Here program 36 prescribes something else: the policy receives
the trained start, the reference stays the canonical untrained beginning. So
the initial margin is **not** zero by construction. This is written into the prediction as item 2
with a condition of a refutation.

## The divergence of the copies of the exemplary host from the product: measured

95 files of the copies of the exemplary host were compared with the product ones.

| Result | Files |
|---|---:|
| Identical to the product | **92** |
| Diverged | **3** |
| Absent from the product | 0 |

The diverged ones are `11.DPO/DpoTrainer.cs`, `11.DPO/Models/DpoMetrics.cs`,
`11.DPO/DpoConvergenceMonitor.cs`, exactly the library whose calls are carried over.
Therefore the signatures were compared against the product, and **one divergence would have broken the build:**
the unscaled loss is declared optional in the product
(`11.DPO/Models/DpoMetrics.cs:111`, `float?`), while in the code carried over it was mandatory.
Corrected before the build. The other three signatures matched the code carried over exactly:
the creation of the trainer (`DpoTrainer.cs:478`), the step by a vector (`DpoTrainer.cs:902`),
the capture of the recipient of training (`DpoTrainer.cs:213`).

## The third confirmation of the finding of the predecessors about the rules themselves

A search in the five mandatory skills for a rule about the threshold of degeneration and the trivial
rule: **0 matches in all five files**. Experiments 100 and 101 found the
same; this is the third independent confirmation, on the current head.

The second finding of experiment 101 is checked more exactly: a search for a requirement to measure the answers not
named in the training pair gave 4 matches, and **all four are about an "unnamed
primitive"** (`generated-code-review-SKILL.md:495, 498, 508`,
`architect-behavior-classifier-SKILL.md:261`), not one to the point. The requirement
is really absent.

## The reading of the mandatory files: by number and by criterion

| File | Read | Criterion |
|---|---|---|
| The project instructions (`CLAUDE.md`) | 4373 of 4373, in full | are given in full as the instructions of the project |
| The dictionary of human communication | 46 of 46, in full | it is small and directly governs the word "domain" |
| `plan-review-SKILL.md` | 29 of 4273 | the section pinned by the card (2115–2143) |
| `generated-code-review-SKILL.md` | 25 of 859 | the section pinned by the card (762–786) |
| `output-readability-gate-SKILL.md` | 22 of 1013 | the section pinned by the card (197–218) |
| `planning-session-startup-SKILL.md` | 22 of 2372 | the section pinned by the card (1615–1636) |
| `architect-behavior-classifier-SKILL.md` | 15 of 1967 | the section pinned by the card (281–295) |
| The agent rules (`AGENTS.md`) | 95 of 8705 | the operational index of the first screen |

**The five named skills were not read in full:** together 629 748 bytes, they do not fit into the window together
with the work. What was read is **113 of 10 484 lines, that is, 1.08 %**: exactly
those sections that the card pins to these skills, plus the dictionary in full.
A partial reading is not passed off as a full one. This is less than in experiments 100 and 101
(18.9 % and 19.1 %): their window went to the reading, the window of this one to taking apart the mechanism
of the admission, which they had left unexamined.

## What was applied from the reading: exact memory against generalization

The section of the plan review skill (2115–2143) forbids passing off a hit in the exact
memory of the prompt as generalization. This directly governs this experiment: the trained start
learned the training answer **in full** (the field of the set: "the whole pinned training answer is
exact after the training"). So the correctness of the training row is a hit in the exact
memory and not a proof of generalization; generalization is checked only by the exam
row. The fields `exact_memory_leakage.train_row_is_exact_prompt_memory` and
`exam_row_is_generalization_probe` are recorded into the indicators separately.

## The ready host of the experiment: 6 files, not built

| File | Purpose |
|---|---|
| `Run-Experiment.ps1` | the entry point: the protection against a repeat → the inventory of fingerprints → the build → one run → the exit code |
| `Experiment.csproj` | a thin shell, the assembly `P10201Host` |
| `Program.cs` | the parsing of the output path and the exit code, there is no substantive logic |
| `src/ContinuousLearning.csproj` | the narrow assembly with legitimate access; the product sources are connected **by reference** (`Compile Include` on the product paths), the bytes were not copied |
| `src/P102TrainingStepBridgeCopy.cs` | **a copy of the sequence of calls**, for every piece the source file and the lines are named |
| `results/attempt-0001/prediction.md` | the prediction, 17 items, written down before the first build |

In all 6 files byte thirteen has **0 occurrences**, checked by a direct count.
Nonstandard directories of the build output of the form `obj-something`: **0**.

## The separation of honesty

**"Not executed" (a real zero):** builds 0; weight updates 0; forward
passes of the model 0; generations 0; calls of the optimizer 0; inventories of fingerprints 0; git
commands 0; independent checks by another executor 0.

**"Not measured" (there is no number at all):** all subject indicators of the experiment; the initial
preference margin; the shift of the coordinates per update; the match of the first token
of the answer between the arms; the reproduction of the reference sentence; the difference of the two modes
of reading; the time of the build and of the run.

## What is NOT proven by this preparation

- It is not proven that the host of the experiment **builds**: there was no build. Four
  signatures from the diverged library were compared, the other calls were carried over from the text
  of the exemplary host and were not checked by the compiler.
- It is not proven that the edit by the transfer is safe for the measurement: the influence of the two
  edited files is **not measured**, the inventory was not taken.
- Nothing is proven about the subject quality of the model.
- Nothing was checked about the product tests, the build of the solution and the publication:
  the baseline checks of the product were not performed, as instructed.
