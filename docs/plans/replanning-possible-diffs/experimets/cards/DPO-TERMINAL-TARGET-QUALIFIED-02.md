# DPO-TERMINAL-TARGET-QUALIFIED-02 — a corrected setup of the experiment 43: the factor of the shifted input cannot answer the question about the last character, and here is what is set instead of it

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed LEARN boundary:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**The original address from the passport:** `03.TransformerModel/LlmModel.cs`; reconcile the role of this file and the actually reached native/copy path by the card's own runner. Examples 120 do not add foreign fixtures/thresholds to its set.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN full-catalogue-learning-2026-10-27 -->
> **A full training cycle is mandatory (27.10.2026).** The name diagnostic/reader/qualification does not free a new program from the assigned real training. Use the concrete learner, data, start and budget of this card; a trained checkpoint is a start, not a replacement of the training section. Zero for a control arm or a reader is admissible after a common Train; a whole program at zero is not accepted. Before/after and a non-zero acquired/kept skill are mandatory, the state/counters and an independent answer do not substitute for each other. A historical readback is not launched as a new experiment; its separate training repeat is given in the passport. The full catalogue and the addressed exceptions: [37](../37-full-catalogue-learning-coverage.md), the rule: [30](../30-failure-recovery-and-learning-validity.md).

> **Executor:** the model of the current session, a Russian report, the exact H/R/entry from the card and skills/launch-wait from [31](../31-tool-discovery-and-wait.md). After launch wait for the terminal of the same handle in the current turn, without duplicates and a polling service. STOP/NEXT from Luba are immediate: do not continue the previous experiment with a report or cleanup. This is a documentary contract; runtime is not allowed now.
<!-- END full-catalogue-learning-2026-10-27 -->

<!-- BEGIN EXECUTION-PASSPORT-2026-10-27 -->
## The full passport of the qualification TTQ02 — 27 October 2026

**RESULT_RECORDED, source `846144464a856cd3f118bcfc0165c8117b06c167`.** Host TTQ02 and `results/attempt-0001` exist; 60 real SFT updates were performed by the original acquisition N63C. T1 grew 0→22/23; Q1 stayed 0/29; Q2 grew 0→2/21. Terminal qualification1/3 at the required 2/3 **is not passed**, but the learning experiment is performed and the partial success of T1 is kept. NEXT — Q002/P01-PRIMARY-01, if the user did not assign something else. This document audit reads the saved result, it does not perform a new runtime. The former frozen-only passport with 0 updates is corrected by Luba's direct rule of 27 October: a diagnostic programme also includes real training. Do not repeat the already performed TTQ02 automatically.

**Question.** Where are the errors after the saved 60 SFT updates: in the last response token or in other positions? By "token" a BPE ID is meant, not a Unicode character. Separately establish whether part of the error is not explained by a difference of framing between the preparation and the former readout.

**Exact inputs and identities** (paths relative to `C:/Projects/llm_mvp_core`):
- Wauth: `experiments-v2/RP01-MICRO/N63C-PROBE/results-03/authority-acquired.bin`, 47,899,519 bytes, SHA256 `59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f`. This is the result of 60 updates, not the donor from `results/` after 600 updates and not the post-DPO/post-SFT arm.
- W0: `training-artifacts/models/csharp-code-documentation/ilearning-unit/rp01-csharp-small/v1/checkpoints/000001/weights.bin`, 47,899,519 bytes, SHA256 `a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911`; next to it `manifest.json`, manifest identity `c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d`.
- `config/code-documentation/generation-v1.json`, SHA256 `e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40`; `config/code-documentation/tokenizer.json`, SHA256 `e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066`.
- Primary acquisition evidence: `experiments-v2/RP01-MICRO/N63C-PROBE/results-03/n63c-probe.json` and `report.md`. The saved exact-view Wauth: T1=22/23, Q1=0/29, Q2=2/21 correct tokens; positional logits are not presented in this summary.
- Fixture: `C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-ingress-and-retention-review/ingress/fixtures/correction-collision.json`, SHA256 `fcf2e07aa283ad40622b7c05eee738d0c490c5c2448f686fde935775ecff1992`. The status DESIGN_FIXTURE_NOT_ADMITTED_DPO_MATERIAL is kept: the reader does not turn it into a training admission.

**TRAIN history / EXAM / gold.** The already trained T1: prompt `// file: Abs.cs`, chosen `static int Abs(int n)=>n<0?-n:n;`. Two additional frozen probes: Q1 prompt `// file: Magnitude.cs`, chosen `static int Magnitude(int x)=>x<0?-x:x;`; Q2 prompt `// file: Sign.cs`, chosen `static int Sign(int x)=>x<0?-1:1;`. The gold of each target is the exact token ID of the corresponding literal chosen. This is a check of the teacher-forced reproduction of these rows, not a free solution of Abs and not a proof of the logic of Sign at x=0. The rejected texts are not evaluated and not trained.

**The model and the start.** Native `03.TransformerModel/LlmModel.cs::LoadCheckpoint/Forward`, tokenizer `01.Tokenizer/BpeTokenizer.cs::ValidateAndLoadCanonicalArtifact/Encode`. The configuration is actually **V629/C2048/H512/L4/Q8/KV2/FF1408**, RoPE10000/RMS1e-5, q/v LoRA rank8/alpha16/dropout0; seeds20261014 by generation-v1. The old V256 below belongs to another family. The native checkpoint entries are loaded into a shape-correct local model; the canonical START/publication are not called. For the learning programme the start is **W0**, a new optimizer as in the original acquisition; this is a repetition of the original preparation, not a weights-only continuation of Wauth. Wauth is loaded as a separate frozen instance only as an independent historical reference. The state W0→Wtrained must change; unchangedness is required during the diagnostic readout, and not through the training.

**The mandatory learning stretch by the original.** Native `Trainer.TrainSupervisedNextTokenStep`, only T1, `Encode(prompt+LF+chosen)` jointly, weight1; up to 60 updates. Batch1/Seq2048/Warmup0/TotalSteps60/GradAccum1/Clip1, LR=.003 constant; AdamW beta1=.9/beta2=.95/decay=.01/eps1e-8. Every 10 updates one exact-DPO readout of T1; an early stop only if **all** response tokens of T1 are right in the exact framing. Joint-LF is used for training, but not for the stop predicate. Do not change the criterion to "the last token is right" or "the joint view is all right": the saved first attempt stopped this way at 10 instead of 60. Do not increase 60 up to PASS. After training compare Wtrained with the frozen Wauth and W0; do not mask an absent success of separate EXAM by a TRAIN success.

**Two declared framing views, not two training arms.**
1. Primary exact-DPO view: separately Encode(prompt) and Encode(chosen), then concat without a separator; the response mask by the chosen segment, as `11.DPO/Models/DpoExactPairMaterial.cs`. The new reader forms descriptive IDs/masks and does not issue a mutation admission.
2. Diagnostic acquisition view: joint Encode(prompt+LF+chosen), as `35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:124`. Determine the response positions by the exact UTF8 spans of the tokens; a token crossing the boundary is explicitly marked, and not silently counted as a clean response.

For both views obtain the full native Forward at the same weights. For a response token at the absolute position j the oracle reads logits[j-1], including the last target. The last row of logits after the end of the sequence does not become a new target. Check the bytes/framing/response spans before the first forward; an incompatibility means terminal INCOMPATIBLE without a replacement of tokenizer/config/donor.

**The full finite budget and the actual accounting.** Up to 60 SFT updates/60Backward/60training Forward inside the Trainer; DPO0/external teacher0/Generate0. Three states W0/Wtrained/frozen Wauth ×3rows×2views give 18 diagnostic Forward; up to 6 stop checks add 6. In total at 60 updates **84Forward =60training+24diagnostic**, and not 24 in total. The field of the saved `metrics.forwards_performed=24` counts only explicit ReadRow, this is not the full cost of training. No per-token model calls. The historical 2DPO+40armSFT from N63C are not repeated. The deadline total≤1200s is kept; actual60updates are obtained inside it. At a new separately assigned repetition keep the former output and create a new attempt, do not erase `before-correction/`.

**Oracle and outcome.** On each of the 18 panel rows keep the response position, UTF8 span, gold/predicted ID, decoded token bytes, gold rank over 629 logits, top1 and the full-response correct count; ties — the lowest token ID, separately strict-rank ties. An independent evaluator checks target j/logits[j−1] and the terminal mask without a new model call. Qualification: Wtrained guesses the terminal token at least on 2 of 3 rows of the exact view, and the correctness of each such row is not worse than W0 by more than 1. Wauth is a separate historical reference. Actually qualification FAIL1/3, T1 success0→22/23, Q1 zero→zero is not a learning success. A Joint-LF success does not qualify the exact-DPO view. The error of T1 is in the middle, not in the last position; it is about a BPE token, not a Unicode letter. The failure is limited to this checkpoint/material/view, not to the whole family of models.

**Sources of the result:** [report](../../../../../experiments-v2/RP01-MICRO/TTQ02/results/attempt-0001/report.md), [metrics](../../../../../experiments-v2/RP01-MICRO/TTQ02/results/attempt-0001/metrics.json), [Program](../../../../../experiments-v2/RP01-MICRO/TTQ02/Program.cs), [the audit of the new learning contract and TTQ02](../reviews/2026-10-27-diagnostic-learning-contract-review.md). The coincidence `state_digest_trained`/`state_digest_saved_auth` confirms the equality of the observed projection of the model state, not an independent check of the optimizer/RNG/all files. The line "byte by byte" in the author's report does not widen this scope.

**The existing host and result.** H=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02`; R=`H/results/attempt-0001`; entry=`H/Run-Experiment.ps1`. In 846144464a8 there are `Experiment.csproj`, `Program.cs`, the launcher, input-manifest/per-position/metrics/status/training-progress/report and `before-correction`. The former record about the absence of H is outdated. Now read the saved receipt; do not recreate the host and do not repeat the entry. Below the command of the existing launcher is kept as a reference, **not NEXT and not a command of the current document session**:
```powershell
pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02/Run-Experiment.ps1"
```
This is RECORDED_RESULT. A future repetition requires a separate assignment and a new output; do not consider the existing launcher safe for a repeated write as long as its output contract is not checked. A success/failure of qualification does not launch the next DPO experiment automatically: in the allowed queue NEXT=Q002/P01-PRIMARY-01. [The common contract](../34-P-experiment-execution-contract.md): default executor model, a Russian-language report, STOP/NEXT, waiting for the original handle. The current phase stays research and Markdown.
<!-- END EXECUTION-PASSPORT-2026-10-27 -->

---


25 October 2026. A corrected setup of the open goal of the experiment 43, assigned by the audit
["Which experiments 1–129 must be performed anew"](../../2026-10-25-rerun-audit-01-129.md).
The former card `DPO-TERMINAL-TARGET-QUALIFIED-01` **does not change**; the former results
`SC01` and `SC02` **are not deleted**. The former scenario is not repeated.

This card is written **before** any run and does not change after the run.

## The main thing: the question and the factor were incompatible by design

The audit said that on the assigned material the factor is indistinguishable, and at length 65 the arm A refuses
altogether. Reading the source of the bridge of the experiment shows a stronger and more useful thing,
and it changes the setup entirely.

In the passport of the bridge the two arms are described literally like this:

- the arm A — "the original full input of length T and the check of capacity T ≤ ContextLen";
- the arm B — "an input of length T−1 at the same targets of length T and the check of capacity T−1 ≤ ContextLen".

Let us analyse what this means for training, at the capacity of the model C = 64.

**The case T ≤ 64 (both arms work).** The arm A feeds T characters and gets T rows
of predictions. The row with the number T−2 predicts the last character of the answer; the row T−1
predicts a character beyond the end of the sequence, which does not exist, and it is closed by the mask. The arm B
feeds T−1 characters and gets T−1 rows; the last character is still predicted by the row T−2.
**The set of real targets that get a gradient coincides in the arms.** Only the extra
closed row differs.

**The case T = 65 (the only one where the arms differ).** The arm A does not pass the check
of capacity and does nothing. The arm B feeds 64 characters, gets 64 rows, and the row 63
predicts the 65th character. This is not a comparison of training at an equal dose, but a comparison of a refusal with
work.

Hence the conclusion, which is the main result of this re-setup:

> **The factor "shifted input" at no length changes which real target gets
> a gradient.** It changes only the threshold of capacity. Therefore a consistent comparison of A and B by
> the training of the last character is impossible **by design**, and not because of an unlucky choice
> of the length 64.

The measurement of the former run confirms this independently: at length 64 the arms diverged in
the eighth digit after the decimal point (the surprisal of the answer 4.113788016764364 against
4.113787974655483), the losses of the first and the two-hundredth preference step coincided to zero, the ranks
of the last character coincided. The different fingerprints of the weights are explained by another order of adding the numbers
with a floating point.

**What follows from this for the assignment.** The original question "does preference training distinguish
the last character at a shifted input" **is withdrawn as incorrectly set**, and not
transferred to another length. Replacing the length 64 with 65 is useless: there is no arm A there.

## What is already closed and need not be repeated

| Question | Where measured | Result |
|---|---|---|
| Does the shifted input widen the admission by length | `SC01` | Yes: the length 65 is accepted, a partial result 3/49 → 4/49 |
| Will this model master the last character at training with a teacher | `SC02`, `results-02` | No: 2000 updates, eighty inspections, each time 0 of 2; the loss 5.52 → 4.31 and a plateau; the rank of the right last character 100 and 41 |
| Does preference training move the preference at the last position | `SC02`, `results-02` | Yes: the gap 0.223611 → 0.391076 and 0.399679 → 0.418243; the rank of the rejected one worsened 113 → 122 and 66 → 68 |

These three results are kept. Not one of them requires a new expense.

## What is set instead of the withdrawn question

What stays open is not "what the shifted input does", but something else: **is a model of this
family able at all to learn the last character of the answer, and if yes — at which configuration.** Without an answer to
this any comparison of training factors at the last position will measure the ceiling of the model, and
not the factor.

Therefore **a qualification experiment of the donor** is assigned, and only it. It does not compare A and B and
does not touch the factor of the shifted input.

### The single studied question

Does the parent checkpoint saved in the repository, which is used by
the thread about the collision of corrections, master **the last character** of the answer — or does its permanent error sit in
the middle of the answer.

The basis for choosing this candidate: this is the only model in this family about which
it is known from the saved data that it masters the answer characters — 22 of 23 after sixty
lessons of acquisition. What is **not** known from the saved data: which exact position
stays wrong. The counter "22 of 23" does not say this.

Important: the audit directly warns that a suitable compatible donor is **not established** by it, and
that the signal targets of other nodes cannot be declared a replacement without a check of the task, the vocabulary and
the configuration. This card does not declare the candidate ready — it makes its check
the content of the experiment.

### Three mandatory corrections named by the audit

1. **The qualification becomes a hard condition, and not a record.** In the former bridge the call
   of acquisition stood on the line 164, then only the equality of the states of the policy and
   the reference was checked (lines 165–168), and preference training continued regardless of whether
   the start qualified. Result: `qualified=false`, `qualified_at_update=-1`, the last
   character 0 of 2 — and still 200 preference steps per arm. In the new setup at
   a failed qualification **the comparison does not start at all**, the run ends with a record
   of the refusal, and this is a declared allowed outcome.
2. **The preparation is performed once.** In the former bridge the lines 457–479 trained the policy 2000
   times, then the reference 2000 times, and so in each arm: 8000 training applications plus 400
   preference steps, that is, 8400, whereas in the raw expense
   `optimizer_updates=200` is recorded. In the new setup one explicitly limited producer phase
   creates the state **once**, saves the weights, the state of the optimizer and of the generator,
   the vocabulary, the configuration, the reading of the qualification and the expense; the consumers get independent
   loads of this state. There must not be four identical trainings.
3. **The expense is declared in full.** The report must name all training applications: the preparation,
   the lessons and the preference steps separately, and not only the last number.

### The yardsticks declared in advance

1. **The position of the permanent error.** For each row of the material — the number of the position of the answer that
   stays wrong after the acquisition, and whether it is the last one.
2. **The rank of the right last character** before and after the acquisition. This is the same yardstick by which
   the former model gave 100 and 41, that is, a failure.
3. **Whether the last character is guessed** as the first place among the whole vocabulary: yes or no, for each
   row.
4. **The number of correct characters of the answer** as a whole, to see whether the last position is not bought
   at the price of the others.
5. **The full expense:** the lessons of the preparation, the lessons of the consumers, the preference steps — as three
   separate numbers.

### What to count as a result

- **The donor is qualified** if the last character is guessed as the first place at least on two
  different rows of the material, and this is not achieved by worsening the other positions by more than
  one character.
- **The donor is not qualified** in any other case. This is **an allowed and useful outcome**: it
  closes the question "is there a model in the family able to learn the last character" with the answer
  "none known", and then the next step is a product decision about the configuration, and not one more
  run.

### The main prediction

**The donor does not qualify: the permanent error of 22 of 23 sits exactly in the last position.**

The basis. The last character of the answer is the only position that has no right context, and
in the former model it was exactly this character that gave the rank 100 and 41 at a plateau of losses. The models share the family:
the same vocabulary 256, the same transformer architecture of the project, the same low-rank adapters.
The difference in size can raise the total number of correct characters from 0 to 22 and still not close
the position deprived of the right context.

The point estimate: the last character is not guessed on any row; the rank of the right last
character stays above ten.

### Competing predictions

1. **The donor qualifies.** The last character is guessed on two or more rows, and the permanent
   error sits in the middle. Then a qualified start in this family is reachable, and one can
   set a separate experiment about the training of the last position — but already with another, really
   distinguishable factor, and not with the shifted input.
2. **The qualification is partial.** The last character is guessed on exactly one row. Then the donor is not
   accepted, but it is known that the ceiling depends on the material, and the next step is a selection of
   the material, and not of the configuration.
3. **The donor is incompatible.** The vocabulary, the context length or the design of the material do not allow
   setting the question without changing the configuration. Then the run ends with a record of
   incompatibility without training, and this is a result too.

### Limitations declared in advance

1. **This is a qualification experiment, and not a comparison.** It does not answer which training factor
   works better at the last position. It answers only whether there exists in the family a
   start at which such a question can be asked at all.
2. **The candidate donor is not declared suitable.** The compatibility by task, vocabulary and configuration
   is checked inside the run and may not be confirmed.
3. **An increase of the hidden size, of the rank of the adapters, of the learning rate or an unfreezing of
   the output head are not assigned in this card.** The audit directly names them separate
   factors, and not a proof that "the model is not able". If the qualification fails, the choice of
   the configuration is a product decision of Luba, and not a correction inside this card.
4. **A negative outcome is not a refusal of the run** and does not require a repetition.
5. **All readings are taken with a forced feeding of the right prefix**; free
   generation is not measured.
6. This is a diagnostic instrument. The product code does not change, the former cards and the former
   results do not change.

## What this card consciously does NOT assign

- It does not assign a repetition of the former commands of the experiment 43 in any form.
- It does not assign a comparison of A and B at the length 65: there is no arm A there.
- It does not assign the choice of a new configuration of the model.
- It does not declare ready any budget beyond the yardsticks named here.

## The boundary of this re-setup

The analysis of the design of the factor is made by reading the source of the bridge and the saved report. No new
training, no new call of the model and no new measurements took place when this card was written.
The statement "the factor is indistinguishable at any length" is derived from the text of the passport of the bridge and the form
of the capacity check; it is checkable by the same reading and is refuted if a path is found in the code
at which the dropped row carries a real target.

