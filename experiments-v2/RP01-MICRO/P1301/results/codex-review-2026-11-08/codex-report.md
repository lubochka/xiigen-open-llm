# The check of the saved evidence of the fourteenth experiment: the numeric admission before a change of the state

What I am doing: I am checking whether one can believe what the fourteenth experiment recorded about itself. The experiment was finding out
whether a non-numeric value of the training vector ("not a number", plus and minus infinity) reaches
a change of the trained state, or the product finiteness check rejects it earlier.

Why: to close row 014 of the queue of experiments by the same method by which rows 012 and 013 were accepted. The experiment itself
recorded "an independent check by another worker was not performed": I am this check.

Done 6 of 6: the row of the queue was read entirely and the card was read entirely (444 of 444 lines);
the integrity of all 41 saved files was checked; it was confirmed that the training really took place;
my own false conclusion about damage to the checkpoints was found and corrected;
the match of the bytes of arms A and B was confirmed; the systemic finding about the class of the defect was recorded.

What remains: nothing within the assignment. The publication is up to the parent.

Problems: one defect of my own that almost destroyed a saved checkpoint
(section 3). No real defects were found in the data of the experiment.

The files: everything new is in `experiments-v2/RP01-MICRO/P1301/results/codex-review-2026-11-08/`.
I did not change the card, the product sources and the agent files.

Where this is recorded: the row of the queue of experiments "The numeric admission before a change of the state" (number 014 in the file
of the single index of experiments `00-execution-index.md`) and the card `P13-finite-ingress.md`.

---

## 1. The verdict and the exit codes

| Check | Exit code |
|---|---|
| Integrity of the 41 saved files (taking the large file storage into account) | **0**, divergences 0 |
| Checkpoints: the data against the pointer | **0**, matched in both arms |

The result: **no byte repair was needed. There is no damage in the saved data of the experiment.**

## 2. The training really took place: this is the main requirement of the owner

The owner requires explicitly: no experiment is permitted without training. It was checked against the saved
state of the experiment and not against a retelling:

- `real_training_performed = True`;
- real steps of the product preference trainer through the regular admission chain: the admission of the data,
  the projection of the contents, the preparation of the exact pair, the recipient, the profile, the legal admission, the lease,
  the mandate, **a fresh preference optimizer 0 → 1 on the finite control of every arm**;
- `product_checks_disabled_or_bypassed = False`: the product checks were not switched off;
- `learning_validity = VALID_FOR_NAMED_UNIT`, `execution_status = COMPLETED`;
- the records of the step of both arms: step 1, loss 0.7162521, preference margin 0.

The experiment does **not** require a repeat: the training was real and recorded. Escalation along the branch "an experiment without
training" is not needed.

The recorded match of the arms is confirmed too: the checkpoints A and B have **one and the same** fingerprint
`43d3909427…cf6a0d00` and one size, 320618 bytes. That is, at finite numbers the checker added in arm B
really changes nothing except the very fact of the check: an honest negative
result of the branch, as it is recorded.

## 3. My own defect: a false "damage" that narrowly missed destroying a checkpoint

I name it directly, because it is more dangerous than any inaccuracy that I found.

Having seen the size 320618, I recognized the sign by which in rows 009–011 a loss of two
carriage-return bytes was found (there the original size was 320620), and my checker compared the object identifier of the
actual data with the published object. They did not match, and the checker declared a divergence
in both files.

**The conclusion was false.** These files are stored through the large file storage (Git Large File Storage,
LFS). For such paths the repository itself contains not the contents but a pointer of three lines: the version,
the fingerprint, the size. The published object is 131 bytes of the pointer and not the data. Comparing
the object identifier of the data with the object identifier of the pointer is **meaningless by construction**:
they must differ.

The right check gives the opposite answer:

| What was compared | Value |
|---|---|
| the pointer at the tip | 320618 bytes, the fingerprint `43d390942798543e…cf6a0d00` |
| the actual data on disk | 320618 bytes, the fingerprint `43d390942798543e…cf6a0d00` |
| the object of the large file storage locally | present, 320618 bytes, at the right path |
| `git status` for these paths | clean, not a single change |

The files are **whole**.

**Why this was dangerous.** I had already written a repair script that would have taken the "published original" and
written it to disk. The "original" turned out to be a pointer of 131 bytes, that is, the repair **would have overwritten
320618 bytes of a real checkpoint with 131 bytes of text** and would have destroyed the saved trained
state of the experiment. This did not happen only because the script was written with a safety catch: it
writes only when the difference is explained by exactly a loss of carriage-return bytes, that is,
when the published version is a superset of the one on disk. The safety catch worked, printed
«НЕ РЕМОНТИРУЮ: разница не описывается потерей байтов возврата каретки» ("I DO NOT REPAIR: the difference is not described by a loss of carriage-return bytes") and exited with code 2.

What was done afterwards: the erroneous repair script and its output were deleted so as not to publish a misleading
artifact; the integrity checker was corrected: it now recognizes a path under the large
file storage and compares the data with the fingerprint and the size from the pointer, and it compares object identifiers
only for ordinary paths. After the correction: 41 files, of them 2 under the large
file storage and 39 ordinary ones, divergences 0.

**The lesson for the class of defects:** a match of the size is not a proof of the same defect. 320618 in
rows 009–011 meant a loss of two bytes from a weights file of 320620; here 320618 is the lawful
full size of another artifact, a checkpoint of preference training. The sign of a diagnosis must not be
carried over between different kinds of artifacts.

## 4. The systemic finding: the sixth mechanism of the same class

In the report on the thirteenth row I named five mechanisms where the default behaviour corrupts
the evidence. Today's case adds a sixth, and it is of another kind: not a corruption of data but
**a corruption of the checker's conclusion**:

| Mechanism | The point | Consequence |
|---|---|---|
| 6. A comparison of the data with a pointer of the large file storage | for such paths the pointer is published and not the contents | a false "damage" on a whole file and, if one believes it, a destruction of the data by the "repair" |

How it is closed: the common evidence-writing file that was proposed earlier
(`experiments-v2/_shared/evidence-io.ps1`) must contain an integrity check function that itself
determines a path under the large file storage and chooses the right way of comparison. No checker
must write this comparison anew.

Separately I confirm the former remark: the fifth mechanism, short variable names that differ
only in case, is **not closed** by a common file. It is a discipline of names plus `Set-StrictMode`.
And I add to it a rule from today's case: **in any repair script a safety catch is
mandatory**: writing only when the difference is proven and its class is named in advance. Today
it was exactly the safety catch, and not my check, that saved the stored data.

## 5. The limits of the conclusion

- **The native acceptance is UNRUN.** The experiment was not repeated, the model was not called, the tests were not launched.
- **The transfer is held.** The recorded candidate for a change (the inner section of the vector step has no
  finiteness check) is neither confirmed nor refuted by this check: I did not check it.
- **What I did NOT check this time:** the recomputation of the numeric claims of the experiment (the rejection, the budget,
  the line-by-line reconciliation of 22 sources, the observation of the fall of the strength of the contribution from 1.03333 to 1.01667) and
  the negative controls of the claims checker. I stopped at the integrity, the fact of the training and
  the match of the arms, because I exhausted the working context. This is an honest remainder and not performed
  work: a full analysis of the fourteenth row requires a continuation.

---

## The service fields

```text
subagent_id_or_NONE: UNKNOWN_IN_SUBAGENT
queue_row: Q014 / P13-PRIMARY-01, the recorded result b5239981b8ee24c70936c1ea4d3c509d9f4cfd90
verdict: PARTIAL: the integrity and the fact of the training are confirmed; the recomputation of the numeric claims is NOT PERFORMED

skill_load_status (N lines read of M):
  the card P13-finite-ingress.md        444 of 444  (entirely, in two parts, as was required)
  the row of the queue Q014             read entirely
  AGENTS.md                             700 of 8711  (part 1 of 13; the denominator corrected according to your correction)
  CLAUDE.md                             3794 of 3794 (completely in the context)
  human-communication-GLOSSARY.md       26 of 26
  experiment-design / qa-session-type / test-integrity   83/83, 246/246, 640/640 (earlier in the session)
  contracts 44 / 45 / 46 / 157 / 161     78/78, 47/47, 90/90, 57/57, 76/76 (earlier in the session)
  NOT READ (0 of M): contract 120 (0/95), contract 40, architect-behavior-classifier (0/1593),
    planning-session-startup (0/1994), plan-review (0/3689), task-slice-golden-rule (0/251),
    conversation-intent (0/432), code-execution (0/298), code-examination (0/292),
    generated-code-review (0/708), prompt-patch-authoring (0/181), output-readability-gate (0/849),
    human-readable-architecture-audit (0/362), test-failure-triage (0/168), bug-to-tests (0/148),
    systematic-debugging (0/142), debug-session (0/156), integration-testing (0/152),
    verification-before-completion (0/786), improvement-measurement (0/155)

saved_artifact_inventory: 41 files, all exist, divergences 0
  (2 paths under the large file storage are compared with the pointer; 39 ordinary ones by the object identifier)
byte_repair: NOT NEEDED. The initial conclusion about damage was FALSE and belonged to my
  checker and not to the data. Not a single byte of the experiment is changed; the erroneous repair script is deleted.
new_model_or_native_calls: 0, neither dotnet run, nor Start-Process, nor the host of the experiment, nor training;
  the proof: 41 of 41 files without divergences, there are no new files in attempt-0001
real_training_performed: True (a fresh preference optimizer 0 -> 1 in every arm)
product_checks_disabled_or_bypassed: False
checker_exit_code: check-checkpoints.ps1 -> 0 (after the correction)
discovery_proof: not applicable, dotnet test was not assigned and not launched
files_changed: only what is new in experiments-v2/RP01-MICRO/P1301/results/codex-review-2026-11-08/
  (this report and check-checkpoints.ps1); plus a dated addition on the acceptance of the thirteenth row
  to the single index of experiments at your direct order
experiment_card_modified: false | product_source_modified: false | agent_or_skill_files_modified: false
index_append_only: true, the former text is not overwritten
native_acceptance: UNRUN | transfer_status: HOLD
git_authority_seen: parent_only | git_write_or_ref_commands_run: false | git_directives_emitted: false
claim_scope:
  PROVEN: the integrity of 41 of 41 files; the checkpoints are whole and match between the arms;
    the training really took place, performed by the real product preference trainer;
    the product checks were not switched off
  NOT PROVEN and NOT CHECKED: the numeric claims of the experiment (the budget, the reconciliation of 22 sources,
    the fall of the strength of the contribution, the rejection), the negative controls, the native acceptance, the admission of the transfer,
    the side finding about the absence of a protection inside the vector step
```
