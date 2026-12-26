# P11.1: the acceptance of the diagnostic is recomputed from the saved data

Mandatory controls 7; not passed: none. The overall result of the acceptance: True. The outcome of the hypothesis: SUPPORTED_FOR_NAMED_METRIC.

The main correction: the panel of the finite difference and the unchangeability of the answers of arm A are now part of the overall result. Before, they were computed and printed but did not influence the verdict, therefore a failure of the brute-force control could stay inside the receipt with the overall "the hypothesis is confirmed".

The expenses of the run are counted together with the control phases: forward passes of the model 59 (40 main and 19 control), backward passes of the model 9, forward passes of the embedding layer 3, backward ones 1.

The calls of the optimizer and the effective changes are separated: arm A has 4 calls and 0 effective changes, arm B has 4 and 4.

The answers: a constant answerer with the sign "+" would have guessed 2 of 4; the best arm gave 2. Exceeding the trivial limit: False. The admission to the transfer: NOT_ADMITTED_AT_OR_BELOW_CONSTANT_PLUS_BASELINE.

The transitions of the rows: A/T1 +→+ retained; A/T2 +→+ not learned; A/E1 -→- not learned; A/E2 -→- retained; B/T1 +→+ retained; B/T2 +→+ not learned; B/E1 -→+ corrected; B/E2 -→+ spoiled.

This is a recomputation of a saved record and not a new training experiment. Accesses to the model 0, updates 0. The former before.json, arms.json, after.json, metrics.json and status.json were not changed.
