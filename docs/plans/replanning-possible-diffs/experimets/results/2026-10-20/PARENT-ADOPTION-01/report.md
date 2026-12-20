# PARENT-ADOPTION-01: documentary mirror of the result

23 October 2026. The experiment is executed; the full human report and the raw files lie in the node of the experiment:
[report](../../../../../../../experiments-v2/RP01-MICRO/PA01/results/report.md),
[analysis of the candidate](../../../../../../../experiments-v2/RP01-MICRO/PA01/results/candidate.md),
[total](../../../../../../../experiments-v2/RP01-MICRO/PA01/results/status.json),
[receipt of the handover](../../../../../../../experiments-v2/RP01-MICRO/PA01/results/accepted-parent-handoff.json).

Three statuses: execution `COMPLETED`; validity of the training `VALID_FOR_NAMED_UNIT`;
hypothesis `SUPPORTED_FOR_NAMED_METRIC` on the axis "which parent the discovery chooses and with which
state the next training starts".

The only factor: both arms got one and the same checked candidate; in the control it
remained waiting, in the change it was accepted as set number two. One and the same discovery
of the last compatible set chose different parents.

| What | Control | Change |
|---|---|---|
| The chosen set | 1 (the untrained base) | 2 (the accepted trained snapshot) |
| Step of the optimizer at the start | 0 | 1000 |
| Average surprise on the training answers | 6.689562 | 4.766696 |
| Average rank of the right character | 139.300 | 51.825 |
| Right characters of the answer | 0 of 40 | 3 of 40 |
| Full right answers | 0 of 2 | 0 of 2 |

The limits: there is no full answer in either arm, the training goal remains open; the exam and
the control did not improve; two updates per arm do not prove a continuation of training at large;
there was no independent check; the transfer into the product is not performed. The experiment is executed as a preparation for
experiment 45 in the same turn.

The handover to the next consumer is ready: set 2, the fingerprint of the manifest `e5d93e0c36…`,
the state of the model `db44f1a437…`, step 1000, local updates 0, the snapshot is frozen until
the continuation of the parent.
