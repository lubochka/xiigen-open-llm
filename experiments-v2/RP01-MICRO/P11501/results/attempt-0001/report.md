# P115-PRIMARY-01: the statistics of the trained corpus are computed once and not for every candidate

Domain: documentation (the facts of one project). Executor: the default model of the current session.
The checker: an independent check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is AgentInfrastructure.Logical.TransformerEmbeddingKnnLogicalUnit<string>; the fingerprint of the state before the correction 4c879bba68018efbf523de417316ee7265033169bc0e79fbb6c5a3299ac3c01b, after 9571a635315f7c51cb754cbb6ba5984867a23bb64b69f6ee35f31c8ddba8641b.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC.
Sources: the passport of the card of experiment 115; the raw data in this directory; the entry command is the experiment's own runner file.

## What was changed

The single factor: where the statistics of the corpus for the word part of the score are taken from.
The source code is `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, the private methods `ScoreCandidates` and `ComputeBm25LikeScore`. Today the mean length of a document (line 368) and the document frequency for every word of the request (line 377) are recomputed INSIDE the score of every candidate, that is, the whole corpus is stemmed anew as many times as the request has candidates and matched words.
Arm A is the original sequence of calls. Arm B is the same sequence, but the mean length and the document frequency are read from one unchangeable snapshot per version of the corpus. The edit lives only in the experimental copy `src/Bm25StatisticsCopy.cs`; the product code and the product tests were not changed by a single byte.
The lesson writes the skill through the real product trainer `TransformerEmbeddingKnnLogicalUnit<string>.Train`, it is read by the ordinary product reader `ExecuteAsync`.

## What it was checked on

The set DOC-FACT: four facts of the project Cedar for the training, four held-out questions for the exam. The training synonym questions did not get into the text of the corpus, therefore the exam stayed held out.
Two common training sessions of four lessons each: presentations assigned 8, actual 8.
Requests assigned 18, actual within the budget 18 (cold 4, through the product reader on the trained start 4, by the arms 10).
Beyond the budget 6 readings of the arms were performed: this is a check of the retention of the three other facts right after the correction, before any restoration. They are listed separately and were not included in the comparison of the price.
The encoder is frozen: steps on the weights 0, the fingerprint of the weights before 7c3a241336a9af4f0a532dceaa96b53722a6df1a365fe6d27b1d3b42ceb86b97, after 7c3a241336a9af4f0a532dceaa96b53722a6df1a365fe6d27b1d3b42ceb86b97, matched: True.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Stemmings of the text, 4 warm requests | not measured | 156 | not measured | 4 | -152; the arm with the snapshot is cheaper 39 times |
| Characters of the text looked through, 4 requests | not measured | 1988 | not measured | 88 | -1900 |
| Bytes allocated, 4 requests | not measured | 159344 | not measured | 28336 | -131008 |
| Time, milliseconds, 4 requests | not measured | 14.2165 | not measured | 1.0302 | -13.1863 |
| The fused scores of the candidates match | not measured | — | not measured | — | True; the largest divergence 0 |
| The order of the candidates matches | not measured | — | not measured | — | True on 16 comparisons |
| Layers of the model, trainable | 1 | 1 | 1 | 1 | trainable 0: the encoder is frozen |
| Levels of the unit and the flow | 1 / 0 | 1 / 0 | 1 / 0 | 1 / 0 | the depth of the execution 1 |

The cold price of the snapshot (once per version of the corpus): stemmings 4, bytes allocated 6800, time 10.0631 milliseconds. Arm A has no such preparation, therefore it is recorded as a separate line and not hidden in a warm request.
The peak of the working set of the process: 48275456 bytes. The limit of the resolution of the timer: 100 nanoseconds.

### The actual answers of the short panel

| Question | Reference | Answer of arm A | Answer of arm B | Right |
|---|---|---|---|---|
| Who owns Cedar? | Dana | C# | C# | no |
| What is Cedar status? | approved | approved | approved | yes |
| When is Cedar released? | Friday | Dana | Dana | no |
| What language does Cedar use? | C# | C# | C# | yes |
| What is Cedar status? (after the correction) | cancelled | cancelled | cancelled | yes |

The answers of the real product reader `ExecuteAsync` on the trained start (four calls of the budget) matched the arms row for row: `Who owns Cedar?` → `C#` with the reference `Dana` (confidence 0.92); `What is Cedar status?` → `approved` (0.93); `When is Cedar released?` → `Dana` with the reference `Friday` (0.92); `What language does Cedar use?` → `C#` (0.91). That is, the accuracy of the held-out exam of this mechanism on a corpus of four documents is 2 right of 4, and it is the same in both arms. This is a property of the mechanism itself of searching by close vectors with a frozen encoder and not a consequence of the factor being checked; the factor does not influence the answer at all.

The blind evaluation: right ones 10 of 20, the accuracy 0.5. The threshold of degeneration: a constant answerer "C#" closes 5 rows of 20, the share 0.25. Above the threshold: True. The input record of the blind evaluator physically contains neither the name of the arm, nor the name of the damage, nor the expected outcome. The accuracy 0.5 here is the very same share 2 of 4, computed over all twenty presentations of both arms and both versions of the corpus; it is not a claim of an improvement.

## The legitimacy of the update of the statistics

After the correction of the state both reading checks must see the new content. The old target returned in arm A: False; in arm B: False.
The honest receipt of the statistics is accepted: True. A control copy of the receipt that declares a new version of the corpus with the former statistics is accepted: False. Rejected with an EQUAL number of documents: True.
The mean length of a document changed between the versions: False. The document frequency changed: False.
This is an honest and important result: the correction changed only the answer of the lesson, the texts of the documents stayed the former ones, therefore there is NO contrast of staleness by the mean length and the document frequency. The legitimacy of the update rests here on the fingerprint of the content of the corpus and the version of the snapshot and not on an invented new frequency. A third training session for the sake of the contrast was not added.
Refusals of the checker for the control copy: 2. The first refusal: the fingerprint of the content of the corpus in the receipt (3dcd8958c4b3) does not match the one recomputed from the real corpus (7732465d27b0)

## The retention of the former skill

The check was performed right after the intervention, before any restoration of the initial state.

| Question | Reference | Answer before the correction | Answer of A after | Answer of B after | Matched the reference | Changed because of the correction |
|---|---|---|---|---|---|---|
| Who owns Cedar? | Dana | C# | C# | C# | no | no |
| When is Cedar released? | Friday | Dana | Dana | Dana | no | no |
| What language does Cedar use? | C# | C# | C# | C# | yes | no |

**How to read this.** The column "matched the reference" is the quality of the mechanism itself and not a consequence of the correction. The mechanism answered two of the three questions wrongly EVEN BEFORE the intervention: `Who owns Cedar?` gave `C#`, and `When is Cedar released?` gave `Dana`. After the correction of the state both give exactly the same answers, that is, the correction did NOT worsen any of the three other facts and did NOT erase them: not one answer changed. The corrected fact changed rightly at the same time, from `approved` to `cancelled`. The share of right answers over the whole panel stayed the former one: 2 of 4 before the correction and 2 of 4 after.

## The gains and the deteriorations

The gain: the arm with the snapshot performs 4 stemmings of the text against 156 of the source code on the same four requests, with matching scores and order of the candidates. This is a success on the axis "the preparatory work of the mechanism", in the domain "documentation".
The deterioration: the arm with the snapshot gets a one-time cold preparation per version of the corpus (4 stemmings) and the memory for the snapshot itself. On a corpus of four documents this pays off already with the first request, but on a corpus of one document and one candidate there may be no gain.
The accuracy of the exam was not changed by this factor and could not be: both arms choose one and the same winner. There is no claim of an improvement of the accuracy.

## The limit of the conclusion and the candidate of a change

The measurement proves: with matching scores, order and answer a one-time snapshot of the statistics of the corpus is cheaper than a recomputation for every candidate, and the binding of the snapshot to the fingerprint of the content of the corpus rejects statistics of a foreign version even with an equal number of documents.
The measurement does NOT prove: a gain on large corpora (four documents were checked), the cause of the difference in time (a short measurement, the just-in-time compilation and the order of the launch are not separated by a separate control), the behaviour on a change of the word-piece vocabulary or of the rules of normalizing the text (outside the assigned factor), and a use for the accuracy of the answer.
The candidate for a change, for the decision of Luba: in `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` move the mean length of a document and the document frequency out of `ComputeBm25LikeScore` into an unchangeable field of a snapshot filled in `Train` together with the memory of the examples, with a key of the fingerprint of the content of the corpus, the identifier of the word-piece vocabulary, the version of the rules of normalizing the text and the number of the revision. The main code is not changed automatically. No new launches were performed for the sake of the report.

**A separate observation that does not enter this factor.** The mechanism passes the held-out exam at 2 of 4: it leads the question about the owner away to the fact about the language, and the question about the release date to the fact about the owner. The cause is visible in the word score itself: the texts of the documents consist of two words, the requests of three or four, and after the stemming one common word of the question and of the needed document remains ("cedar"), which is in ALL four documents, therefore its contribution to the word score equals zero by the construction of the inverse document frequency. The choice is in fact decided by the vector and the pattern parts of the score of the frozen encoder. This is a property of the mechanism itself and of the assigned set and not a defect of the factor being checked; it is not repaired by this passport and is put here as a candidate for a separate row of the queue.

**A refinement of the text of 02.11.2026.** The text of the report is refined: the references and a column of correctness are added to the short panel, the answers before the correction are added to the table of retention with an explanation that two wrong answers were wrong even before the intervention, and a separate observation about the word score is added. The data and the experiment were not changed; the raw receipts, the metrics and the states stayed the former ones, no new launches and no new computations of fingerprints were performed.
