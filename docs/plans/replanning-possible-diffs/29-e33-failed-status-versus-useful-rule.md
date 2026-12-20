# E33: a failure status does not mean the uselessness of a subject rule

Date: 2026-10-16. Only a research of the sources and the saved results. The core snapshot: `259c61769c3c`. New algorithms, tests and experiments were not started.

## Why this trace is important

In the historical `PLAN-KNN-MATRIX-INTEGRATION-v3.md`, lines 54–57, E33 is assigned to the experiments that need not be integrated: the gain equals zero, both variants reach 100%. This is not the same as "the mechanism does not work". A check of the relative advantage of a new method and a check of the usefulness of an existing rule answer different questions.

The primary [E33StopSignalDetector.cs](../../../35.ExperimentsV2/Experiments/E33StopSignalDetector.cs), lines 45–89, compares four subject rules of stopping the decomposition with kNN on family tags and two features: the presence of iterations and of a technical context. kNN chooses the three nearest cases and votes for STOP/CONTINUE. The baseline is rules, and not a random answer.

## What is really saved

In [the result of 1 May](../../../35.ExperimentsV2/results/E33-STOP-SIGNAL-DETECTOR/results/run-2026-05-01-002.json) and [the result of 7 May](../../../35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E33-STOP-SIGNAL-DETECTOR/results/run-2026-05-07-002.json) `baseline_value=1`, `enhanced_value=1`, `passed=false`. Indicated are 96 training rows and 18 STOP in the control part. The saved time baseline/enhanced: 0/8.9 ms and 0.1/3.8 ms respectively; a rounded zero does not mean a physically free operation.

The current [case generator](../../../35.ExperimentsV2/Compatibility/StopSignalDetector.cs), lines 23–46, repeatedly chooses rows from **13 fixed templates**. The split in E33 goes by rows after the shuffling, without grouping the templates. Consequently, 96 rows are not equal to 96 independent situations, and a success on this panel does not prove a transfer to new wordings and domains. The exact composition of the old split was not restored anew.

In `notes` there is the text `false_continue_reduction=+1%`, although both neighbouring FCR equal zero. The format string in the source `:108` contains `:+.1%`; the numeric field `scaling_signal` and the formulas `baseFCR - enhFCR` have priority over such a text. The historical formatting run was not reproduced here; by this inscription an additional improvement must not be declared.

## Which implementations must not be mixed

1. [Compatibility wrapper](../../../35.ExperimentsV2/Compatibility/StopSignalDetector.cs), lines 20–21, calls `SemanticCompiler.StopSignalDetector.Detect` from project 12. This is the baseline of the read E33.
2. [OrchestratorModel StopSignalDetector](../../../15.OrchestratorModel/StopSignalDetector.cs), lines 19–57, by itself checks English markers, the context configure/service, single-document and a short task without iterations. The comment `:10–12` itself explains the old FAIL by too simple data. This is a rule, without kNN or training inside the method.
3. [SemanticCompiler29 StopSignalDetector](../../../29.SemanticCompiler/Planning/StopSignalDetector.cs), lines 38–59, uses another list of markers and the depth: the absence of iteration markers stops only at `currentDepth >= 1`. Therefore one class name does not confirm a coincidence of the behaviour.

A rule can be a useful limiter of an expensive decomposition even without an advantage of kNN. But the old 100% do not confirm the quality of each of these later methods. In this packet not all their product callers and real episodes are traced; an influence on RP01 DPO or on the ordinary generation is not established.

## A small future check

Prepare separate families of new decomposition tasks: really atomic ones; consecutive steps of one goal; independent goals; technical tasks with a necessary continuation; tasks with review/feedback. Compare the concrete used rule, the E33 kNN and their limited combination on identical inputs. Separate a false stop of useful work and an unneeded creation of subtasks; count the cost of the whole chain, and not only of the classifier.

If the rules and kNN are again equally right, the result is the absence of a found advantage of kNN on this panel, and not a ban of the rules. This design is not started in the current phase.

## The limit of the conclusion

An example of an excessively wide reading of the historical `FAILED` is confirmed. No proof is found that exactly E33 was that very failed matrix experiment that became a successful kNN function. This question remains open.
