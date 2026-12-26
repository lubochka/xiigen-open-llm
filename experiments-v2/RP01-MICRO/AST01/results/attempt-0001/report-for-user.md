# The experiment "a cache of the neighbouring nodes of the parse" (card AST-SIB-CACHE-01, number 34) is performed: the training came out bitwise identical, and 93.6% less memory was spent on the wide tree

## What this was

The structural model of predicting the next node of a program learns as follows: it goes over the parse tree of a C# file and collects the features of every node. Two of these features are **at which place the node stands among its neighbours** and **how many neighbours its parent has in total**.

Now the code takes the whole list of the children of the parent anew for every node and looks for this node in it by enumeration. For a parent with 1000 children this is repeated 1000 times, and the work grows as the square of the number of children.

- **Arm A, as it is now:** the list of children is built anew for every node, the place is sought by enumeration.
- **Arm B, the correction:** when a parent is first met, its children are counted once, and the place of every child and the total number of children are put into the cache. The cache lives only inside one training call and one tree; after the return it is not kept anywhere.

One single factor. The public path of getting the features for **a request** is untouched: in the corrected arm it still looks for the place by enumeration, and both models answer the questions by the same code. The limit 255, the roles, the distance, the number of neighbours at the voting, the codec and the order of the pairs did not change.

## The divergences worth knowing

**The first launch failed on my own check.** Before the training the preparation script checks the environment. I wrote the check so that it required "the .NET version begins with 9", while the version command gives out the version of **the set of tools**, 10.0.302, although the needed environment .NET 9 (9.0.18) and its set 9.0.316 are on the machine. The preparation honestly stopped before any training: neither the data, nor the copies of the code, nor the directory of the results were created. I corrected the check so that it tests for the presence of the .NET 9 environment, recorded the reason in the file of the history of the claim and restarted. The number of the attempt did not change: this is the same attempt-0001, no workaround "02" was created.

## The result

| Reading | Narrow: A | Narrow: B | Wide: A | Wide: B |
|---|---:|---:|---:|---:|
| Quality: right answers of 16 before training | 0 | 0 | 0 | 0 |
| Quality: right answers of 16 after training | **12 (0.750)** | **12 (0.750)** | **7 (0.4375)** | **7 (0.4375)** |
| The positive control: pairs in the memory after training | 5122 | 5122 | 4106 | 4106 |
| The negative control: divergences of the answers of A and B | — | **0** | — | **0** |
| The fingerprint of the trained state | `36671a3a…` | **the same** | `4040836d…` | **the same** |
| The number of model updates (trainings) | 1 | 1 | 1 | 1 |
| **The price: memory allocated at training, bytes** | 2 990 888 | **2 593 904** | 35 788 384 | **2 302 072** |
| The price: the time of training, ms | 64.89 | 46.87 | 238.62 | 28.57 |
| The widest parent, children | 128 | 128 | 1025 | 1025 |

(The narrow profile is 128 methods of 8 statements each; the wide one is one method with 1024 statements. Both have exactly 1024 statements.)

## The gain and the deteriorations next to it

**The gain:** with a bitwise identical result of the training the corrected arm allocates 33 486 312 bytes less on the wide tree (−93.6%) and 396 984 bytes less on the narrow one (−13.3%). The allocations are a deterministic quantity, a counter of the runtime; they do not equal the peak occupied memory of the process.

**The deteriorations next to it:** not a single measured one. The corrected arm keeps two dictionaries for the time of one call, and their cost is already included in the allocations shown above. On time: every arm is one cold process, and the first compilation of the code on the fly falls inside the measurement; therefore I explain the difference of 18 ms on the narrow profile by noise and do not call it a gain, and the difference of 210 ms (8.4 times) on the wide one I call an observation consistent with the deterministic saving of allocations of 15.5 times, the more so because the slow arm A was performed last there.

## The three statuses separately

**The execution is done.** One build (after one honest stop on my check of the environment), four trainings, one in every fresh process, 128 requests, one comparison. The budget of the card matched exactly: 4 trainings and 128 predictions, zero warm-ups and repetitions. All six phases returned the code 0, not a single timeout.

**The validity of the training: the measurement is valid.** Before training the model is empty and answers all 16 requests with zero (0 right); after training it answers from the learned memory, 12 of 16 on the narrow profile and 7 of 16 on the wide one, the memory grew from 0 to 5122 and 4106 pairs. This is a real recording and a real reading of a learned state and not a counter.

**The hypothesis is confirmed.** The cache does not change the result of the training at all and saves the main part of the allocations on wide trees; the saving grows together with the width of the parent, as the card supposed.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\AST01\results\attempt-0001`. In it there are four subdirectories of the arms (`nA`, `nB`, `wA`, `wB`), in each: the readings, the state of the memory before and after with all pairs, all 16 answers before and after, the status, the logs of the output and the claim for training. In the root: the passport of the preparation with the fingerprints of all files, the file of the only difference between the arms, the summary comparison and both reports.

There was one launch, with my own command, without a queue and waiting: the preparation, the build 14.9 s, four arms 0.5–2.5 s each, the comparison 0.25 s. No temporary files were created outside the directory of the experiment; there is nothing to delete except the empty claim file of the failed check; it is deleted, and the reason is kept in `claim-history.json` next to the host.

## What the experiment did not prove

The accuracy 0.750 and 0.4375 is the correctness of the compact code of the next node on 16 requests and neither the compilability of a program nor the semantic correctness of a free C# answer. For English, Russian, Hebrew, Spanish, for SQL without a C# tree and for an ordinary order of words the experiment establishes nothing.

An open question: the acceleration of the facade `SemanticCompilerFacade.TrainStructuralKnn` was not checked: it calls the same collection of features but will require a separate passing of the cache; this is not a regression but an unchecked area.

The time of one cold launch per arm is not a stable acceleration; only the saving of allocations is reliable.

## About Git

I did not commit and did not merge. The branch stays the same as before, `codex/dpo-implementation`. The host of the experiment and its results lie on the disk untracked. The product code was not changed: the source was read only from the pinned state through `git show`.

I wrote out a candidate: `candidate-fix.md` in the directory of the results and a record in the summary list of changes; a saving of 93.6% with a proven equivalence deserves this.

## What is next

According to the card's route, the next experiment is "the mark of the protection from a null reference" (number 35 in the index). It waits for your word.
