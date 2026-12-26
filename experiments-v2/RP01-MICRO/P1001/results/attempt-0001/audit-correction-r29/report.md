# P10: an addition to the report: the exactness of the derived numbers

This is an addition and not a replacement. The primary report of the attempt remains a historical record and is not rewritten. The numbers below are computed by code from the saved file of derivative comparisons; calls to the model: 0, optimizer updates: 0.

## What was wrong

The primary report claimed that all six comparisons fitted into the absolute tolerance "with a margin of no less than four times", and that the half-sum of the margins under a symmetric perturbation is "no worse than 3.6e-4". The measured margin equals 3.713018118, and the measured half-sum equals 0.0003613174194. Both bounds were claimed in the favourable direction. The third claim, the largest relative error 4.1e-4, withstands the measured value and remains in force.

## The derived numbers from the saved comparisons

| Indicator | Value | Where it is measured |
|---|---|---|
| Comparisons in all | 6 | two coordinates for three values of the perturbation step |
| Fitted into the tolerance separately | 6 of 6 | the tolerance rule of the host of the experiment |
| Largest absolute error | 2.6932268261364856E-05 | v_proj[0] step 1.0E-003 |
| Margin under the absolute tolerance | 3.713018118 times | tolerance 1e-4 against the worst comparison |
| Largest relative error | 0.00040615593886819115 | v_proj[0] step 1.0E-003 |
| Margin under the relative tolerance | 24.62108526 times | tolerance 1e-2 against the worst comparison |
| Largest half-sum of the margins | 0.0003613174194470048 | q_proj[0] step 1.0E-002 |
| Near-zero finite differences | 0 | the special rule was not applied |

## Reconciliation of the claims of the primary report

- report: the margin under the absolute tolerance is no less than four times: DOES NOT WITHSTAND: the claimed lower bound 4 is ABOVE the measured quantity 3.713018118: the claim is overstated.
- report: the largest relative error is 4.1e-4: withstands: the claimed upper bound 0.00041 is not below the measured quantity 0.0004061559389.
- report: the half-sum of the margins is no worse than 3.6e-4: DOES NOT WITHSTAND: the claimed upper bound 0.00036 is BELOW the measured quantity 0.0003613174194: the claim is understated.

## The obligatory controls of the builder

- overstated-lower-bound-rejected: passed: the claimed lower bound 4 is ABOVE the measured quantity 3.713018118: the claim is overstated.
- understated-upper-bound-rejected: passed: the claimed upper bound 0.00036 is BELOW the measured quantity 0.0003613174194: the claim is understated.
- true-upper-bound-accepted: passed: the claimed upper bound 0.00041 is not below the measured quantity 0.0004061559389.
- worst-row-not-mean: passed: the worst comparison is v_proj[0] step 1.0E-003; the margin against the worst one is 3.713018118, against the average it would be 8.619528527.
- per-comparison-agreement-not-per-coordinate: passed: the former per-coordinate verdict is True, the per-comparison agreement is 5 of 6.
- absolute-and-relative-margins-are-separate-axes: passed: the margin under the absolute tolerance is 3.713018118, under the relative one 24.62108526.
- dropping-the-worst-comparison-is-visible: passed: without the worst comparison 5 remained, the margin grew to 3.911021358.
- tampered-saved-absolute-error-refused: passed: P1001_DERIVED_ABSOLUTE_ERROR_MISMATCH:q_proj[0] step 1.0E-003.

## The limit of this addition

All six comparisons still pass: what was corrected is the derived numbers, not the result of the experiment. The agreement is counted for each comparison separately; the former weaker verdict "each coordinate agreed at least at one step" is kept next to it as a separate field. This addition proves neither new coordinates, nor a multi-token mask, nor other subject domains and is not new training.
