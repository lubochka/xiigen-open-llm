# Experiment 82, the first attempt of the run: what was in it

This is **not** the final report of the experiment. The final report with the numbers, the outcome and the limit
of the proof lies next to it: `../attempt-0004/report.md`.

The first attempt went through entirely, the training took place in it, and its numbers matched
the final ones to a single one: the main panel 42 and 38 of 54, the diagnostic one 34 and 30,
the control of degeneration 8 of 54, the plantings of the training 2.

The outcome of the attempt is `COMPLETED_WITH_SELF_CHECK_FAILURES`, for two reasons, and both are in
my code of the check and not in the measurement:

1. The last stage of the launching script broke off when it began to bring all the files
   of the folder of results to a uniform notation and reached the file of the claim for the run, which
   it itself held open in the exclusive mode. The correction: the file of the claim is
   excluded from this enumeration.
2. Two self-checks worked on a wrongly defined control number: it
   counted the joint of the files in the stream of nodes of the arm instead of the transitions between files in
   the training pairs. In the arm "as now" there is a joint in the stream, one piece, and it
   is thrown out when the pairs are built, which is visible by arithmetic: 96 adjacent transitions
   minus 1 joint = 95 pairs. The correction: the control is counted by the training pairs and
   is checked by the data, and the joint in the stream is printed as a separate number, as
   a property of the arm.

The attempt is saved as it is and is not rewritten: it is needed as a proof that
the numbers of the experiment did not change after the correction of the checks.