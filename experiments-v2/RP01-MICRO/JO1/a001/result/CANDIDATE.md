# Candidate: do not create the JSON parsing settings for each training lesson

**The metric and the domain.** Translation from English into Russian, a technical vocabulary, the pinned set P125. The allocation of managed memory for one real training package of eight lessons: 334 336 bytes instead of 873 496, 539 160 bytes less (−61.7 %).

**The change.** In `27.TranslationDomain/TranslationTrainedUnits.cs`, inside `ExecutorUnit`, add a private holder `TrainingJsonPolicy` with immutable settings and an explicit static constructor; in `TrainOnExample` replace one line with `var opts = TrainingJsonPolicy.Options;`.

**What proves it.** The initial and the trained states of both arms matched by the canonical fingerprint, the memory really changed, there are zero differences in 48 pairs of answers, the quality is identical (19 right of 24).

**Deteriorations.** The peak of the working set of the process is higher by 1 703 936 bytes. The time (−105.2 ms) and the processor time (−46.9 ms) are better, but causality is not claimed: one cold process per arm.

**The decision about a transfer to the product is made by Luba.** The details are in the neighbouring [report.md](report.md).
