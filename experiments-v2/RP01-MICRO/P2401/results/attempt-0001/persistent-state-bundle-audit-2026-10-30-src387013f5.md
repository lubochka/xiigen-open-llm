# The saved state of the twenty-fourth experiment: the weights and the optimizer are in place, the random number generator is not saved

Date: 30 October 2026. What was done and why: the twenty-fourth experiment saved the trained start after the common preparation and called it common for both arms. Inside one process this was so. But the training can be continued from exactly the same place in a **new** process only when the whole bundle lies on disk, including the state of the random number generator. Here it is established from the files already lying there what of the bundle is present and what is not.

**Trainings, forward and backward passes, weight updates, accesses to the model: 0.** The script only reads files, computes fingerprints and writes one new file of the analysis.

## A short answer

**The bundle is not fit for an exact continuation of the training in a new process.** Of the seven mandatory parts two lie on disk: the trained weights and the moments of the optimizer with the step counter. The state of the random number generator is not there in any form, neither as a file nor as text inside the receipts. What is recorded is `persistent_bundle_incomplete: rng`.

This is an honest completed result of an inspection and not a failure. The historical training was not launched anew for the sake of a beautiful mark "complete".

## What lies in the folder of the states

The folder: `states/`. Two files in all.

| File | Size | Kind | What is in it |
|---|---|---|---|
| `S1.weights.bin` | 320 620 bytes | binary | 16 named arrays of numbers, the first is `base.token_embedding.weight` |
| `S1.optimizer.bin` | 7 384 bytes | binary | the step counter 401 and 4 named records of moments, the first is `lora.block_0000.q_proj.lora_a` |

The folders `dpo-A` and `dpo-B`, which the host of the experiment assigned to the preference trainer, are not in the folder: not one arm reached a preference step, therefore the trainer wrote nothing.

## For every binary file separately: the pointer, the contents, the match of the fingerprint

The rule of the check: a pointer to a large file is not a state. Therefore the presence of the pointer and the presence of the contents are checked as two different things.

| Check | `S1.weights.bin` | `S1.optimizer.bin` |
|---|---|---|
| The pointer is present in the saved snapshot | yes, 131 bytes | yes, 129 bytes |
| The fingerprint promised by the pointer | `387013f5558837ff93936a5829df56f81918bb1008a91b5887589a022d84c4db` | `a4462f7d865fd0e74ca8975b4d4d24798f5e9f41a61e975947dfcc658db6173b` |
| The size promised by the pointer | 320 620 | 7 384 |
| The contents are present in the working tree | yes, 320 620 bytes | yes, 7 384 bytes |
| The actual fingerprint of the contents | matched the promised one | matched the promised one |
| The actual size | matched the promised one | matched the promised one |
| The contents are present in the large file storage nearby | present, 320 620 bytes | present, 7 384 bytes |
| The text of the pointer lies inside instead of the data | no | no |

An important clarification of the former audit record. The previous analysis saw these two files as pointers and honestly noted that it did not load the binary objects themselves. Here they are loaded: **the contents are present, and they are exactly the ones promised by the pointer**. That is, these two parts of the bundle are not lost. The former wording about the pointers described the way of storing and not an absence of the data.

The limit of this check: the presence of the contents in the current working tree and in the local large file storage is proven. The ability of a fresh copy of the repository to pull the same bytes from the server was not checked separately here.

## What is not in the bundle

The mandatory parts of a full bundle are listed in the contract for future creators of states (document 101 in the folder of corrections based on experiments).

| Part of the bundle | Present | What it is proven by |
|---|---|---|
| Trainable weights and adapters | **yes** | `S1.weights.bin`, 16 named arrays, the fingerprint matched |
| Optimizer: named moments and the step counter | **yes** | `S1.optimizer.bin`, step 401, 4 records, the fingerprint matched |
| Generator: typed records, position, device | **no** | there is no snapshot file in the folder; not one file of the attempt contains a single field of the snapshot |
| Tokenizer of the text and its vocabulary | **no** | absent from the folder of the states; the vocabulary adapter is built anew by the experiment in `src/` |
| Configuration: the framing, the objective, the map of the recipient | **no** | absent from the folder of the states |
| Assigned state of the schedule | **no** | absent from the folder of the states |
| One description that links the parts | **no** | absent from the folder of the states |

For comparison: the common trained start from which this experiment began is published as a full bundle of fourteen files: the weights, the optimizer, **the snapshot of the generator as a separate file**, the vocabulary, the data, the generation settings, the manifest with the fingerprints and the receipts. The producer of that start did it right; this attempt saved only two of its parts.

## Why the state of the generator cannot be restored from the receipts

Three different facts, and each matters separately.

**First: it was not written to disk at all.** In the host of the experiment (`Program.cs`) three neighbouring lines do three different things. Line 457 saves the weights to disk. Line 459 saves the moments of the optimizer to disk. Line 458 assembles a snapshot of the generator and puts it **into a variable in memory** and not into a file. This variable lives until line 577, where it is passed to the builder of the arms, and dies together with the process.

```
457: shared.SaveCheckpoint(s1WeightsPath);                      → a file on disk
458: var s1RngJson = ... CaptureRandomState(...) ...;            → only memory
459: File.WriteAllBytes(.../"S1.optimizer.bin", ...);            → a file on disk
```

**Second: the receipts contain not a record of the generator but its one-way fingerprint.** A search over all nineteen files of the attempt did not find a single field of the snapshot of the generator: neither the kind of the record, nor the name of the stream, nor the seeds, nor the position of consumption. Instead of this the field `generator_state_sha256` occurs six times in three receipts, and all six values are the same: `66c64017a9128f8ea3c23f8b307c89d1cd07e858e7ed28c22fa9c4a2a073f659`.

A SHA-256 fingerprint is a one-way digest. The original bytes cannot be computed from it: it discards them and leaves 32 bytes from which a restoration is impossible. The fingerprint is fit only for **checking** an already available candidate and is not fit for **obtaining** a candidate. As for a text representation of the snapshot, from which the bytes are not restored automatically either but at least the numbers are visible, the receipts do not have even that.

**Third: the snapshot itself, even if it had been saved, would have recorded a wrong position.** The experiment takes the state of the generator by a call with a hard-coded position 0 (line 458 and the snapshot of the state signature), while the actual step counter of the trained start equals 401. The position field in the snapshot would describe neither the original start (400 there) nor this one (401) but zero. This is a separate defect of the record, which the contract for future creators closes by the requirement "the position is the real one".

## What was established from the fingerprint, and what this does not permit

The fingerprint does not allow the bytes to be restored but allows a candidate to be **checked**. Such a check was carried out, and it matched.

The candidate is built from an already existing artifact, the snapshot of the generator of the original start `S0.rng.json`, by a single replacement: the position field 400 is replaced by 0, the line endings and the absence of a final line ending are left as they are.

| What was computed | Value |
|---|---|
| Fingerprint of the file `S0.rng.json` as it lies | `f1a52f59651ee91b78219a6e897efcbc94f69e9a1b6259e2675a69c9cd5db9cc` |
| Fingerprint of the candidate (position 400 → 0, 759 bytes) | `66c64017a9128f8ea3c23f8b307c89d1cd07e858e7ed28c22fa9c4a2a073f659` |
| Fingerprint recorded by the receipts of the experiment | `66c64017a9128f8ea3c23f8b307c89d1cd07e858e7ed28c22fa9c4a2a073f659` |
| Match | **yes** |

**What follows from this.** The expression by which the experiment assembles the snapshot into memory (line 458) and the expression by which it computes the receipt fingerprint are literally one and the same: the same object, the same identifiers, the same position 0, the same writing settings. Between taking the signature after the common preparation and assembling the snapshot into memory there is not a single operation that consumes randomness: only the saving of the weights to disk. Therefore the receipt fingerprint `66c64017…` is the fingerprint of exactly those bytes that lay in memory. It matched the candidate, so up to the strength of SHA-256 the bytes of the snapshot are known.

Indirectly this also explains why all six fingerprints are the same: with zero dropout a step of supervised training does not consume randomness, therefore the positions of consumption in both records stayed zeros and the snapshot after the preparation matched the snapshot before it.

**What does not follow from this and what is forbidden to do.**

1. The bundle does not become full from this. There is no file with these bytes in the repository: this is exactly `persistent_bundle_incomplete: rng`.
2. The snapshot of the original start must not be substituted as it is: its position is 400, and its fingerprint is different. A substitution "as it is" would give another state.
3. A fresh seed must not be substituted, and a text representation must not be passed off as the state.
4. Writing a restored file here **was not assigned to this work and is not done by it**. The analysis of the twenty-fourth experiment required a separate proof of identity for such a conclusion; the proof is obtained here, but the restoration itself is a separate limited work with its own acceptance, and this work does not deliver it.
5. The luck of this case does not carry over to other attempts. Here the positions of consumption turned out to be zero, and the receipt accidentally kept a fingerprint fit for checking. An attempt with a nonzero dropout would not have left such a possibility at all.

## The valid comparison inside the process is preserved

The experiment built both arms by a call of one and the same builder with the same bytes of the weights and with one and the same snapshot of the generator from memory. The match of the state signatures of both arms confirms this. **This comparison was real and stays in force.** The work does not cancel it.

The work clarifies only its limit: it is fit as a proof **inside one process** and is not fit as a basis for an exact continuation **in a new process**. The conclusions of the twenty-fourth experiment about the selector of repeat lessons, the identical fused score, the erasing of the order by the mixer and the refusal because of the capacity of the window do not change from this in a single figure.

## What this work does not prove

- It does not prove that the two saved parts are fit for loading: their reading by the regular loader was not performed here, what was checked is the format of the header, the composition of the names and the fingerprints.
- It does not prove that a fresh copy of the repository will pull the large files from the server: the local presence of the contents was checked, not the remote one.
- It does not prove the completeness of any other experiment: only the twenty-fourth was inspected.
- It does not perform a reading of the bundle by a new process, which is the main condition of completeness under the contract. No new process was launched by this work.
- It neither cancels nor confirms the learning conclusions of the experiment: the learning goal stays open for the former cause, the target preference updates were 0 of 0.

## What was not changed

The historical files of the states, metrics and data of the twenty-fourth experiment are not changed by a single byte; this is checked by the fact that the snapshot of changes for the folder of the experiment was empty before this analysis was created. The cards of the experiments were not changed. In the report of the experiment there is only an added section of the clarification. The product code was not changed.

The evidence of the work: [the inspection script and its output](../../../../_runners/R29-AUDIT-R10-attempt-0001/).
