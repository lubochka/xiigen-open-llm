# Corrections to the reports of the experiments 139–143 by the results of an independent audit

26 October 2026. A correcting document. **The published reports, cards and raw files of the experiments
139–143 are not rewritten** — here the right coordinates and numbers are given with a reference to the original
error, as required by
[the transfer plan 63](fixes-based-on-experiments/63-paired-learning-effect-and-factor-contrasts.md).

I recounted every finding myself from the saved readings before admitting it. Not one is
taken on trust. Not one experiment was started anew: all numbers below are obtained by an analysis of the already
recorded curves.

## Summary: what is corrected

| № | What was written | What is right | Does it change the conclusion |
|---|---|---|---|
| 1 | experiment 143: "A − B is the contribution of the rule at a similar name" | A − B is the contribution of the **name** at the sign rule | yes, the label; the value is right |
| 2 | experiment 143: the contribution of the rule is counted only as B − D | the missed **A − C** is added | yes, it supplements |
| 3 | experiment 140: "200–1080 pairs would be required" | this is an extrapolation, and not a measured requirement | no, but the limit must be named |
| 4 | experiment 140: the links of the gains next to the spreads | the links are counted on **another window** | no, but the windows must be distinguished |
| 5 | experiment 143: "agreement 122 of 183" | these are **merged pair points**; macro points 54 of 61 | no, but the names of the values must be distinguished |
| 6 | experiment 142: "arm A never trained Sign" | arm A saw the right Sign **15 times** | no, but the statement was false |
| 7 | experiment 139: the cancellation of the comparative conclusions 134–138 | the reasoning was too wide | partially |
| 8 | raw files 140–143: the declaration of deviations | outdated since experiment 136 | no, but marked |

## 1. The label of the contrast A − B in experiment 143 was wrong

In the report of experiment 143 I wrote: "the contribution of the rule at a similar name A − B = +0.225608".

**This is wrong.** The cells A and B differ by the **name**, and not by the rule: in both there is the sign rule,
in A the name contains "Sign", in B it does not. So A − B is the contribution of the **name** at the sign rule.

The value +0.225608246193 is right; only the label was wrong. Recounted by me from the saved
curves of the node CDG67.

## 2. The missed contrast A − C

The contribution of the **rule** at a name containing "Sign" is **A − C**, and it was not in the report 143
at all. Recounted:

**A − C = +0.118328857414** by the share of right tokens.

The full and correctly labelled matrix of contrasts of experiment 143:

| Contrast | What it means | Share of right tokens |
|---|---|---:|
| A − B | the **name** at the sign rule | +0.225608246193 |
| C − D | the **name** at the doubling rule | +0.150789313904 |
| A − C | the **rule** at a name with "Sign" | +0.118328857414 |
| B − D | the **rule** at a name without "Sign" | +0.043509925126 |

So the picture reads more clearly and **the conclusion of experiment 143 does not change, but becomes more exact**: the contribution of the name
is measured at both rules (+0.226 and +0.151) and in both cases is larger than the contribution of the rule
measured at both names (+0.118 and +0.044). By the share of right tokens the name weighs more.

**But the dispute of the two measures is not closed by this.** By the margin the same four contrasts give
+0.348604525373, +0.051543162820, +0.600014384327 and +0.302953021774 — there the contribution of the rule is larger
at both names. The conclusion of experiment 143 remains the same: **which measure is right is not established**, and
experiment 144 is set up exactly for this.

## 3. The estimate "200–1080 pairs" in experiment 140 is an extrapolation, and not a measurement

In the report of experiment 140 I counted how many pairs would be needed, by the law of the square root of the number of pairs. In that
report I called the estimate unreliable, but it is worth saying more exactly **why**:

- the square-root law is right for the standard error of independent values, and not for the **range**
  of dependent trajectories;
- the low link of the gains (0.116 and 0.079) **does not prove independence**;
- the measured series by the number of pairs is non-monotonic, which by itself contradicts the square-root law.

Therefore "200–1080 pairs" is **an argument against this path**, and not a requirement for the set. Assigning hundreds
of new pairs or a new training for the sake of this estimate is not allowed.

## 4. The links of the gains and the spreads in experiment 140 are counted on different windows

I gave them next to each other without saying this. Checked by my own scripts:

- **the links of the gains** (0.116 and 0.079) are counted on the lessons **171…410** — 240 points;
- **the spreads** are counted on the stop points **290…410** — 121 points.

The numbers are right each on its own window; it was wrong to present them as one computation. For the window
290…410 I did not count the links of the gains.

## 5. "Agreement 122 of 183" in experiment 143 is merged pair points

The definitions differ, and in the report 143 I named only one:

| Cell | Macro points (first the mean of three pairs, then the sign): of 61 | Merged pair points: of 183 |
|---|---:|---:|
| A | 61 positive | 183 |
| B | 0 positive | 58 |
| C | **54 positive, 7 negative** | **122** |
| D | 0 positive | 4 |

In the report 143 the merged numbers stand. **The means by the cells do not change from this** — the mean
of 183 values is equal to the mean of 61 macro means, because in each point there are exactly three pairs. Only
the sign counters change. Both descriptions are admissible, but each under its own name.

## 6. "Arm A never trained Sign" — the statement was false

In the report of experiment 142 I wrote that arm A did not train the row Sign even once. **This is wrong.** The lessons
with the label `corrected-second` present the **right** Sign in **both** arms. Recounted:

| Experiment | Arm A: right Sign | Arm B: right Sign |
|---|---:|---:|
| 142 | **15** (only `corrected-second`) | **150** (135 switched + 15) |
| 143 | **15** | **90** (75 switched + 15) |

The answer known in advance **does not collapse** from this: 150 against 15 and 90 against 15 are still
a decisive difference, and the check of the measure remains passed. False was the wording "never", and
not the conclusion.

There it is also specified: in experiment 142 the first divergence of the arms is the lesson **112**, and not 171, because
the factor acts also inside the window. I have already corrected this in the report 142 itself; here it is repeated for
completeness.

## 7. The cancellation of the comparative conclusions 134–138 in experiment 139 was too wide in its reasoning

In the report of experiment 139 I cancelled the comparative conclusions of the experiments 134–138 on the ground that the range
of the level of each arm is larger than the difference between the arms.

**The reasoning was insufficient.** One must compare **the difference on matched points**, and not
the range of each arm with one final difference: from `Var(left−right) = Var(left) + Var(right) −
2·Cov(left,right)` it is seen that the common fluctuations of both arms cancel in the difference. Exactly this I
found myself in experiment 141 two experiments later.

**But the practical result of the cancellation remains in force.** Experiment 141 does not restore the conclusions 134–138
automatically: for each old comparison its own matched pairs, phase and window are needed, and
the former runs did not record the share of right tokens on the held-out pairs. Therefore these conclusions
are still **not supported** — but for another reason than the one I named: not because a comparison
is impossible in principle, but because there are no needed data for it.

## 8. The outdated declaration of deviations in the raw files of the experiments 140–143

Checked in all four nodes (CDG64, CDG65, CDG66, CDG67): the field
`declaredDeviationsFromCard` still describes the factor "the length of the gap 35 against 23",
which stopped being a factor after experiment 136.

The line is inherited from the node of experiment 135 and was not updated when the factor changed. The raw files are not
rewritten; **the right composition of each experiment is restored by its own fields
`experiment1NN`, by the labels of the lessons and by the branching of the code**, and this line is marked as historically
wrong.

## What follows from this for future experiments

1. **Name a contrast by what differs in it.** The error in the label A − B arose
   because I named the contrast by what is identical in it.
2. **Indicate the window for every number.** Two values next to each other must be counted on one window
   or have different labels.
3. **Distinguish macro and merged counters** and name them explicitly.
4. **Check statements of the kind "never"/"not once" by the labels of the lessons**, and not by the design
   of the arrangement: in experiment 142 the design was right, and the wording false.
5. **Update the declaration of deviations at a change of the factor** — otherwise it outlives the experiment for
   which it was written.

Items 1–3 and 5 belong to the same class as the three former defects of my checks (experiments 138,
139, 142): **I wrote the text from my idea of the arrangement, and not from the arrangement itself.**
The repair is the same that I named after experiment 142 and applied for the first time in experiment 143: derive the labels,
limits and denominators from the code and the schedule, and not from prose.
