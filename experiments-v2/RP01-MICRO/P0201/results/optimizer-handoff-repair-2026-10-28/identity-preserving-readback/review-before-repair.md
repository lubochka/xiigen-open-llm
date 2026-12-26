# An independent review before the identity repair: 2026-10-28

The author: `/root/p02_review`. The packet was passed by the parent `/root` to the executor `/root/next_experiment`. Below the received substantive packet is kept; the formatting of the references was shortened by the parent to path:line. This is **one independent review before the repair**, not a check of a new diff/recovery and not a full personal reload of the reviewer.

There is no need to repeat 4 SFT and 8 DPO because of two RNG identities. The checked code and the saved data allow the numerical result to be kept and the repair to be checked by a separate restoration without training. The repair is not closed yet: the corrected path is not written and not executed.
My conclusion refers only to P02-PRIMARY-01 and the current candidate at HEAD 776b68fed6becf4ac1c86043954166bde6ac6bd3.

1. The substitution of the identities is a confirmed violation of the card, but not a change of the numerical RNG stream. The card demands the identities "exactly the bundle" at line 16. Program restores the donor identity, then saves the state under Compute*: lines 208–232,260,376. Bridge imposes the same new hashes at 586–603.
An independent comparison of the JSON with an integer parse confirmed: A400/B400 differ from the donor in exactly two identity fields; B404 additionally has step404, as expected. I also parsed all eight saved XRGN: A401–404/B405–408 have the right absolute steps, the original Entries and cursors0. In all of them the recomputed container identities remain.

2. No algorithmic ground for repeating the training is found. CaptureRandomState (03.TransformerModel/LlmModel.cs:286) takes the entries of the real adapters, and the hashes are arguments of the caller. RestoreRandomState (:325) checks the container identity, then the real domain/seeds and restores the cursor. The hashes are not passed into the computation of the seed, of Forward or of AdamW. Additionally, for this dropout0 Dropout.Forward (00.TensorCore/Layers/Dropout.cs:54) returns the input without a random mask.
DpoContinuationProof (11.DPO/DpoTrainer.cs:155) connects the exact optimizer/RNG bytes and SourceMatches; there is no demand for Compute* in it. TryRestoreContinuationState (:605) accepts a restore callback and imports the optimizer. Therefore the original donor identities are compatible with the native contract. This is a conclusion drawn from the sources and artefacts, not a new runtime result.

3. The zero-update recovery must use a dedicated common preparation. The current RunArmPreferenceUpdates rejects updateCount<1 at bridge:476. One should not simply weaken this guard and declare a zero cycle a training. The minimal repair is to take the common admission → recipient/profile → proof → native trainer → restore out into one path; the training calls it before the loop, the recovery finishes the work after the readback. Keep the fresh authority/lease, the source-byte binding, the effective optimizer settings and the immutable S0 reference.
The expected identities must come from the checked donor bundle and not only from the very snapshot being repaired: otherwise two agreed arbitrary strings will close the check on themselves.

4. Two initial handoffs are sufficient for the narrow repair of A400/B404; the final states require a separate scope of the claim. The final dpo_random_state_step_000404.bin and 000408.bin also contain wrong identities. A check of only A400/B404 does not prove that the corrected code restored the final A404/B408. The numerical results are not lost because of this.
If what is being closed is exactly the fitness of the final states for a continuation, I recommend that the same zero-update recovery additionally restore A404 and B408, saving the corrected containers separately. It comes out as four restorations instead of two, still 0 SFT, 0 DPO, 0 Forward/Backward, 0 generation/scoring, 0 optimizer updates. The intermediate historical checkpoints need not be rewritten. If the scope is left at two states, the summary must be explicitly limited to the corrected input handoff.

5. The saved experiment confirms the updates but not an improvement of the quality or a speed-up. The observations that were read show A400→404 and B404→408; the native totals are 32 policy Forward, 8 reference Forward, 32 Backward, 8 optimizer calls. The four saved panels confirm the identical answers +,+,-,- and accuracy2/4. The reference is really created as a separate copy of S0 and is checked after the arms: Program239,337,396.
The interpretation of the report about the pre-update loss/reward, the local and absolute steps, the absence of the generation panel of B404 and the unequal full price of the arms is correct. The historical "800 bootstrap" should not be claimed for P02: it is enough to say "a ready S400 is used; new bootstrap updates0". sft-cost.json really contains wall993.9141 ms/CPU437.5 ms/allocated26700784; the legacy cost fields contradict it.

The next bounded repair:

— Change Program/bridge: keep the donor identities in all capture/restore callbacks, with the numerical parameters and settings preserved.
— Create a separate, explicitly marked recovery output. Copy the original weights/optimizer without a change of the bytes; transform only two RNG identities, keeping the version, algorithm, entries and absolute step. The provenance must name the original files, the change and the connection with the previous numerical run.
— Really restore A400/B404 through the common corrected native path; for the fitness of the final results add A404/B408. Compare the weights, the whole portable optimizer, the RNG payload and the S0 reference after the restoration. The success must be accompanied by zero training/computing calls.
— Correct the cost/reader writer and the UTF-8 on the side of the producer, then check a Russian string through the same capture runner. The runner already has the UTF-8 decoder/write set; this turned out to be not enough. Leave the old run.log as it is.
— Separate two facts in the report: "the numerical results are obtained before the correction of the identities" and "the corrected handoff is checked separately without additional model calls". After a particular diff/readback a repeated narrow review is needed.

Read directly are the target sections of the card, the whole report, the listed JSON/receipts, the relevant stretches of Program/bridge/runner and the native RNG/proof/recipient/restore/publication. Three live sources matched the executed-source byte for byte. The Review/architecture instructions are read selectively; the initial attempt of a full output of the review skills was truncated. I do not claim a full personal reload of AGENTS/CLAUDE/16 files.

```text
claim_scope: a technical review of P02 and the sufficiency of the zero-update recovery
evidence_scope: a direct reading of the sources and of the saved artefacts
count_claimed:1 bounded reviewer packet
independent_evidence_count:1
subagent_id_or_NONE:/root/p02_review
downgrade_needed: a general PASS/the full conformity to the card are not confirmed yet
```

I did not change files. I did not start any builds, tests, training, inference or recovery; I did not use nested agents.
