# Experiment 82, the first attempt of the run: what was in it

This is **not** the final report of the experiment. The final report with the numbers, the outcome and the limit
of the proof lies next to it: `../attempt-0004/report.md`.

The first attempt went through entirely, the training took place in it, and its numbers matched
the final ones down to the last unit: the main panel 42 and 38 of 54, the diagnostic one 34 and 30,
the control of degeneration 8 of 54, the training fits 2.

The outcome of the attempt is `COMPLETED_WITH_SELF_CHECK_FAILURES`, for two reasons, and both are in
my code of the check and not in the measurement:

1. The last stage of the launch script failed when it began to bring all the files
   of the results folder to one uniform format and reached the run claim file, which
   it itself held open in exclusive mode. The correction: the run claim file is
   excluded from this enumeration.
2. Two self-checks fired on a wrongly defined control number: it
   counted the joint of the files in the stream of nodes of the arm instead of the transitions between files in
   the training pairs. In the arm "as now" there is a joint in the stream, exactly one, and it
   is thrown out when the pairs are built, which the arithmetic shows: 96 adjacent transitions
   minus 1 joint = 95 pairs. The correction: the control is counted over the training pairs and
   is checked against the data, and the joint in the stream is printed as a separate number, as
   a property of the arm.

The attempt is saved as it is and is not rewritten: it is needed as a proof that
the numbers of the experiment did not change after the correction of the checks.