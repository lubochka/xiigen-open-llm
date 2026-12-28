# Declaration before the run after the narrowing: the proof is moved into the trained table

Date: 12 November 2026. Work: a single parse for the feature and the label of a lesson
(work identifier FIX-KHC).

## What changed compared to the former declaration

The former check tried to prove the transfer by an accuracy exam through the ordinary
compilation. The exam turned out unfit for two independent reasons, and the second
is stronger than the first:

1. two exam rows of four do not reach the labeller: the ordinary
   compilation rejects them before the prediction with the refusal
   "No predicates extracted", code `ERROR` (the text was captured from the product itself,
   file `before-compile-outcomes.md`);
2. the two reachable rows carry **one and the same** expected label `ADD_METHOD`
   (from the saved observation, the field of the expected exam answers), so the
   exam on them is empty: a labeller that always answers `ADD_METHOD` would pass
   it entirely.

Besides, by the card's own number the accuracy in both arms is the same:
0 of 4 → 4 of 4, the difference is zero. An exam that gives the same result in both
arms cannot refute this transfer and never was its discriminating
proof.

**Therefore the accuracy exam is not claimed at all, and the proof is moved**
**to where it discriminates: into the trained table.** All four rows of the set
stay in place untouched; the unreachable ones are reported as unreachable with
the verdict "did not reach the labeller", not "passed".

## The invariant that is checked now

The single parse must give **the same feature and the same label** that the two
parses gave, and the feature must stay paired with **its own** label.

This is observable in the recognizer's trained table: six prepared lessons →
six rows, each row has a feature vector of length thirty, the label coincides with
the historical label of the same lesson, the features coincide with the historical ones within
the narrow tolerance 1e-6.

The expected values are taken from the saved observation of the experiment (set file
`historical-prepared.json`, an extract of the field of prepared rows), not computed by the
product labeller.

Why a tolerance and not a bitwise comparison: the historical numbers went through writing into text
and back, so a bitwise comparison would pick on the format of the writing, not on the
product. The tolerance 1e-6 is narrow: the features of different lessons differ noticeably
(for example zero against 0.05 in one and the same position), so any substitution of the
source of features breaks through it many times over.

## How many checks will be run, declared before the run

- **1** new one: `LlmFromScratch.Tests.FileActionPreparationLearningTests.SharedParse_PreservesPreparedPairsThroughFacade`
  (the name of the case changed together with the narrowing; the filter was rebuilt along the chain
  file → class → case, not guessed);
- **11** existing ones: seven in class `LlmFromScratch.Tests.E13E14Tests` and four
  in class `LlmFromScratch.Tests.E13E14FeatureFlagTests`.

In total **12**. I reconcile two correspondences: discovery against this number and the run
against discovery.

## Expectation on UNCHANGED code: all twelve are green

The new check must pass already now, before the transfer: the two parses give the same
pairs that are recorded in the observation. The transfer must not change these pairs, so the
check is green both before it and after it; what makes it discriminating is not the colour but the mutation
declared below.

## Declaration of the mutation BEFORE it is made

Mutation: in the lesson preparation region
`12.SemanticCompiler/SemanticCompilerFacade.cs:248` the label is taken not from its own
source but from the first one: `ActionLabelGenerator.Label(source)` is replaced by
`ActionLabelGenerator.Label(csharpSources[0])`. The features stay their own.

**What must fail.** The assertion that the labels coincide with the historical ones. The first
lesson on which it fails is the fourth in training order (K4): label 1 is expected
(`ADD_LOOP`), actually it will be 3 (`ADD_METHOD`), because the first lesson
K1 belongs to the family with a loop and its historical label equals 3. The labels read
will become `3, 3, 3, 3, 3, 3` instead of `3, 3, 3, 1, 1, 1`.

**What must NOT fail.** The number of rows in the table: six; the length of each feature
vector: thirty; the coincidence of the features with the historical ones within the tolerance.
With this mutation the features are still taken from their own source, so they
stay right, and precisely this makes the finding exact: exactly the label turns red, not
everything at once.

**If the wrong thing fails, or with the wrong numbers**, I will report the divergence and will not
rewrite the expectation to fit the result.

## About allocations

There is no expense measuring instrument for this card in the tree: the assigned two-stage
runner is absent, as in the previous work. Therefore the expense is taken by my
own check around the preparation and training window, recorded in the evidence as an
observation of one run and **not declared as a percentage**. The historical 0.765
percent of savings is not confirmed again by this work; admission to the transfer rests
on the card's historical measurement.
