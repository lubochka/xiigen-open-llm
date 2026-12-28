# Step 1. Declaration before the build and the run on unchanged code

Date: 12 November 2026. Work: a single parse for the feature and the label of a lesson
(work identifier FIX-KHC, the card about a single parse for the feature and the file
action). The evidence directory was claimed by an indivisible creation: `attempt-0001`.

## What was created before the run

1. The data set at the card's addresses, `Tests/Fixtures/ExperimentFixes/v1/Khc01/`:
   `train.json` (six training rows K1–K6 without labels), `exam.json` (four
   exam rows KQ1–KQ4 with an independent correct answer),
   `historical-prepared.json` (six source labels and feature vectors),
   `manifest.json` (provenance, fingerprints and the numbers of the contract).
   Source: the saved original observation of the experiment
   `experiments-v2/RP01-MICRO/KHC/results/arm-A.json`, its fingerprint
   `sha256sum` = `7933fe9b8f301b18e467ba8a2564f0e5df6b941242f78a9e21bdc9a4b6fdfc64`.
   The correct exam answers are taken from this observation and are NOT computed
   by the product labeller.
2. The harness `Tests/ExperimentFixes/FileActionPreparationFixture.cs`: it reads
   the set and reconciles the file fingerprints with the passport; the size of the trained table
   is read from the private predictor read-only, as the card permits.
3. The check `Tests/FileActionPreparationLearningTests.cs`, one case
   `SharedParse_LearnsBothFamiliesThroughFacade`.

The names of both new files were checked for being taken before the write: not a single match
with existing files. Not a single file that I did not create was touched; I did not touch the file
`R0201SummaryRawProvenanceTests.cs` of the second executor.

## How many checks will be run, declared before the run

- **1** new training check (full name
  `LlmFromScratch.Tests.FileActionPreparationLearningTests.SharedParse_LearnsBothFamiliesThroughFacade`);
- **6** existing ones in `Tests/ExperimentsV2Tests.cs`: three about the label
  (`MemberAccessNoNullCheck_ReturnsAddNullCheck`, `SmallClass_ReturnsAddMethod`,
  `CollectionParamNoLoop_ReturnsAddLoop`) and three about the feature vector
  (`FeatureVector_HasCorrectLength`, `FeatureVector_IsNormalised`,
  `LabelIsDeterministic`);
- **4** existing ones in `Tests/E13E14FeatureFlagTests.cs`
  (`UseFileActionKnnFalseAlwaysLeavesPredictedFileActionNull`,
  `UseFileActionKnnTrueWithUntrainedPredictorSkipsSilently`,
  `TrainFileActionKnnPopulatesTheFacadePredictor`,
  `UseFileActionKnnTrueWithTrainedPredictorProducesKnownLabel`);
- **1** additional one, named by the card's table and not named by the work order:
  `FileActionKnnPredictor_PredictsMajorityOnHomogeneousTraining` in the same first
  file. I take it because the card tells me to keep the majority vote;
  this is an addition of coverage, not a replacement of anything.

In total **12** checks: 1 new and 11 existing. I did not change a single expected number in
the existing checks.

## Expectation on UNCHANGED code: all twelve are green

The new check must pass already now, before the transfer. Its assertions concern
training, not the number of parses of the source text: before training the recognizer
is silent on all four exam rows; after one training the table has
six rows, the correct answers are four of four, two per family, and this is
more than the constant answer, which gives two of four. The transfer must not change these
numbers, so the check is green both before it and after it.

The expected numbers are taken from the set's passport, not written into the check, and they match
the original observation of the experiment: six rows in the table, four correct, two and two
by family, constant answer two, feature vector length thirty.

The eleven existing checks must stay green: the transfer has not touched them
yet.

## What this check does not prove

It does not measure the number of parses of the source text: the product has no observable
counter, and the check has no right to invent one. By reading the code, before the transfer
there are twelve parses for six rows, after the transfer six are expected; this is recorded in the passport as
"an expectation read from the source, not a reading of an instrument",
word for word as in the original observation of the experiment. The memory expense is recorded
as an observation of one run and is not declared as a percentage.
