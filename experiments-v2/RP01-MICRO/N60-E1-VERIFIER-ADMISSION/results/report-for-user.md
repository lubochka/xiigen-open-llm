# The experiment "a false negative lesson of the checker" (card N60-E1, number 15) is performed: the false refusal is removed, but a missed mistake appeared

**What this was.** The domain is translation, the direction from Russian into English. What was checked is how a **false** lesson gets into the trainable memory of the checker of the quality. The cause in the code: when in a pair the rejected answer is set by the mark `[WRONG:tense]` without a text of its own, the builder of the batch substitutes the **right** answer for it and all the same creates a lesson "this is wrong" from it. From such a lesson the checker remembers the demand "the source has «спокойно» (calmly) → the translation must contain the word 'calmly'". Arm A is the original logic; arm B: the same lesson is skipped if the substituted "wrong" answer equals the right one byte for byte. One factor: a wrapper around one addition of a lesson row, the text of the addition itself is not changed.

**The result (four held-out checks, training from empty tables).**

| Check | How it must be | A (the original logic) | B (with the edit) |
|---|---|---|---|
| Q1: «спокойно» (calmly) is conveyed by the paraphrase "in a composed manner" | fit | **rejected**: demands the literal "calmly" | fit ✓ |
| Q2: «спокойно» (calmly) is lost altogether | not fit | not fit ✓ | **accepted**: missed the mistake |
| Q3: «громко» (loudly) is conveyed as "loudly" | fit | fit ✓ | fit ✓ |
| Q4: «громко» (loudly) is lost altogether | not fit | not fit ✓ | not fit ✓ |
| False refusals / false acceptances / right of 4 | — | 1 / 0 / **3** | 0 / 1 / **3** |
| Learned markers in the memory | — | two: «спокойно»→calmly, «громко»→loudly | one: «громко»→loudly |
| Unit lessons (of them of the checker) | the plan is 6 (2) and 5 (1) | 6 (2) | 5 (1) |

**The gain:** the false refusal on an admissible paraphrase disappeared: 1 → 0. This is a success exactly on the indicator of false refusals in this domain.
**The deteriorations next to it:** a false acceptance appeared: the lost manner of the action in Q2 passes as a fit translation (0 → 1). In total there are as many right verdicts: 3 of 4 in both arms, that is, there is no general improvement of the quality, one mistake was exchanged for another. There is one learned marker less in the memory, the state is 151 bytes shorter.

**About the resources separately, because it is easy to deceive oneself here.** The panel of checks "before the training" does identical work in both arms and goes **before** the point of the edit, and all the same it diverged by 48 056 bytes of allocations and 65 ms. This is a measured estimate of the noise of the test bench. The differences in the training (−32 800 bytes, −31 ms) and in building the batch (−65 344 bytes, −103 ms) are of the same order, therefore I keep them as observations of one pair and not as a proved saving. The difference of the processor time of −15.625 ms equals exactly one tick of the system timer, that is, the limit of the resolution. The allocations at the stage of the preparation matched byte for byte (285 720 in both arms): this confirms that before the edit the work is identical.

**Three statuses separately:** the execution is COMPLETED for both arms (the build without errors, both arms saved all the files), with a late failure recorded separately: the step of the summary inside the bench failed already **after** both arms were saved, because it looked for the names of the JSON fields in lower case, while the records are serialised with a capital letter; the summary was assembled by a separate reporting code from the saved data, the arms were not started again. The validity of the training is VALID_FOR_NAMED_UNIT: both arms started from empty tables equal byte for byte, after the training the state changed, and the recorded term is really read by the checker: this is visible in the text of the remark "expected one of 'calmly' for source marker «спокойно» (calmly)". The hypothesis is SUPPORTED_FOR_NAMED_METRIC on false refusals and NOT_SUPPORTED on total correctness.

**What is written to the disk.** The copy of the logic: 35.ExperimentsV2/Experiments/Rp01Micro/N60E1VerifierAdmission, the references of eleven source files, the input data, two arms A and B (in B only three lines of the guard are changed). The bench: experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION, 23 files of the build, without external packages and without a build of the whole product. The results: `report.md`, this report, `pair-summary.json`, per arm `arm-result.json` and three snapshots of the state, and also the reporting code `pair-summary-report.py`. The runs: the build, then arm A (06:41:13), then arm B (06:41:34), one fresh process per arm, without a warm-up and repetitions. I did not check the checksums of the copies, under your rule.

**What the experiment did not prove:** the quality of a full translation; a generalisation to other markers and languages; the behaviour on mixed sets; the loading and the restoration of a state; the stability of the difference in time. Four checks are four observations of two families of markers and not four rules.

**About Git.** I did not commit: the card forbids the executor of the experiment to work with the history of commits, push and CI. The files are tracked, the branch is `codex/dpo-implementation`. If you say so, I will commit all three experiments as one slice.

**The next.** According to the index, the next experiment after this card is "a reuse of the reference in two real training calls" (LC-REF-CACHE, number 16). Say "go on" and I will go.
