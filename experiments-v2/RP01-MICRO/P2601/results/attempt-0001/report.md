# The ordinal number of a token instead of a character position turns a trained structural memory into one constant answer

Domain (the subject topic of the training): a programming language, the recognition of the structure of C#: given one place in the code, name the kind of the next node of the parse tree (the check profile D02).
Executor: Claude Opus 5 (`claude-opus-5`), the default session model, without switching.
Checker: the check was not performed. A separate independent checker was not assigned; a self-check is not an independent check.
execution_status: **COMPLETED**. Both arms went through the whole assigned chain to the end, exit code 0, refused rows of the panel 0.
learning_validity: **VALID_FOR_NAMED_UNIT**. The unit is a trained memory of structural vectors (a nearest-neighbour predictor by the structural features of nodes, the number of neighbours 1). The raw data before and after: [the panel before any training](before.json), [two trainings](arms.json), [the panel after the training](after.json). Before the training there is no memory and the right answers are 0 of 40 in both arms; after the training the right-hand arm gives 39 of 40. This is an acquired behaviour and not a retained one.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC** on two indicators: the correctness of the chosen node (2 of 40 against 40 of 40) and the correctness of the actually predicted next structural kind (2 of 40 against 39 of 40).
Sources: the passport is the block of the primary experiment of the card "Real AST coordinates and structural features" (`docs/plans/replanning-possible-diffs/experimets/cards/P26-structural-features.md`), the subcase "the matching of tokenizer positions with the nodes of the parse tree"; the set M-CODE is from the document of sets `docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md`; the command is `pwsh -NoProfile -File .../P2601/Run-Experiment.ps1`; [the reference of the boundaries](gold-oracle.json), [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [fingerprints of the inputs](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [time](timing.json), [the run log](run.log). The actual snapshot of the repository is `e9e491d009`.

## The hypothesis

The trained structural memory answers the question "which kind of node goes next" and does this by the features of one node of the parse tree. The node is chosen by a position in the text. The position comes from the tokenizer. The statement being checked was: if the ordinal number of a token is put in as a character offset, another node is chosen, and the trained memory gives another, wrong, answer. It was checked separately whether a non-ASCII text adds an error.

## What was changed

One factor: the conversion of the position of a token into a position inside the source text before the choice of the node.

**Arm A**: the ordinal number of the token is put in directly as a character offset. **Arm B**: the decoded segment of the previous tokens is accumulated, and its length in characters is taken as the offset. Further both arms do literally one and the same: they take the node by the offset (`FindToken(позиция).Parent`, the argument is the position), receive a structural vector from the product feature extractor (`12.SemanticCompiler/Prediction/StructuralKnn.cs`, the method `StructuralVectorExtractor.Extract`, lines 95–156) and query the trained memory through the product predictor (the same file, the method `StructuralKnnPredictor.Predict`, lines 207–224).

There are no copies of product algorithms in the experiment: the feature extractor, the predictor and the tokenizer (`01.Tokenizer/BpeTokenizer.cs`) are real product objects. The host of the experiment prepares the data, converts the positions and records the observations.

One forced difference from the product call is named directly. The product method `StructuralKnnPredictor.TrainFromSource` **clears** the memory at every call, therefore it cannot be trained on two files in a row. The pairs are collected over both files and supplied by one call of `Train`, exactly as the product itself does it in `12.SemanticCompiler/SemanticCompilerFacade.cs`, the method `TrainStructuralKnn`, lines 256–279. There is one difference from the product loop: the product uses an inner helper for sibling nodes (`SiblingFeatureCache`), internal to the assembly, and the experiment uses the public overload `Extract(узел, номер файла)` (the arguments are the node and the file number) without it. The comment of the product (lines 82–94) asserts that the vector received in this way is identical; in this experiment such an identity was not checked anew, a standing check for it lies in `Tests/StructuralSiblingCacheTests.cs` and was not launched here.

The comparison with the design snapshot named by the passport (`6e58d068db`): all 3 product files used matched it byte for byte, divergences 0 ([comparison](source-snapshot-compare.json)).

## What it was checked on

The training is two files of the set M-CODE verbatim: `LoopSeed` (four methods with counting loops) and `GuardSeed` (four methods with an input check). The control copy of every file receives exactly the comment `// ё🙂` with a line ending, inserted at the start of the class body; the code of the methods is not touched. The comment takes 7 characters and 10 bytes: it is exactly this divergence of characters and bytes that creates the non-ASCII case.

The panel is assigned on the body of Loop, therefore two versions of the file `LoopSeed` are queried: the original one (ordinary characters) and the control copy (non-ASCII). The body is everything between the curly braces of the class declaration. The first 20 tokens whose reference offset falls into this body are taken: 20 requests per version, 40 per arm, 80 in all.

The reference of the boundaries is computed by parsing and by the arithmetic of the encoding and not by the model. The byte offset of a token is converted into a character position by the table of UTF-8 character boundaries; by this position the reference node is taken, and the reference answer is the kind of the next node in the same traversal order in which the training pairs were collected. The reference is not put into the answer of the model: the forecast always returns `Predict`. It was checked before the panel: the tokenizer restores both versions of the text byte for byte, and the sum of the bytes of the tokens equals the length of the file.

There is one tokenizer for both arms, therefore it is not a factor: a vocabulary of 320 was requested, 316 tokens were received, that is, 60 merges. The merges are essential here: it is exactly because of them that the ordinal number of a token stops matching the character offset even on ordinary characters.

| Budget | Assigned | Actually |
|---|---:|---:|
| Trainings of the memory | 2 | 2 |
| Vectors from the file `LoopSeed` | ≤ 640 | 70 |
| Vectors from the file `GuardSeed` | ≤ 640 | 50 |
| Presentations in total over the two arms | ≤ 2560 | 240 |
| Requests to the trained memory per arm | 40 | 40 |
| Requests to the trained memory in all | 80 | 80 |
| Observations with an empty memory (counted separately) | — | 80 |
| Repeats of the run | 0 | 0 |

Above the named budget **one** operation was performed: the fit of the tokenizer. Without a trained vocabulary the position of a token has neither an ordinal number nor a decoded length. It is common for both arms, is not part of the comparison of A and B and is recorded as a separate row in the [counters](metrics.json).

## What was really trained

The memory of the unit was trained and not neural weights: the structural predictor has neither layers, nor an optimizer, nor a random number generator. The neural updates are 0, and this is not "there was no training": this is another kind of trainable object. Before the training every arm has 0 vectors; after it 120 vectors each (70 from the file with the loops, 50 from the file with the checks).

The input of both arms is identical: the fingerprint of the sequence of pairs matched (`d74696d5e0…`), the size of the memory is the same. So any difference of the answers is created only by the conversion of the position and not by a different training.

Before the training the memory is empty, and the predictor by its construction returns 0 without computing distances. This is an observation of the infrastructure and not a forecast of a trained unit; the right answers are 0 of 40 in every arm. After the training the right-hand arm answers right 39 times of 40: the behaviour is acquired.

## What came out

### 1. The summary table

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Rightly chosen node, of 40 | — | 2 | — | 40 | The main difference of the factor: +38 |
| Right forecasts of the next kind, of 40 | 0 | 2 | 0 | 39 | 37 cases acquired, 0 lost |
| Right forecasts, ordinary characters, of 20 | 0 | 1 | 0 | 19 | The error shows itself without non-ASCII too |
| Right forecasts, non-ASCII, of 20 | 0 | 1 | 0 | 20 | The comment `// ё🙂` did not throw the right-hand arm off |
| The offset matched the reference one, of 40 | — | 0 | — | 36 | For A not once; for B the 4 misses are analysed below |
| Different values in the answer, of 40 rows | — | 1 | — | 8 | A degenerated into a constant answer |
| Different kinds of the chosen node | — | 1 | — | 8 | A always took the class declaration |
| Exact hits into the memory (distance 0), of 40 | — | 40 | — | 40 | The same in both arms: what distinguishes them is not a hit but the correctness of the node |
| Vectors in the memory after the training | 0 | 120 | 0 | 120 | The training took place in both arms |

### 2. The left-hand arm degenerated into one constant answer

The offsets of the left-hand arm on the whole panel lie in the range 4–23, that is, inside the line `public class LoopSeed {`. Therefore all 40 times one and the same node is chosen, the class declaration, and all 40 times one and the same answer `75` (a method declaration) is given. The one constant answer matched the reference exactly once per version: on the first token of the body the reference node turned out to be the class declaration too. This is the control of a constant answer: it gives 2 of 40, the other 38 are misses.

### 3. There was no match on ordinary characters at all

The expectation "on ordinary characters the ordinal number and the offset match, and this is a negative control" was **not confirmed** on the assigned window: the matches are 0 of 20 in the version with ordinary characters too. The cause is measured: 60 merges of the vocabulary make the tokens longer than one byte, and already by the start of the class body the ordinal number 4 corresponds to the character position 23. The match would hold only for the very first tokens of the file, before the divergence accumulates, and the assigned window begins after them.

### 4. Non-ASCII adds a second, smaller error, and it touches the right-hand arm

In the version with the comment `// ё🙂` 4 token boundaries fall **inside a character**: the letter «ё» takes 2 bytes, the smiley 4. On these four rows the accumulated decoded segment of the right-hand arm differs from the reference position by one character (the reference 27, 28, 28, 28 against the received 28, 29, 29, 29). The cause: the decoding of a fragment of a character gives one replacement character instead of a part of the character.

The answer did not change from this: all four positions stayed inside one and the same node (`int` of the declaration `Start`, its leading comment is part of the full span of the token), therefore the chosen node is right 20 of 20 and the forecast is right 20 of 20. This is a measured inaccuracy of the "corrected" side and not its failure; on this text it had no consequences.

### 5. The only miss of the right-hand arm is a collision in the memory itself and not in the position

Row 18 of the version with ordinary characters, the token ` for`, offset 64. The node is chosen rightly: this is the body of the method `A`. The reference answer is the loop statement (`11`), and the memory returned the return statement (`5`). The distance to the nearest neighbour is 0, that is, the memory has a record with an **identical** structural vector and another continuation: the body of the method `Start` and the body of the method `A` are described by the same set of features (the kind of the node, three parents, the place among the siblings, the number of siblings, the depth, the role), while different nodes follow them. With one neighbour the record that was inserted earlier wins, the body of `Start`. This is a limitation of the set of features itself and not of the conversion of positions; the passport itself singles such cases out into separate subcases.

### 6. Expenses

| Quantity | Left-hand arm A | Right-hand arm B | Difference |
|---|---:|---:|---:|
| Time of training the memory, ms | 0.2113 | 0.0130 | the first in order is more expensive |
| Allocated at the training, bytes | 2 944 | 2 944 | 0 |
| Time of the panel of 40 requests, ms | 107.9249 | 2.8763 | the first in order is more expensive |
| Allocated on the panel, bytes | 202 784 | 203 240 | +456 (+0.22 %) |

The order is always A, then B; the first arm carries the one-time preparation of the runtime. Therefore the difference in time is **not declared** to be caused by the factor; the comparable quantity here is the allocations, and they are practically equal. The fit of the tokenizer took 154.2895 ms. The processor time of the whole process is 953.125 ms, the accumulated peak of the working set 49 541 120 bytes. The build 22.2608782 s, the run 6.0369592 s, 28.2978374 s in all with the limits 600 / 900 / 1800 s.

The shape of the model: there are no layers, this is not applicable, what is trained here has a list of vectors instead of weights. The architecture levels Unit/Flow are not involved: the predictor is called directly as a component, there are no wrappers of the level of a logical unit, a flow or an orchestrator on this path.

## The gains and the deteriorations

The useful measured improvements of the right-hand arm over the left-hand one: the rightly chosen node 40 of 40 against 2 of 40 (+38), the right forecasts 39 of 40 against 2 of 40 (37 cases acquired, 0 lost), the diversity of the answer 8 different values against one constant value. On the non-ASCII version the right-hand arm gave 20 of 20.

The deteriorations and unpleasant facts next to it:

1. The right-hand arm is wrong on one of the 40 cases, and this error is not cured by positions: two different method bodies have an identical structural vector.
2. The accumulated decoded segment differs from the reference position by one character on 4 rows of 40. Here this did not change the answer, but it is not an exact way of converting positions.
3. Exact hits into the memory are 40 of 40 for **both** arms. The indicator "hit the memory" is not able to distinguish the arms: the left-hand arm also hits exactly, only into a wrong record.
4. The allocations of the panel are 456 bytes larger in the right-hand arm.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the assigned set and the assigned panel putting the ordinal number of a token in place of a character offset chooses another node of the parse tree in 38 cases of 40 and brings the actual forecast of the next structural kind down from 39 to 2 of 40. Both arms are trained on an identical input with a matching fingerprint, therefore the difference is created only by the conversion of the position. The training took place: from an empty memory and 0 right answers to 120 vectors and 39 right answers after it.

**What the measurement does not prove and did not measure.** The panel is built on a file that is part of the training: the right answers are received by an exact hit into the memory (distance 0 in all 40 rows) and not by a generalization to an unseen structure; a leak of an exact memory is not excluded here but is present deliberately and is counted separately. An independent held-out exam is not assigned by this setup and was not performed. The behaviour on files larger than the assigned two, on vocabularies of another size and on other non-ASCII texts was not checked. The identity of the vector with the inner helper for siblings and without it is taken from a comment of the product and was not checked anew. The difference in time was received at the fixed order A, then B, and is not declared to be caused by the factor. The one constant answer of the left-hand arm matched the reference 2 times: this is an accidental match and not a remnant of a skill.

**A separate honest limit regarding the product.** In the present code there is **no such** conversion of positions at all: the product consumer (`12.SemanticCompiler/SemanticCompilerFacade.cs`, lines 359–365) goes through the nodes of the tree directly and calls `PredictFromNode(узел)` (the argument is the node), and the tokenizer is not part of this path. So the measured breakage is not a found defect of working code but a measured price of an error that will be made by the first one who links the tokenizer with this predictor. Therefore the candidates below are preventive.

The exact source methods and the proposed candidates for Luba's decision (the main code is not changed automatically):

1. `12.SemanticCompiler/Prediction/StructuralKnn.cs`, the class `StructuralKnnPredictor`. Now it has an entry by a node (`PredictFromNode`) and has no entry by a position, therefore every caller invents the way of conversion on its own. The candidate: to add a single permitted entry by the position of a token that converts the token number into a character position by itself through the decoded segment, and to forbid explicitly in the description the substitution of an ordinal number. The measured price of the absence of such an entry is 2 right answers of 40 instead of 39.
2. `01.Tokenizer/BpeTokenizer.cs`, the methods `Encode` (lines 125–135) and `Decode` (lines 139–144). Now the tokenizer returns only a list of numbers and does not report which segment of the text corresponds to every token; a single token cannot be decoded in the general case: a fragment of a character turns into a replacement character, and it is exactly from here that the divergence by one character on 4 rows of 40 comes. The candidate: to return together with the tokens their byte boundaries (they accumulate in `Encode` for free) and to convert a byte boundary into a character one by the table of character boundaries and not by decoding a fragment.
3. `12.SemanticCompiler/Prediction/StructuralKnn.cs`, the method `StructuralVector.DistanceTo` (lines 27–35) in conjunction with the set of features. The body of the method `Start` and the body of the method `A` give an identical vector, therefore with one neighbour the answer is decided by the insertion order and not by the meaning. This is exactly what the neighbouring subcases of the same card check (the feature of the parent, the feature of the scope, the feature of the number of siblings); no separate transfer is proposed based on the results of this experiment, except for an explicit record in the reports that a match of vectors is resolved by the insertion order.

The raw data: [the fingerprints of the inputs and sources](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the independent reference of the boundaries](gold-oracle.json), [the panel before any training](before.json), [two trainings](arms.json), [the panel after the training](after.json), [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [final status](status.json), [the vocabulary of the tokenizer](tokenizer.json), [the build log](build.log), [the run log](run.log), [the console transcript](console-transcript.log), [time](timing.json). The input files of the set lie nearby in the folder `fixtures`.

## The binding of the launch and waiting tool

The launch tool was chosen before the command was issued, according to the schema of the available tools of the current environment: a synchronous launch of the PowerShell shell with a documented limit of 600 s for one call. This limit is sufficient with a large margin: the assigned limits of the experiment are 600 s for the build and 900 s for the run, actually 22.3 s and 6.0 s. The command was issued once, there are no repeats; the exit code was read from the same call (`0`). The claim for exclusive execution was created before the first access to the tokenizer and the memory (`execution.claim`) and was kept.

## The clarification of 29 October 2026: the contract of coordinates and exact UTF-16 positions

What is clarified is the row "The offset matched the reference one: 36 of 40" and item 2 of the list of deteriorations. The four divergences from section 4 are analysed in a targeted way and corrected at the level of **the way of converting coordinates**, on the already saved data: without a new training, without a fit of the tokenizer and without accesses to the model.

Why the check by the node did not show this error. The choice of the node goes through `FindToken(позиция)` (the argument is the position), and this search works over the full span of a token, which includes the leading comment too. The coordinate that had shifted by one character stayed inside the same token, therefore the column "the node matched" honestly showed 40 of 40, while the error lived only in the coordinate itself. Hence the rule: **an exact coordinate and the chosen node are two different checks**, and they must not be reduced to one indicator.

What the way of conversion is replaced by. The correspondence "a range of bytes → the start in UTF-16" is built in one pass over the whole source text: every byte of a character is given the number of the UTF-16 unit with which this character begins. The original splitting into tokens is not touched. The forbidden way "decode the first `i` tokens and take the length" is not used as a universal map; it is reproduced separately only as a counterexample and matched the saved values of the right-hand arm on 40 rows of 40, which confirms that it is the source of the shift.

The contract of coordinates: a token boundary inside a multibyte character is mapped to the start of the containing character; the end of the text equals the length of the whole text in UTF-16 units; a combining mark is a separate character, and the number of a visible sign is not mixed with the UTF-16 offset; an invalid encoding receives an explicit diagnostic refusal with the number of the bad byte and not a substitution of a replacement character.

| Token of the control copy | Byte | It was | It became | Reference |
|---:|---:|---:|---:|---:|
| 9 | 28 | 28 | **27** | 27 |
| 11 | 30 | 29 | **28** | 28 |
| 12 | 31 | 29 | **28** | 28 |
| 13 | 32 | 29 | **28** | 28 |

| What is checked on the former 40 rows | It was | It became |
|---|---:|---:|
| The exact offset matched the reference | 36 of 40 | **40 of 40** |
| The node matched the reference one (kind, start, length) | 40 of 40 | **40 of 40** |
| The given answer is right | 39 of 40 | **39 of 40** |

4 of 4 are corrected, 0 broken. The boundary panel of seven cases (Latin letters, Cyrillic letters, an emoji with a surrogate pair, a combining mark, a line ending of two characters, the start and the end of a node boundary, a string without a final line ending) matched the expected one 7 of 7. Three probes of an invalid encoding received an explicit refusal.

What this does **not** cancel: the only wrong answer of the right-hand arm stays wrong and is caused by the match of the structural vectors of two method bodies and not by the coordinates; the conclusions of sections 1–6 are preserved. What this **narrows**: the former "36 of 40" belonged to the way of conversion through the decoded segment and was not a property of the panel itself; an exact conversion on the same data gives 40 of 40.

The limit. The native representation of coordinates in the code **did not change**: this is a contract proof of the way of conversion on the saved rows and not an edit of a product or experimental mechanism. The preservation of the node is proven by a comparison of two already saved records of the parsing; the preservation of the answer is a conclusion from the invariance of the node and of the memory and not a new run of the predictor.

The full analysis with the tables, the boundary panel and the limits of the conclusion: [the contract of coordinates](utf16-offset-contract-2026-10-29-srcbef36c0b.md). The scripts and logs: [the evidence of the work](../../../../_runners/R29-AUDIT-R6-attempt-0001/).
