# Classification of the finding: a product defect or the fitness of the card's set

Date: 12 November 2026. Work: a single parse for the feature and the label of a lesson
(work identifier FIX-KHC).

## Fact one: what the product RETURNS. In the product's own words

Captured from the returned result, not by reading the source code (file
`before-compile-outcomes.md`, run 16:56):

```
- KQ1: compilation succeeded, refusal code none, refusal text none, recognizer advice silence
- KQ2: compilation succeeded, refusal code none, refusal text none, recognizer advice silence
- KQ3: compilation REFUSED, refusal code ERROR, refusal text No predicates extracted, recognizer advice silence
- KQ4: compilation REFUSED, refusal code ERROR, refusal text No predicates extracted, recognizer advice silence
```

The address this refusal comes from: the feature guard is called in compilation before
any prediction: `12.SemanticCompiler/SemanticCompilerFacade.cs`, lines
147–150; the refusal itself is born in `12.SemanticCompiler/Compression/LogicExtractor.cs`,
line 85: with zero features the refusal "No predicates extracted" is returned. The code
`ERROR` is the default value of an operation result refusal
(`12.SemanticCompiler/Core/Core.cs`, line 22).

Both refused rows are lawful C# of the same form as the training rows without a loop,
on which training succeeds: training goes not through compilation but through
the preparation of lessons. There is no typo, no other language and no other environment in them.

## Fact two: what the product MUST return under the contract. The contract is SILENT

I searched the tracked checks for a pinning of the feature extractor's contract on a source without features:
**I did not find a single assertion**. That is, no
check pins either "must refuse" or "must return an empty success".
The contract is silent on this case, and I will not complete it myself.

There is one neighbouring pinning, and it shows a tension, not a contract:
the check `SemanticCompiler_CSharpBeautifier_EmptyPredicates_ReturnsComment`
(`Tests/SemanticCompilerTests.cs`, line 263) pins that the downstream consumer
accepts an **empty** list of features and returns a text
comment. That is, the state "there are no features" lawfully exists in the system
downstream, while the extractor turns it into a refusal upstream. I name this
tension but do not resolve it: resolving it is a change of the contract, that is, the owner's
decision.

## Fact three: this behaviour is deliberate and ALREADY accepted by a parallel slice

The most important thing for the classification. Another executor ran into this same refusal
earlier and documented it as a property of the ordinary consumer, not as a
defect: `Tests/ExperimentFixes/MethodKnnTieReachedThroughFacadeTests.cs`,
lines 30–42. It is recorded there that the four exam sources of the panel of another experiment,
fed into the ordinary facade as they are,
"do not reach the method prediction at all: the ordinary compilation rejects them much earlier with the refusal `No predicates extracted`",
with a reference to the same lines 147–150 of the facade and to the
threshold in the tokenization pipeline.

The threshold is confirmed against the live code:
`12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs`, line 62:
`return result.Count >= 4 ? result : Level2Tokens(csharpSource);`. That is,
tree features are emitted only when there are no fewer than four of them; otherwise
word tokens are emitted, which are not mapped into the feature table. The threshold is explicit and
is explained in the code itself, not accidental.

The technique accepted by that slice: a LEADING feature-carrier method is added to each request,
while the measured method stays last, and that check proves by a comparison of the feature sets
that the carrier does not distort the measurement.

## Conclusion: closer to the "correct behaviour" option, but with an honest caveat

**This is not a proven product defect.** The behaviour is deliberate (an explicit threshold with
an explanation, the guard stands before the prediction by design) and is already accepted by another
slice as a property around which the input is built, not as a breakage.

**And this is not proven "correct under the contract" behaviour either**, because there is no contract
for this case: no check pins the extractor's obligation, and
the neighbouring pinning shows that an empty list of features downstream
is lawful. Therefore the honest wording is: **the behaviour is deliberate and accepted, while the**
**contract is silent.**

**Consequence for my work.** The card's exam set is unfit for the
ordinary native path as it is: two rows of four do not reach the prediction.
This is a divergence at the level of the card, not a code repair. The card itself foresaw this:
the original experiment worked through its own guard over copies of the predictors, not
through the full native compilation, and the card says directly that a refusal of the native compilation is a
discovered divergence of the consumer, not a permission to replace it with the historical
guard.

**Why the technique of the parallel slice is not a ready solution here.** There
a method was measured, and the facade request takes the LAST method of the source, so
the leading feature carrier did not influence the measured answer. My label is
**file-level**: it is computed over the whole source. Adding a leading
carrier method changes the file and can change the file label itself, that is,
it will change what is measured. Therefore the technique cannot be carried over directly: this is
a decision of the architect or the owner, not mine.

## What I did NOT do

I did not throw out either KQ3 or KQ4. I did not weaken the precondition "the facade compiles before
training". I did not lower the expectation "four correct out of four". I did not change the numbers in
the data set passport. I did not edit the product code and did not repair the extractor. I did not add
a leading feature carrier to the exam rows.

## State of the checks at this hour

The eleven existing checks are green (run 16:56, listed by full
names, exactly 11 of the 11 selected were executed). The new training check is **red**
**and stays red** on unchanged code, for a reason that has nothing to do
with the transfer. I did not move on to the mutation or to the transfer.
