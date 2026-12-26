# The experiment "learn identical chunks of text once, keeping their frequency" (card number 28) is performed: the vocabulary came out the same to the fingerprint, and the work and the memory became several times smaller

## What this was

Before a model sees a text, the text is cut into chunks and a vocabulary is learned: the pairs of neighbouring bytes that occur together most often are glued into a new token. This is a real training: the encoder then reads the vocabulary of merges.

How it is built now: the text is cut into chunks, and for **every occurrence** of a chunk its own separate list of numbers is created. If the word `int` occurred 80 times in the corpus, 80 identical lists lie in memory. At every step of training the code runs through all 80 anew and applies one and the same gluing to them 80 times.

The repetitions **must not** be thrown out: the frequency is exactly the signal by which the next merge is chosen. If duplicates are simply removed, another vocabulary comes out.

- **Arm A, as it is now:** a separate list of its own for every occurrence.
- **Arm B, the correction:** one list per unique string of a chunk plus the number "how many times it occurred". At the count of pairs the contribution is multiplied by this number, and the gluing is applied once to the representative.

One single factor, only this. The frequencies, the order of the first appearances, the choice of the merge, the stop conditions, the encoding, the saving and the loading did not change. The diagnostic counters are the same in both arms so as not to make either of them cheaper.

## The divergences worth knowing

The controller that launches four processes and gathers the results crashed, after four successful trainings, while reading its own receipts: it looked for the names of the fields in the wrong letter case. I **did not repeat** the trainings: this is forbidden and not needed, all four receipts already lay on the disk. I repaired the reading and finished the comparison from the recorded data, without a single new training or encoding.

## The result

| Indicator | The documentation of C#: A | Documentation: B | Translation: A | Translation: B |
|---|---|---|---|---|
| Quality: the vocabulary after training | 320 | 320 | 320 | 320 |
| Quality: learned merges | 64 | 64 | 64 | 64 |
| Quality: the fingerprint of the trained state | given | **the same** | given | **the same** |
| Quality: tokens on the examination before → after | 172 → 87 | 172 → 87 | 192 → 87 | 192 → 87 |
| The negative control: the text is restored exactly | yes | yes | yes | yes |
| The negative control: the answers of A and B on the examination | — | **matched completely** | — | **matched completely** |
| The volume of work: chunks in total / unique | 663 / 37 | the same | 471 / 27 | the same |
| The volume of work: positions of pairs processed | 46 992 | **5 011 (−89.3%)** | 60 584 | **4 632 (−92.4%)** |
| The volume of work: calls of the gluing | 42 432 | **2 368 (−94.4%)** | 30 144 | **1 728 (−94.3%)** |
| **The price: memory allocated** | 3 926 152 bytes | **767 328 (−80.5%)** | 2 907 816 bytes | **567 672 (−80.5%)** |
| The price: the time of training | 36.15 ms | 9.66 ms | 34.86 ms | 8.32 ms |
| The price: processor time | 31.25 ms | 0.00 ms | 31.25 ms | 15.63 ms |
| The price: the peak memory of the process | 37 277 696 bytes | 33 964 032 bytes | 36 302 848 bytes | 33 566 720 bytes |
| Garbage collections | 0 | 0 | 0 | 0 |

The main thing is the top of the table together with the bottom. The vocabulary came out **exactly the same**: not only the size matched but also the fingerprint of the whole trained state and all answers on the examination to the last number. The work became about ten times smaller, and the allocated memory five times.

The training here is real, and this is visible: there were zero merges, there are 64; on the examination a text of 172 tokens became 87, and one of 192 became 87, and every row is restored back exactly. That is, the vocabulary really learned to glue repeating chunks and did not simply swell.

## The gain and the deteriorations next to it

**The gain:** with a matched fingerprint of the trained state and bitwise identical answers of the examination 80.5% less memory was allocated in both profiles; there are 89–92% fewer processed positions of pairs and 94% fewer calls of the gluing.

**The deteriorations next to it:** there is not a single measured deterioration. Honest reservations are still needed: the time and the processor time are measured with one launch per arm lasting about 35 milliseconds; the zero processor time of the corrected arm on the documentation profile is below the step of the system counter and not "without any work at all". And the diagnostic count of unique chunks is performed in both arms, so the price of the original arm is not absolutely clean here.

## The three statuses separately

**The execution is done.** Two builds and four training processes, once each, in the assigned order. The budget matched: four meaningful trainings, four initializations of the byte vocabulary, thirty-two examination readings, zero generations.

**The validity of the training: the measurement is valid.** There were zero merges, there are 64 in every process; the number of tokens on the examination fell about twofold with an exact restoration of the text. This is a real training transition.

**The hypothesis is confirmed as an equivalence with a large gain.** The trained state and the outputs matched, the work and the memory fell several times.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\BW01\results\attempt-0001`. In it: the design of the attempt; for each of the four processes the full receipt (the corpus and its fingerprint, the state before and after, all examination rows with the numbers of tokens and the restored text, the counters of the work, the price) and its output; the summary comparison; the course of the launch; the technical report, the candidate change and this report.

The copies of the logic: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\BW01`, one unchanged copy of the splitter of the text and two copies of the vocabulary, arm A and arm B; next to it the file of the differences between them. The training data are copied byte for byte into `in\fixture.json`.

Facts about the launch: two builds and one launch of the four processes; after the controller crashed, one rebuild of the controller and the completion of the comparison without training. The service files with the commands lie outside the project, in the temporary directory of the session, because a direct build command in the shell is forbidden by the policy.

I did not touch the card, other experiments and the product code. I did not launch tests: under your rule they are not needed for these experiments.

## What the experiment did not prove

The corpus is repetitive on purpose: a block of five rows is repeated eight times, there are several times fewer unique chunks than the total number. This is exactly the case the edit is meant for. On an almost unique text there may be no gain at all, and the directory of the representatives may even become more expensive; this was not checked.

Only the reversibility of the tokenization and the number of tokens are measured. The quality of the search by vectors, the accuracy of translation and the speed of training the nearest neighbours were not measured by this experiment: a short text of fewer tokens does not yet mean a better answer of the model.

The time is measured by one launch per arm; I do not call it a stable acceleration, although the direction matches the deterministic counters of the work.

## About Git

I did not commit. The branch is `codex/dpo-implementation`, the same as it was. I made no merges. The host of the experiment and the reports lie on the disk untracked. The record in the summary list of changes is added and is not committed either. If you say so, I will commit.

## What is next

According to the card's route, the next one is "the keys of the features of the wiki" (number 29 in the index). It waits for your word: if you say "go on", I will take it.
