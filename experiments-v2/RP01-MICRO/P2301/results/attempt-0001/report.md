# Cutting the input at 64 tokens glues four different documents into one vector; the full-text lexical score hides this

> A pointer to the clarification below: the counter of the summary table "Decisions won by the vector: 0 of 12 and 7 of 12" is narrowed by the section "The clarification of 29 October 2026" at the end of the report; its right name is "the sole maximum of the vector component", and these 7 decisions must not be read as answers improved by the vector.

Domain (the subject topic of the training): the documentation of a project, facts about the project Cedar.
Executor: Claude Opus 5 (`claude-opus-5`), the default session model, without switching.
Checker: the check was not performed. A separate independent checker was not assigned; a self-check is not an independent check.
execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The unit is a trainable memory of the search for examples on top of the embeddings of a transformer (`TransformerEmbeddingKnnLogicalUnit`). The raw data before/after: [cold state](before.json), [arm A](A-arm.json), [arm B](B-arm.json), [all 28 observations](outputs.jsonl).
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**: confirmed on the indicator "the distinguishability of the document vectors". On the final correctness of the answers there is no confirmation.
Sources: the passport of the experiment is the card "Prefix embedding, fusion and the price of the growth of the corpus", the current block of the primary experiment; the data set is DOC-FACT; the command is `pwsh -NoProfile -File .../P2301/Run-Experiment.ps1`; [build receipt](build-1.receipt.json), [completion receipt](exit.json), [the actual HEAD of the tree](head.txt) `75d98fc1f8`.

## The hypothesis

The statement being checked: the trained reader sees the tail of a text that stands after the 64th token. If the limit of the input length of the embedder is raised from 64 to 128 tokens, the differing ending of a document must begin to influence the representation and the choice of the answer.

## What was changed

One factor. In the product training method of the unit the embedder is built by the line
`new EmbeddingModel(model, tokenizer, maxLen: Math.Min(64, model.Config.ContextLen))`
(the file `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, the method `Train`, line 131 of the original). In the experimental copy of this method the number 64 is taken out as a parameter: **arm A** passes the native 64, **arm B** passes 128. Nothing else differs between the arms: one and the same frozen encoder, one and the same tokenizer, one and the same corpus, one and the same budget. The full list of the edits of the copy is the field `copy_diff` in the [counters](metrics.json); the hash of the original product file is `f8e8eefa…`. The product code, its tests and the former results did not change.

The class `EmbeddingModel` (the file `05.Embeddings/EmbeddingModel.cs`) did not have to be copied: its length limit is already a parameter of the constructor, therefore one and the same unchanged product class serves both arms.

## What it was checked on

Four facts of the set DOC-FACT: the owner of Cedar is Dana; the status is approved; the release is Friday; the language is C#. The long input of every fact is assembled from the actual identifiers of the tokenizer: **120 tokens of an identical filler** plus **8 tokens of the tail**, where the distinguishing key of the fact stands (the last two tokens are "cedar" and the feature word itself). The reversibility was checked before the training: the decoder returned the original text of all four inputs, the first 120 identifiers matched between the documents, the tails differ. The flag `INVALID_FIXTURE` did not fire. [The full composition of the set with the token identifiers](fixtures.json).

The tokenizer was trained only on the TRAIN material. A vocabulary of 320 positions was ordered, 300 were actually received: on this corpus the pairs for merging ended earlier. This is an observation and not a failure; in the report it is separated from the result.

The actual budget matched the planned one: **8 lessons** (4 per arm), **28 observations** = 4 cold + 12 per arm (4 exact TRAIN controls, 4 held-out EXAM questions, 4 short controls). There are no operations above the budget. The gradient updates of the neural network are 0: the encoder is frozen, it is exactly the memory of the unit that is trained.

## What was really trained

Before the training a trained instance does not exist: the constructor of the unit is closed, and a training on an empty set is rejected with the code `TRAINING_EXAMPLES_REQUIRED`. All four cold observations are an absence of a trained unit, zero answers. After four lessons every arm answers the exact TRAIN control 4 of 4. This is a real acquired skill (0 → 4/4) and not a transition 0 → 0. The tokenizer was trained separately (one fit, 117.4 ms).

## What came out

| Indicator, unit and scope | Before the training | A (limit 64) | B (limit 128) | The change and its meaning |
|---|---:|---:|---:|---|
| Unique vectors among 4 documents | not measured (there is no unit) | **1** | **4** | The main result: at 64 all four documents have one vector bit for bit |
| Pairwise cosine similarity of the documents | — | 1.000000 / 1.000000 | 0.999772 / 0.999963 | B distinguishes them, but with a margin of the order of 2·10⁻⁵ |
| Exact TRAIN control, right ones | 0/4 | 4/4 | 4/4 | The skill is acquired by both arms |
| Held-out EXAM, right ones | 0/4 | 3/4 | 3/4 | Without a change |
| Short control (the key in the first 8 tokens), right ones | 0/4 | 4/4 | 4/4 | Without a change; the control worked as intended |
| Right answers in all of 12 | 0/12 | 11/12 | 11/12 | Acquired by B relative to A: 0, lost: 0 |
| Decisions won by the vector | — | **0 of 12** | **7 of 12** | The representation began to carry the load |
| Decisions won by the lexical score | — | 10 of 12 | 5 of 12 | In arm A the lexis stood in for the vector |
| Full ties resolved by the order of identifiers | — | **2** | **0** | In A two answers are decided not by evidence but by the alphabet |
| Refusals and call errors | — | 0 | 0 | — |

A separate account of the final answer and of the contribution of the lexical score (the passport requires this) gives the main observation of the experiment. In arm A the vector did not distinguish the candidates **in a single one** of the 12 accesses: for the winner and for all the rivals the vector component of the score matched to the last digit. The right answers of arm A rested on the full-text lexical score BM25, which reads the document entirely and is not limited by the limit of the embedder. Where the lexis gave no signal, arm A degenerated into a tie.

Concretely on the held-out questions:

| Question | Reference | A: the answer and who decided | B: the answer and who decided |
|---|---|---|---|
| Who owns Cedar? | Dana | Dana: a full tie, the choice by the order of identifiers | Dana: the vector decided (0.678423 against 0.677887) |
| What is Cedar status? | approved | approved: the lexical score decided (1.0 against 0.0805) | approved: the lexical score decided |
| When is Cedar released? | Friday | **Dana, an error**, a full tie | **C#, an error**, the vector decided |
| What language does Cedar use? | C# | C#: the lexical score decided | C#: the lexical score decided |

The question about the release fails in both arms for another reason: the stemmer brings `released` to `releas`, while the document contains `release`, therefore there is no lexical match at all. In A this gave a tie and an accidental first candidate, in B a choice by the vector, which pointed to a foreign document. The coincidence "a right answer at a full tie" in the question about the owner is counted as a right answer, but it is not evidence of the work of the mechanism and is marked separately.

The short control confirmed the cause. The very same 8 tokens of the tail, presented as a separate short input, give in both arms four **different** request vectors and 4/4 right answers. So the gluing in arm A is a property of inputs longer than the limit and not a property of the set, of the unit or of the words themselves.

## The cost of the training transition and the resources

| Measurement window | A (limit 64) | B (limit 128) | B − A |
|---|---:|---:|---|
| Training on 4 lessons: ms | 221.2973 | 43.0401 | −178.2572 (the launch order, not causality) |
| Training on 4 lessons: bytes allocated | 7,645,328 | 18,539,536 | +10,894,208 (+142.50%) |
| Panel of 12 accesses: ms | 1037.6689 | 165.4788 | −872.1901 (the launch order, not causality) |
| Panel of 12 accesses: bytes allocated | 30,861,200 | 41,746,984 | +10,885,784 (+35.28%) |
| Processor time of the arm, ms | 500 | 203.125 | a coarse quantum of 15.625 ms, no conclusion is made |
| Accumulated peak of the working set after the panel, bytes | 48,283,648 | 52,633,600 | +4,349,952 (+9.01%, an accumulated quantity) |

The limits of these numbers. The order of the arms is fixed: A was executed first and took on itself the initial compilation and the one-time initialization. Therefore the smaller time of arm B **is not** a measured speed-up, and the difference of the allocations must not be ascribed entirely to the doubling of the input length: part of the allocations of arm A is one-time. The direction of the growth of the allocations in B agrees with the fact that the encoder processes sequences twice as long, but there was no separate control of the order in this experiment, and causality is not established. The layers of the model: 1 in all, 0 trainable (the encoder is frozen in both arms). The levels of the architecture: one level of a logical unit is involved, the flow and the orchestrator did not take part.

One entry: [build](build-1.receipt.json) 33.16 s, 0 errors; [execution](exit.json) process 2308, exit code 0, 8.53 s, the whole entry 43.10 s. There are no repeats, no relaunches and no repair after the launch.

## The gains and the deteriorations

There is one measured useful gain, and it belongs to the representation: raising the limit from 64 to 128 tokens removed the full gluing of four documents into one vector (1 unique vector → 4) and moved seven of twelve decisions from the lexical score to the vector, removing both full ties. This is a success on the axis "the distinguishability of the representation" and on the topic "the documentation of a project".

Next to it is everything that did not improve and that got worse. The final correctness did not change: 11 of 12 in both arms, 0 cases acquired, 0 lost. The margin of distinguishability in arm B is extremely small: the pairwise cosine similarity of the documents is 0.99977–0.99996, that is, the 120 common tokens of the filler, when averaged over the positions, almost completely drown out the 8 distinguishing ones. The question about the release is wrong in both arms, and in B it was exactly the vector that made the error. The memory allocations of B are larger by 35–143% over different windows. The confidence of the unit grew by 0.01 (0.89–0.91 → 0.90–0.92), but this is a rounded linear transformation of the merged score and not a probability of correctness.

## The limit of the conclusion and the candidate of a change

What the measurement proves: at the limit of 64 tokens and with a common 120-token prefix the representation of the documents degenerates into one common vector, while the final quality is held by the full-text lexical score and not by the model; raising the limit to 128 restores the distinguishability and returns to the vector a role in the decision.

What the measurement does not prove and did not measure: a benefit for the accuracy of the answers (there is none in these numbers); the behaviour on a corpus larger than four documents and on documents with a differing filler; a semantic closeness of the vectors, since the encoder is randomly initialized and was not trained, therefore the closeness of the vectors here is not semantic; causality for the time and for part of the allocations, since the order of the arms is fixed; a parity of the experimental copy with the product class by separate requests, which was not checked, only the list of edits and the hash of the original file are recorded. The tokenizer reached a vocabulary of 300 instead of the ordered 320, and on another corpus the token boundaries will be different.

The exact source method and the proposed candidate for a transfer, for the decision of Luba: `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, `TransformerEmbeddingKnnLogicalUnit<TOutput>.Train`, line 131, is to make the hard number 64 in `maxLen: Math.Min(64, model.Config.ContextLen)` a parameter of the training with the default value 64, so that the caller can raise the limit to the length of its documents. This experiment shows that with long documents that have a common beginning the current number leads to a full gluing of the representation, while the visible quality is held by another mechanism, and such a substitution is unnoticeable by the final answer. The main code is not changed automatically; no product edits, tests and introduction were performed on the strength of this experiment.

The raw data: [composition of the set](fixtures.json), [cold observations](before.json), [arm A](A-arm.json), [arm B](B-arm.json), [state after both arms](after.json), [comparison](comparison.json), [all 28 observations with the traces of the score](outputs.jsonl), [counters and the list of edits of the copy](metrics.json), [limits of the conclusion](interpretation.json), [final status](status.json).

## The clarification of 29 October 2026: the vector component was the sole maximum but did not change the answers

Added after a repeated audit. Nothing above is deleted or rewritten: the section refines the interpretation of one row of the table "What came out", the numbers of the experiment themselves remain the former ones.

What is refined is the row "Decisions won by the vector: 0 of 12 and 7 of 12". The counter called a decision won by the vector when the winner was the only maximum by the vector component. This is a property of the picture of scores and not a proof of an influence on the answer: the other two components could point to the same candidate. The right name of the former counter is **"the sole maximum of a component"**.

A recomputation from the same saved observations, without a new launch of the model and without training, with an unchanged set of candidates, the former tie rule and **without readjusting the remaining weights**: all 24 winners were first restored exactly, then one component at a time was removed.

| Arm | The vector one removed: the example changed | The answer changed | Right ones lost | Right ones acquired |
|---|---:|---:|---:|---:|
| A (limit 64) | 0 of 12 | 0 of 12 | 0 | 0 |
| B (limit 128) | 1 of 12 | 1 of 12 | 0 | 0 |

The only change is the held-out question about the release in arm B: the reference is "Friday", with the vector component the answer is "C#", without it "Dana"; **both are wrong**. The final correctness in both arms is held by the lexical component: without it the right ones that remain are 3 of 12 in arm A and 6 of 12 in arm B.

What this does **not** cancel: the distinguishability of the representation (one vector at the limit 64 against four at 128) and the common result of 11 of 12 in both arms remain true. What this **narrows**: the former "7 decisions won by the vector" must not be read as 7 answers improved by the vector component.

The full analysis with tables for all three components, the fingerprint of the source and the limits: [the causal recomputation](causal-recheck-vector-channel-2026-10-29-src96e54498.md). The scripts and logs: [the evidence of the work](../../../../_runners/R29-AUDIT-R45-attempt-0001/).
