# The prediction of the ninety-sixth experiment before the run

Recorded **before the first build and before the first access to the trainable memory**, by the live
code of the product and not by a memory of past experiments. The passport is `P96-PRIMARY-01`,
the subcase "sequential against parallel alternatives" (P96.1 in the card),
the check profile "the sequence of actions of a unit and a flow" (D08 in the card),
the subject matter is orchestration.

## What I read in the live code before counting

1. **The execution of a unit ends synchronously.** `KnnLogicalUnit.ExecuteAsync`
   (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, lines 351-427) does not write `await`
   anywhere: it parses a text into tokens, builds a vector, searches for a neighbour and
   returns `Task.FromResult(...)` (line 420). That is, the whole work of a branch
   happens **before** the task appears, and the task is born already completed.
   This is the deciding detail of the mechanism: `Task.WhenAll` over two already completed
   tasks gives no simultaneity.
2. **Simultaneity can appear only from the thread pool.** Therefore arm B is
   built as it is usually written: `Task.Run` for each branch under a limiter
   of simultaneity of 2, then a joint waiting. This adds to each
   access of the flow two transitions into the thread pool, two task objects, an object
   of the joint waiting and waitings at the limiter.
3. **The work of one branch is tiny.** The index of neighbours holds eight vectors
   (`06.VectorSearch/HnswIndex.cs`), the width of the search is 32 against eight nodes, the number
   of neighbours 1, the width of the vector 64. These are units or tens of microseconds. The overhead
   of a transition into the thread pool is of the same order or greater.
4. **The vector of a lesson does not see the answer.** `Vectorize` (in the same place, lines 454-488) builds
   the vector only from the training text and the features of a lesson; the features are not passed into the request
   at all. So the sign of the supplier cannot influence the choice of the neighbour.
5. **The parsing of a text into tokens only reads.** `BpeTokenizer.Encode`
   (`01.Tokenizer/BpeTokenizer.cs`, lines 125-135) reads the table of merges and
   returns a new list; it does not change the fields. There is no parsing of source code (the very
   one that trained covertly in past experiments) in this chain at all.
6. **The search of a neighbour only reads.** `HnswIndex.Search` (lines 172-193) reads
   the entry point, the levels, the vectors and the graph; there is no writing into the fields.
7. **There is nothing to create an empty trained unit with.** The constructor of the memory is closed
   (line 81), only the training factory is given outside. So the cold observation
   is honestly expressed by a refusal of the branch "there is no trained instance" and not by a call
   of an invented empty memory.
8. **A record-answer cannot be trained by the overload by default.** The resolver of the policy
   of the ownership of an answer recognises as certainly unchangeable only a string, an enumeration,
   the simple types of the runtime and a closed list of value types
   (`21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs`, lines 267-296), and
   for any other type returns a named refusal (lines 232-248).
9. **The building of the index of neighbours rests on a source of randomness
   common for the whole process.** `private static readonly Random _rng`
   (`06.VectorSearch/HnswIndex.cs`, line 41) is used at the addition
   of vectors. The two memories are trained in one process and draw from one and the same
   source, therefore their graphs will be different, and the fingerprint of the graph is not obliged to be
   reproduced between runs.

## The prediction by items

| No. | Prediction | What refutes it |
|---|---|---|
| 1 | Cold right ones **0 of 4**, the code of the refusal `NO_TRAINED_UNIT`, accesses to the memory 0 | any right cold answer or a non-zero number of accesses |
| 2 | The overload of the training by default will refuse with the code `KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED` | a successful training without an explicit policy |
| 3 | Two receptions of a training, 16 lessons presented, each memory has 8 records of the index and 8 lessons in the map, the kind of the policy of ownership is `custom` | another number of records or another kind of the policy |
| 4 | Neural updates **0**: this unit has no weights and no optimiser | any non-zero number of updates |
| 5 | The examination: **4 of 4** in all three arms | 3 and fewer; the risk is named below |
| 6 | The controls of the preservation: **8 of 8** in all three arms, but this is an exact return of what was learned and not a generalisation | 7 and fewer |
| 7 | The threshold of degeneration: **2 of 4** on the examination, **4 of 8** on the controls | another layout of the labels on the panel |
| 8 | A trivial rule without a training: **4 of 4** and **8 of 8**, that is, **there is no growth of the accuracy above the untrained rule** | at least one error of the rule |
| 9 | The routes of both branches will match **12 of 12**, the supplier chosen is always `A`, lost branches 0, branches waited for 2 per access in all the schemes | a divergence of the routes or a lost branch |
| 10 | The greatest observed simultaneity: arm A **1**, arm B **2 at least once**, arm B after the correction **1** | arm B has a simultaneity of 1 in all 12 accesses (so the thread pool executed the branches in a row) |
| 11 | The allocations of memory: **B is greater than A** (I expect tens of kilobytes over 12 accesses); **B after the correction ≈ A** (within a few kilobytes) | B is not greater than A, or the correction did not return the allocations to the level of A |
| 12 | The median time of one access: **A < B** and **B after the correction ≈ A**. The full time of arm A will be overstated by the first compilation of the executable code, therefore by the full time arm B may look faster: this is an artefact of the order and not a speed-up | the median time of B is less than the median time of A |
| 13 | The fingerprints of the trained state (the vocabulary of pieces of words, the index of neighbours, the map of lessons, the inventory of the model) will match at all four points of the inventory: after the training and after each of the three arms | any divergence of a fingerprint after an arm |
| 14 | The fingerprint of a twin vocabulary before and after twelve parsings of a text will match: the parsing of a text into tokens is not a training | a divergence of the fingerprint |

## The main substantive forecast

A parallel reading of two trained alternatives **will not speed up** this work and
will cost more in allocations of memory, because the execution of a unit ends
synchronously, and the work of one branch is less than the overhead of a transition into the thread pool.
The passport directly permits such an outcome: "Small synchronous Units may not
speed up, a negative outcome is admissible". The useful measured result will be
not a speed-up but **the correction**: the same contract "we wait for both branches" and the same
resolving choice with the transition into the thread pool taken off must return the allocations
of memory and the median time to the level of the sequential scheme.

## The named risks of this prediction

- **Item 5 may not agree.** The vector is built by counters of tokens over 32 cells
  with a remainder of the division (line 465), that is, collisions of cells are possible.
  If an examination task falls nearer to a lesson of another route, it will be 3 of 4.
- **Item 10 may not agree towards "1"**: the thread pool has the right to execute both
  works in a row, and then the simultaneity will be measured as 1. This is not an error of the experiment
  but a measured fact that "in parallel" does not mean "at the same time".
- **Item 12 is checked more weakly than the others**: there is one run, the order of the arms is pinned,
  the cost of the first compilation of the executable code is not subtracted. Therefore the conclusion on
  the time will be made by the median time of an access and not by the full time
  of an arm, and it will remain an observation without an established causality all the same.
- **Item 13 refers to the state of the memory and not to the graph between runs**:
  the source of randomness common for the process (line 41) makes the fingerprint of the graph
  irreproducible between starts. Inside one run this does not hinder.
