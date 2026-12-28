# P69-PRIMARY-01 (subcase 69.1): the truncation of a long document made four different sources indistinguishable for the search, but the learned answer did not change because of this

Domain: Documentation (the facts of the Cedar project). Executor: Opus 5 (`claude-opus-5`), the requested reasoning effort is the maximum.
Checker: the check was not performed (no independent check by a separate executor was carried out; the publication is performed by the parent).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the trainable question-answer memory (`KnnLogicalUnit<ContextQuestion,string>`, the name `p6901-doc-fact-qa`). The raw "before": there is no trained instance, a training on an empty set is rejected with the code `TRAINING_EXAMPLES_REQUIRED` (4 cold observations `NO_TRAINED_UNIT`). The raw "after": a reading of the memory on the exact training inputs is 4 of 4 at the confidence 1.0. This is an acquired skill and not a transition "zero to zero".
hypothesis_status: for the indicator "accuracy of the answer of the trained unit": NOT_SUPPORTED_IN_VALID_COMPARISON (not one of the 8 answers of the long base changed between the arms). For the indicator "number of distinguishable vectors of the documents": SUPPORTED_FOR_NAMED_METRIC (1 against 4).
Sources: the passport is the card of the experiment `docs/plans/replanning-possible-diffs/experimets/cards/P69-graphrag-context.md` (the fingerprint before and after the work matched: `76176eec8f823714a5ab6ec7ba4f073ecd99b725dc37ea492270d3fcfe1f248c`). The raw evidence is `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `step-journal.json`, `обратная-подстановка.txt` (the reverse substitution), `замороженное-предсказание.md` (the frozen prediction), four files of weights `weights-*.bin`, four files of the index `index-*.json`, the logs `build.out.txt` and `run.out.txt`. The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6901/Run-Experiment.ps1"`. The return codes of all the steps are 0. There were 0 neural updates (this is how the passport sets it), there were no errors of saving, there are no arms that were not performed.

## What was changed

One factor: the window of the embedding of a text. This is the place where a long document is truncated to the size of the window before it is turned into a vector. In the product the window is arranged so: the first N token codes are taken, the rest is thrown away silently. The place in the original code is the method of splitting a text into codes (`Tokenize`) in the embedding model (`05.Embeddings/EmbeddingModel.cs`, line 82):

    return toks.Count > _maxLen ? toks.Take(_maxLen).ToList() : toks;

The size of the window is set not here but at the consumer: the window equals "the smaller of 64 and the length of the context of the model" (`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, line 131). With a model with the context length 128 the window came out as 64 codes: this is measured and not assumed.

Arm A is the product behaviour verbatim: the first 64 codes. Arm B is the proposal under check: the first 32 codes plus the last 32 codes, that is, a head and a tail instead of a head alone.

The edit is made only in a narrow copy in the directory of the experiment (`src/ExperimentalEmbeddingWindowModel.cs`). The product code was not changed in a single file. The singleness of the factor is proven by machine: the launch script performed a reverse substitution (it took out the explanatory blocks, the counters of the control, the field of the choice of the arm and the method of the choice of the window, returned the name of the class and the name of the constructor, returned the expression of the window to the product form) and compared the result with the product file line by line. Exactly the named technical lines remained: the attachment of the product namespace `using Embeddings;` (it is needed for the common pooling of vectors `MeanPooling`) and the line of the namespace, plus four empty lines in place of the explanatory blocks that were taken out. There are no substantial differences besides the expression of the window (`обратная-подстановка.txt`).

Where a lesson writes the skill and who reads it. A lesson is written into the memory of the trainable question-answer unit: the four facts of the set DOC-FACT go into its own vocabulary of word pieces and into the index of neighbours. This memory is read by the same unit at every answer. The search of a document is performed by the native index of approximate neighbours (`HnswIndex`, parameters m=8, efConstruction=32, efSearch=16). The text of the found document is passed as a whole to the trained unit as context, and it is exactly this unit that gives out the answer. The reference was not substituted into the answer and was not extracted by parsing the text.

## What it was checked on

The set DOC-FACT is four facts of the Cedar project: the owner Dana, the status approved, the release Friday, the language C#. The training questions are short keys of a fact ("Cedar owner" and so on). The exam questions are separate ones, in a natural form ("Who owns Cedar?" and so on); they were not presented to the learner and did not get into the training text of the tokenizer (checked, the value `false` in `before.json`).

The initial state. One frozen model with the settings from the passport: the vocabulary 320, the context length 128, the hidden dimension 32, one layer, 4 query heads, 2 key and value heads, the size of the feed-forward layer 64. One starting initialization is shared by both arms; a constructor taking a seed was not provided for. One tokenizer BPE320, trained only on the training part.

The long base: four documents with an identical verbatim opening and a fact in the tail. The measured length of the common opening is 287 codes; the full lengths of the documents are 298, 300, 301 and 301 codes. The short base (a control without truncation): the same four facts separately, 12, 14, 15 and 15 codes, shorter than the window, therefore no truncation is applied to them in either arm.

The actual calls and the budget separately:

| What is counted | Plan of the passport | Actually | Remark |
|---|---:|---:|---|
| Training question-answer pairs | 4 | 4 | matched |
| Builds of an index over 4 documents | 2 | 4 | the 2 extra ones are the indexes of the short base; the eight answers on the short base cannot be obtained without indexes of their own, and the plan requires these eight answers |
| Answers in all | 24 | 24 | of them 4 are cold ones, observations without a trained instance, that is, there are 20 real calls to the trained unit |
| Searches | 16 | 16 | matched |

The extra operations beyond the plan: two index builds for the short base (listed above, not silently included in the main result). No other operations beyond the budget were performed: neither a warm-up, nor repeats, nor a reverse order of the arms, nor repeated runs.

The controls and the condition of an invalid start. The trained exact control gave 4 of 4 before the contrast: the start is valid. The common opening of 287 codes is greater than the window 64: arm A certainly does not see a single distinguishing code. The equality of the start: the fingerprint of the file of the weights and the digest of the values of the parameters matched for the control, for arm A, for arm B and after the whole work (the file `868ab14f884646c9…`, the digest `bb3d199e06cbf76a…`, 29 792 values of the parameters). The vectors of a request matched between the arms in both groups: the factor did not go beyond the truncation. The negative control is passed: on the short base the arms gave answers that are the same character by character.

The control of the fallback path of the embedding (added by the architect before the build and before the run). The fallback path of a zero vector did not fire even once: 0 for the documents and 0 for the requests in each of the four runs; the branch of the string hash, which is randomized per process, is also 0 of 0. So the vectors were given by the encoder and not by the fallback, and the conclusion about the cause is valid.

The retention of what was learned. The fingerprint of the manifest of the memory was taken right after every intervention, before any restoration, and matched the fingerprint right after the training (`1071bb5014518…` at all three points). Both arms worked with one and the same instance of the trained unit, there was no restoration at all.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Distinguishable vectors of documents, long base, of 4 | there is no unit | 1 | there is no unit | 4 | +3. The main measured result: with the truncation four different documents gave one and the same vector, head-tail separated them |
| Exact answers, long base, of 4 | there is no unit | 2 | there is no unit | 2 | 0. The answers matched character by character in all four questions |
| The right document found, long base, of 4 | there is no unit | 1 | there is no unit | 1 | 0. Distinguishability appeared, the right order did not |
| Exact answers, short base, of 4 | there is no unit | 3 | there is no unit | 3 | 0. There is no truncation, so the factor does not act, as expected |
| The right document found, short base, of 4 | there is no unit | 1 | there is no unit | 1 | 0 |
| Reading of the memory on the exact training inputs, of 4 | there is no unit | 4 | there is no unit | 4 | the common trained instance, confidence 1.0 |
| Firings of the fallback path of a zero vector | — | 0 | — | 0 | expected 0, obtained 0 |
| Critical errors (a confident wrong answer), long base, of 4 | — | 2 | — | 2 | the confidence of the wrong answers is 0.9984 without warnings |

The cost of a real training transition: the record of four lessons into the memory took 544.6 ms (according to the unit's own manifest, 541.7 ms), 1 284 904 bytes were allocated; the training of the tokenizer took 1 376.4 ms. There were 0 neural updates, therefore "seconds per update" is not applicable; instead of it, 0.136 s per accepted training example. The cost of the training is one and the same for the arms: the trainable unit is common and was trained once before the contrast.

Time, processor and memory in separate lines. The full time of the run is 11 973 ms. The peak of the working set of the process is 49 123 328 bytes; 34 082 312 bytes were allocated in all. Video memory is not applicable: the computation is on the processor, no graphics device is used. The file of the weights is 119 832 bytes, 29 792 values of the parameters. The files of the index: 1968, 1977, 1976 and 1973 bytes over the four runs.

The time of the embedding: long base A 1060.4 ms (241 codes per second), long base B 42.5 ms (6021 codes per second); short A 505.0 ms, short B 8.9 ms. Both arms embedded exactly the same number of codes (256 on the long base, 56 on the short one), that is, the work is the same and the time is not. The order of the launches was fixed, arm A went first. I did not establish the reason of the difference in time and did not set up a separate control for it, therefore I declare neither the warm-up of the executed code, nor the order of the launch, nor noise a proven reason. The total latencies of the search: 24.2 ms and 18.3 ms on the long base; the latencies of the answer 3.27 ms and 3.22 ms.

The layers of the model: 1 in all, 0 trainable (the model is frozen, the rule of counting is the transformer blocks). The levels of the units: only level 2 is involved, one trainable unit of the kind `ILogicalUnit`, the actual depth traversed is 1. Before equals after: the factor changed only the expression of the window, it did not concern the architecture of the levels.

Every actual answer and the reference, long base (the answer of arm A and of arm B matched in every row):

| Question | Reference | Document needed | Found by A | Found by B | Answer of A | Answer of B | Right |
|---|---|---|---|---|---|---|---|
| Who owns Cedar? | Dana | owner | owner | owner | Dana | Dana | yes |
| What is Cedar status? | approved | status | owner | owner | Dana | Dana | no |
| When is Cedar released? | Friday | release | owner | owner | Dana | Dana | no |
| What language does Cedar use? | C# | language | owner | owner | C# | C# | yes |

The short base (the arms matched character by character): Dana is right, Dana with the reference approved is wrong, Friday is right, C# is right.

The most illustrative observation. In arm A the index gave all four documents one and the same score of closeness to the sixth digit (for example 0.184466 four times), because their vectors matched byte for byte. The choice of the document was determined not by the content but by the order of the addition to the index. In arm B the scores became different and a real order appeared (for example 0.239345 against 0.190385 against 0.0973 against 0.085241), but the same owner document still came first in three questions of four.

## The gains and the deteriorations

The gain, measured and useful: head-tail returned the distinguishability of the sources. With the truncation four different documents turned into one vector with identical scores: the search physically could not tell them apart and silently returned the first one added. This is false identical evidence: the system confidently answered from the wrong document with the confidence 0.9984 and without a single warning. Arm B raised the number of distinguishable vectors from 1 to 4, that is, it removed the very cause of the indistinguishability.

A gain in the speed of the embedding was observed (42.5 ms against 1060.4 ms for the same work), but I did not establish the reason, therefore I do not call this a physical speed-up by the factor.

The deteriorations and the absence of a gain, next to the gain and not instead of it:

- The accuracy of the answer did not grow by a single case: 2 of 4 in both arms on the long base and 3 of 4 in both arms on the short one. Not one of the 16 answers of the contrast changed.
- The correctness of the found document did not grow: 1 of 4 in both arms. Distinguishability appeared and the right order did not: the frozen model is not trained, therefore distinguishable vectors do not yet mean correctly ordered ones.
- Arm B throws out the middle of a document. On these documents the codes from position 32 to position 265–268 are thrown out, that is, 234–237 codes. A fact that lies only in the middle of a long text will be lost by arm B and kept by arm A. This is a known price of the proposal, and it was not measured by a separate group in this experiment.
- It turned out that the answer of the trained unit depends not only on the found context: in two cases it answered correctly after receiving the wrong document (the question about the language on the long base and the question about the owner on the short one). So the text of the question itself pulls the choice of a neighbour, and the panel separates the influence of the context more weakly than intended. This is a limitation of the bridge itself, and I name it directly.

My frozen prediction against the fact:

| What I predicted before the run | Fact | Agreed |
|---|---|---|
| Arm A, long base: 1 of 4, 0–2 is admissible | 2 of 4 | yes, inside the named spread |
| Arm B, long base: 4 of 4 | 2 of 4 | no, the prediction did not come true |
| Short base: 4 of 4 in both arms, the answers match | 3 of 4 in both arms, the answers matched character by character | the match of the arms: yes, the number: no |
| In arm A the four documents will give one vector and one and the same found document | exactly so: 1 distinguishable vector, identical scores, one document for all the questions | yes |
| The vectors of a request will match between the arms | matched in both groups | yes |
| The fallback path of a zero vector will fire 0 times, the branch of the hash 0 times | 0 and 0 in all four runs | yes |
| The cold state: there is no trained instance | `TRAINING_EXAMPLES_REQUIRED`, 4 observations `NO_TRAINED_UNIT` | yes |
| The trained exact control 4 of 4 | 4 of 4 at the confidence 1.0 | yes |
| The common opening is about 72 codes (the window plus 8) | 287 codes | no, the opening turned out to be much longer than the target one |

I name the divergence directly: the prediction for arm B did not come true, and this has a named reason, which I consider the main correction to the recipe. The passport sets a common opening with the length "window plus 8", that is, 72 codes. My opening came out as 287 codes. With an opening of 287 the tail window of arm B (the last 32 codes) covers approximately 13 distinguishing codes of the fact and approximately 19 codes of the very same common opening, and the head (the first 32 codes) lies entirely in the common opening. That is, there turned out to be about 13 distinguishing codes of 64 in the window of arm B. With an opening of 72, as the passport requires, the share of distinguishing content in the window of arm B would have been several times higher. I did not tailor the set to the result and did not edit the opening after the run: I report the actual value and name it a limitation of this attempt.

## The limit of the conclusion and the candidate of a change

What the measurement proves. On this panel a truncation to the first codes of the window turns four different documents into one and the same vector with identical scores of closeness, and after that the system answers from an arbitrarily chosen document with high confidence and without a warning. Head-tail removes this indistinguishability. Both statements rest on the raw vectors and scores and not on a conclusion by analogy.

What the measurement did not measure and does not prove. It does not prove that head-tail improves the quality of the answer: the answer did not change in any of the 16 cases of the contrast. It does not prove the reverse either, that the window does not influence the answer at all: with an opening of 287 codes instead of the required 72 there was little distinguishing content in the window of arm B, and the model is frozen and not trained, therefore the right order of the sources cannot be expected of it. Not measured separately: the loss of a fact from the middle of a document by arm B, the spread over repeated runs, the reason of the difference in the time of the embedding.

A separate limit concerns the composition of the mechanism. The native assembler of the passed context (`HybridRetriever.ContextText`) was not part of the measured chain. The reason is concrete and checkable: the product `08.GraphRag/Indexer.cs`, `08.GraphRag/LocalSearch.cs` and `08.GraphRag/GlobalSearch.cs` accept the concrete type `Embeddings.EmbeddingModel` in the constructor, and its methods `Embed` and `EmbedBatch` are not virtual, therefore the narrow copy of the window cannot be substituted into this chain without copying the whole chain. The measured chain was as follows: the narrow copy of the window, the native index of approximate neighbours with the parameters of the passport, the full text of the found document as context, the native trained question-answer unit. Therefore everything said above concerns the choice of the source by the index and the answer of the trained unit and not the assembly of the passed context by the product.

The exact source method and the proposed changes for Luba's decision, in descending order of how well they are proven. The main code is not changed automatically, no new runs were made for this report.

1. The most proven and the cheapest is the observability of false identical evidence. The place: the addition of a vector to the index (`08.GraphRag/Indexer.cs`, the method `IndexGraphAsync`) and the output of the result of a search (`08.GraphRag/LocalSearch.cs`, the method `Search`). Now identical vectors are added silently, and the search silently gives the first of the equal ones. The proposed change: at the addition, to detect a match of a vector with one already added and to mark such a pair as indistinguishable sources, and at equal scores to give this warning outside instead of an arbitrary choice. This does not change a single answer, but it removes the most dangerous thing in what was found: the confidence 0.9984 on the wrong document without a sign of trouble.
2. The second by how well it is proven is the absence of a sign of truncation. The place: the same expression of the window (`05.Embeddings/EmbeddingModel.cs`, line 82). Now the codes thrown away are not reflected anywhere. The proposed change: to return outside the fact and the volume of the truncation, so that the consumer can tell a full text from a truncated one. This is observability too and not a change of behaviour.
3. The third is head-tail itself on line 82. The measured benefit is only in the distinguishability of the sources (1 against 4); there is no benefit in the quality of the answer on this panel, and the price in the form of the loss of the middle of a document is named and not measured. On this evidence I do not propose to transfer it into the product.
4. A separate architectural candidate revealed by the course of the work: to introduce a substitution point for the embedding (an interface or a virtual method) instead of a concrete type in the constructors of `08.GraphRag`. Now no change of the window can be checked on the native chain of the search without copying the whole chain: this limits the checkability of the product itself and not only this experiment.

A correction to the recipe for the author of the card, if the subcase is repeated: to set the common opening close to the required 72 codes (the window plus 8) and not 287, and to add a separate group "the fact only in the middle" for measuring the named loss of arm B. This is for the author of the passport to assign and not for me.
