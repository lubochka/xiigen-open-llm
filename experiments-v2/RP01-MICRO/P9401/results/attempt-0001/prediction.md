# The prediction before the run: the ninety-fourth experiment

The passport: `P94-PRIMARY-01`, the subcase "many→many by the cardinality of the set" (designated in
the card as P94.1). The file is recorded **before the first build and before the first call to
the trainable unit**. All the numbers below are computed by reading the live code of the working
tree and not from memory and not from past experiments.

The current block of the passport does not assign a check profile: it lists
the applicable subcases for each profile but pins none. Judging by the assigned
data ("a request of two words → two typed references to abilities") the nearest
applicable profile is "The choice of an intention and a route" (the section D07 of the card,
the subject matter is orchestration). **This is my classification as the executor and not
an assignment of the passport**, and in the report it will be named in the same way.

## What exactly I read before calculating

| File and lines | Deciding detail of the mechanism |
|---|---|
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:120-154` | in the overload of the training without a policy of the ownership of an answer the policy is taken by the resolver by default |
| `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs:232-248, 267-296` | the resolver by default **refuses** on any type of an answer outside the closed list of unchangeable ones |
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:454-488` | the vector is built only from the training text and the features of a lesson; **the answer of a lesson is not part of the vector** |
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:189` | the number of neighbours is clamped: `max(1, min(k, number of lessons))` |
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:250-252` | inside the training of the unit **a real** vocabulary of pieces of words is trained, the volume of the vocabulary is 320 |
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:376-379` | what is given outside is the answer of **only the nearest** neighbour, whole, as it is saved |
| `01.Tokenizer/RegexSplitter.cs:17` | the words are divided with **a leading space**: "review" and " review" are different pieces |
| `01.Tokenizer/BpeTokenizer.cs:125-135, 653-659` | the parsing of a text into tokens only reads the learned merges; **there is no training inside the parsing** |
| `06.VectorSearch/HnswIndex.cs:41, 370-376` | the levels of the nodes are taken from **a common static uninitialised** source of randomness |
| `06.VectorSearch/HnswIndex.cs:146-163, 189` | at the addition a node is connected with all the reachable ones, the limit of neighbours on the lower layer is 16 |
| `00.Core/LogicalContracts.cs:50` | the flag "apply the threshold of the confidence" is on by default |

## Separately about the remark on a hidden training inside the parsing

The warning about the chain "the parsing of a source → the prediction of kinds → the setting
of a grammar filter → the training of the grammar filter" **does not refer** to my chain,
**and this is checked and not supposed**: in my path there is neither a parsing
of source code nor a grammar filter. My path is exactly this:
the training of the unit of the nearest neighbours, inside it the training of the vocabulary of pieces of words and
the building of the index of neighbours; then for each question only a reading: the parsing of a text
into tokens reads the learned merges (`BpeTokenizer.cs:653-659`: it passes over
the dictionary of merges and writes nothing into it), the search of a neighbour does not change the graph
(`HnswIndex.cs:172-193`: only a reading of the vectors and the links).

**But there is a training in my chain all the same, and I consider it a training and not
a preparation of inputs:** the call of the training of the unit trains inside itself the vocabulary
of pieces of words on the training text. That is, "I only prepared the tokenizer" would
be a wrong wording. In the budget these are two real trainings (one per
arm), eight lesson intakes.

## The predictions, each with a condition of refutation

**1. A training without an explicit policy of the ownership of an answer will refuse.** The answer of a lesson is
a typed set of references, that is, a record with a nested array, and not a string and
not a number. So the resolver by default will return a refusal with the code
`KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED`, and the training will stop **earlier**
than the first row of the set is read. Therefore I must call the overload with an explicit
policy and to assemble it by a copying function that copies both the upper record
and the nested array. In the manifest of the trained model this will be visible as
`knn-answer-snapshot:custom`.
*Refutation:* if a training without a policy passes, the prediction is wrong.

**2. The number of neighbours will remain one, there will be four lessons.** The manifest of the model:
lessons 4, the width of the vector 64, neighbours 1, the threshold of the confidence 0.
*Refutation:* any other value in the manifest.

**3. The learned vocabulary of pieces of words will not reach the limit 320.** The training text is
four strings glued by a line feed. There are seven different pieces: `review`,
` and`, ` test`, the line feed, ` only`, `test`, `nothing`. For each
piece to become one token, not more than 25 merges are needed, and 64 are allowed, and the loop
of the training breaks off when there are no more pairs. So **each training piece
will become exactly one token**, and the final volume of the vocabulary will be between 274 and 281,
that is, less than 320.
*Refutation:* the volume of the vocabulary is exactly 320, or some training piece gives more
than one token.

**4. The search of a neighbour will be exact despite the uninitialised randomness.**
The source of randomness is common and static, therefore the levels of the nodes in arm A and in
arm B are certainly different. I assert that this does not influence the answer: on four
nodes the lower layer becomes a full graph (each addition searches for candidates
with a width of 64 and leaves up to 16 neighbours, that is, all of them), and the search goes with a width of 32 at
four nodes, that is, it visits everything. Ties are resolved by the ascending internal
number of the node.
*Refutation:* if at least one of the ten pairs "neighbour chosen, confidence"
diverges between the arms, the prediction is wrong and the assertion "the search of a neighbour
is frozen" collapses.

**5. Four questions of five are an exact return of a learned string and not a generalisation.**
The text of the question is literally equal to the training one, so the vector is the same, so the confidence
after a rounding to four digits will be exactly **1.0**, and the neighbour is this very lesson.
This must be called an exact return of the memory and not an ability.
*Refutation:* the confidence is not 1.0, or the neighbour is another one.

**6. The fifth question is the rearranged "test and review", it was not in the training.
I predict the neighbour "review and test" and a confidence of exactly 0.5774.** The calculation:
the rearranged text is divided into `test`, ` and`, ` review`; the first two are learned
pieces of one token each, and ` review` did not occur in the training text, and there is not a single
pair "space + r" in the corpus, therefore it will be tokenized into two tokens,
a separate space and the learned `review`. Four tokens in total, the length of the vector after
the normalisation gives a divisor of 2. The lesson "review and test" has three tokens, the divisor is
the root of three. There are two common tokens: `review` and ` and`. So the cosine equals
2 / (2 · √3) = 0.5774. "review only" and "test only" have one common token, the cosine is
1 / (2 · √2) = 0.3536 for each. "nothing" has no common ones, the cosine is 0.
*An honest reservation:* the token tier of the vector has 32 cells, the number of a cell is the remainder of
the token number. The token of a single space (number 32) falls into the zeroth cell, and
the token number 256, the very first learned merge, would also fall there. If
one of the four tokens taking part turns out to be exactly the 256th, the number will shift;
the order of the neighbours should survive in this case, because two common cells
outweigh.
*Refutation:* the neighbour is not "review and test", or the confidence is outside 0.55–0.59.

**7. The accuracy by a match of the whole set: arm A will give 3 of 5, arm B 5 of 5.**
The references: both abilities, only review, only test, an empty set, both abilities.
Arm A keeps only the first reference, therefore on the two questions where the reference consists of two
references the set will not match. Arm B keeps the whole set ordered by
a stable identifier, therefore it will match everywhere.
By separate references: there are 6 expected references in all; arm A will return 4 of 6 with a precision of
4 of 4, arm B 6 of 6 with a precision of 6 of 6.
Calls of the registered nodes: arm A 4, arm B 6; 10 in total against
the card's ceiling of 16.
*Refutation:* any other pair of numbers.

**8. The threshold of degeneration of this panel is 2 of 5, and it is next to each number.**
The best constant answer is "always both abilities", it is right on 2 questions of 5
(the first and the fifth). The constants "only review", "only test" and "an empty set"
give 1 of 5 each. So arm B (5 of 5) exceeds the threshold with confidence, and arm A
(3 of 5) exceeds it by only one question, and this must be said directly and not
hidden behind the words "also better than random".
At the level of separate references the constant answer "always both references" gives a recall of
6 of 6 with a precision of 6 of 8, that is, the recall by itself proves nothing
here.

**9. A trivial deterministic rule gives exactly as many as
arm B, and by this devalues the "victory" of arm B as a proof of a training.**
A rule of two key words, "there is the word review → add the reference to review;
there is the word test → add the reference to test", gives 5 of 5 on this panel, including
the rearranged fifth question, and it needs no training. Therefore I declare
in advance: **5 of 5 in arm B is not a proof of a learned ability.**
The panel cannot distinguish this. What the panel can show is a narrow thing: with
the very same learned search and the very same memory arm A falls to 3 of 5,
so what is lost is exactly the keeping and the delivery of the set and not the ability to find a lesson.
Exactly this is the hypothesis of the passport being checked.
*The refutation of this reservation:* if there were a question on the panel where the key words
give a wrong set, the rule would lose; there are no such questions in the assigned
set.

**10. The cold state is five observations "there is no trained unit".** An empty
training is forbidden by the product contract itself (the code of the refusal
`TRAINING_EXAMPLES_REQUIRED`), the card forbids a fake empty unit.
So before the registration of the trained unit in the host of the experiment the consumer will return
"there is no trained unit" to all five questions: 0 of 5 in both arms. The transition
will be 0 → 3 in arm A and 0 → 5 in arm B, that is, not "zero into zero".

**11. There will not be a single warning about the confidence.** The threshold of the confidence under
the passport is 0, the flag "apply the threshold" is on by default, and a confidence below
zero is impossible. So the array of warnings is empty in all ten answers.
*Refutation:* a non-empty array of warnings.

**12. There is exactly one reference to evidence in each answer.** With one neighbour
the list of hits is of one element, the lessons' own references to
evidence are empty, so one identifier will remain in the answer, the number
of the lesson chosen. I will pass the subject labels of a lesson empty, therefore
the common subject of the training of the unit will appear in the answer.

**13. The vocabulary of pieces of words will not change over the time of the ten questions.** I will check this
by the fingerprint of the state of a twin vocabulary trained on the same text: the fingerprint before
the questions and after the questions must match. This is exactly the required proof
that what is frozen is exactly what I call frozen.

## What this prediction certainly does not promise

It does not promise that the unit "learned to understand" something; it promises the concrete
numbers of a concrete mechanism. It does not promise a match of the time and of the memory:
the source of randomness in the index of neighbours is common, the order of building influences the graph, and
I record the cost as an observation without a proved reason. It says
nothing about the two other subcases of the card (a typed fan-out
and a fan-in with an ambiguity): they are not assigned.
