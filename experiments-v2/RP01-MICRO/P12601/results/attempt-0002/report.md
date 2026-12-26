# A learning repeat of the panel of the saved state 04–07: the first measurement

Experiment: `SAVED-STATE-PANEL-LEARNED-02`, the requirement of row 126 of the queue of the single
index of experiments. Node: `experiments-v2/RP01-MICRO/P12601`.
This evidence is **the first of two measurements**; it is kept whole and not overwritten.
The full analysis of both measurements, all the limits, the findings and the honesty packet are in the report
of the second measurement: `../attempt-0003/report.md`.

Date: 3 November 2026. The return code of the run: 0.

## What is measured here

Eight arms: four factors of saving resources (the check of the frozen base,
the backward pass of the softmax from scratch, the reading of the step number of the optimizer,
the ownership of a copy of the initial gradient), each has an original and an optimized
branch. Every arm starts from a pinned trained state and performs
the assigned real steps of preference training.

## The main numbers

- **The training is real:** 14 successful steps with 14 assigned, the step number
  of the optimizer 0 → 2 for the three mirror factors and 0 → 1 for the fourth, 16 of
  55 named weights changed in every arm, 14 checkpoints were written of
  47,899,519 bytes each; not one of these points is a copy of the original weights.
- **The right answer is kept, the advantage grew:** 66 of 66 characters on the mirror
  panel and 46 of 46 on the postfix panel, both before and after the steps; the advantage
  0.368063 → 0.387192, 0.331574 → 0.337304 and 2.165902 → 2.193439.
- **The four factors are numerically neutral:** the state after the training and the
  checkpoint of the original and of the optimized branch matched bit for bit in all four
  pairs; the saving of memory is 91 368, 309 568, 405 808 and 528 128 bytes.
- **The threshold of degeneration:** computed without accesses to the model (proven by the equality
  of the counter of forward passes); on the mirror panel the model is strictly above the threshold
  (66 of 66 and 2 of 2 against 46 of 66 and 1 of 2), on the one-lesson panel of the fourth
  factor the control degenerated.
- **Memory against generalization:** rows with an exact lesson that are answered entirely correctly,
  1 of 1; rows without an exact lesson that are acquired entirely, 0 of 4; rows
  answered equally correctly by all the arms including the untrained one, 0 of 4. The partial
  transfer is +155 right characters relative to the untrained base point.
- **The restoration:** a fresh load in another process (18856 against 19632 and
  20636 against 17496), trainings in the reader 0, letter by letter 20 of 20 and 10 of 10
  matched with zero differences.
- **The budget:** 56 forward passes of the panel with 56 assigned, the ceiling of 112 was not
  exceeded, 0 generations, 0 accesses to an external teacher; the build 252.4 s, the work of
  the arms 456.8 s.

## The declared hole of this measurement

The held-out set was read **only after** the training steps, therefore the contribution of exactly the
14 assigned steps to the held-out rows is **not measured** here. This is a technical
hole of the measurement, named directly, and not a conclusion. It is mended in the second measurement, where
the held-out set is read both before and after the steps; the contribution of my steps measured there is
plus one right character and plus 0.021110 of the total advantage on the four held-out
rows.

## The evidence

68 files, checked by a traversal of this folder: 8 pieces of evidence of the arms, 14 checkpoints
of the training, 8 build logs, 2 pieces of evidence of the fresh load, 1 piece of evidence of the untrained point,
the summary of the run and the log of its course. All 26 files in JSON format were parsed successfully,
parsing errors 0.

## The limit of the build

What is measured is the product of the pinned assembly of 16 October 2026 and not the tip of the branch:
the twenty-seventh project does not compile at the tip, therefore the boundary is wired
to prebuilt libraries through the hint paths from the folder
`tools/Rp01SimulationDpo/bin/Release/net9.0`. The detailed origin is in the report
of the second measurement and in the build passport of the node.
