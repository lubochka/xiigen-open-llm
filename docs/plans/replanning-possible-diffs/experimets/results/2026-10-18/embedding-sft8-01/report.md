# Embedding: the result of 8 lessons on the full live model

**Right answers: 0/24 before the fix and 0/24 after.** The user's criterion "not fewer right answers" is met. An improvement of the subject accuracy was not observed (NO_OBSERVED_GAIN). Embedding now really gets the gradient and is updated; this is measured in the full LlmModel, and not only on a small matrix.

In each arm: a new process, the same saved C50 and the native tokenizer, exactly 8 real SFT updates through Trainer.TrainSupervisedNextTokenStep and 24 independent answers of TextGenerator. This is full-model SFT: 4 Transformer blocks, hidden 512, 55 trainable tensors (39 base + 16 LoRA), 11 974 144 scalar parameters. The topology of the saved RP01 was not reduced. Its ordinary DPO with a frozen base is not called fixed by this comparison.

The result 0/24 → 0/24 belongs to a separate launch of the neural weights of C50. It does not replace or worsen the former 19/24 of the Executor memory. Here two executions of one neural model are compared. The causes of the absence of right translations are not established by this experiment; there are no grounds to explain them by the number of 8 lessons alone.

| Check | Before | After |
|---|---:|---:|
| Right answers on the 8 studied tasks | 0/8 | 0/8 |
| Right answers on the 16 non-training tasks | 0/16 | 0/16 |
| Right answers: close phrasings | 0/3 | 0/3 |
| Right answers: combinations of familiar parts | 0/8 | 0/8 |
| Right answers: edge cases | 0/5 | 0/5 |
| Parameters reachable from the native logits | 54/55 | 55/55 |
| Tensors with changed weights | 54/55 | 55/55 |
| Changed embedding coordinates | 0 | 38400 |
| Maximal change of the embedding | 0 | 0.0000797659158706665 |
| Numerical guard: coordinate × h | 0/24 (Grad=null) | 24/24 |

Right gained IDs: none; lost IDs: none. Matching texts: 3/24. The full answers are kept without corrections in [the table of 24 cases](answers.md) and [raw before](before/raw-outputs.json) / [raw after](after/raw-outputs.json). Part of the texts contain U+FFFD and control characters; the table shows their JSON escaping. These are not successful translations. The open 8 TRAIN recall are not passed off as an independent exam; the other 16 were not given to training. The rubric of P125 and gold are unchanged. The adaptation of the scorer only counts a successfully generated non-empty text as an answer; it does not imitate any real Flow/verifier verdict.

Check of the evaluation: all 48 answers have a successful native receipt GenerateDetailed and a non-empty text. The direct normalized comparison with the frozen accepted gives 0 matches in each arm regardless of the success flag of the generation. In addition the author read all 48 full texts: these are incoherent fragments of code/English words with damaged characters, without conveying the required Russian meaning. The zero is not obtained from absent fields of TranslationMachine and does not depend on the requirement of a literal match in these observations. This is the author's meaning reading, not an external judge and not an independent review.

The change is only in `00.TensorCore/Layers/Embedding.cs`: the result of gather is linked with Weight; backward sums the contributions of repeated IDs into the row of the table. The IDs are kept at forward; a frozen table does not get the link/gradient. Linear bias, DPO, verifier, thresholds and the mechanisms of the translation memory did not change. The source before is kept; the baseline DLL/PDB and runtime stay local.

The causal check: both sides started from the same weights/RNG/config/tokenizer and token IDs; LoRA dropout=0. The fresh AdamW has weightDecay=0, therefore the movement of the embedding is not explained by weight decay. Already the first after update changed 18944 coordinates, created a state for the embedding and kept the same first loss 7.7864347. A separate native backward after 8 updates without the optimizer confirmed a non-zero gradient of the embedding; this is a diagnostic pass, not a ninth lesson. Before, it was absent. The frozen, repeated-ID, unused-row finite-difference guard was checked separately. [Checks of sameness](validation.json), [the gradient after](after/native-gradient-probe.json), [component guard](after/component-guard.json).

| Raw costs | Before | After |
|---|---:|---:|
| Full native harness, ms | 142083.406 | 149435.764 |
| 8 updates, ms | 24505.350 | 24391.593 |
| 24 answers, ms | 112946.023 | 118968.047 |
| Mean online TRAIN loss | 7.017 | 6.988 |
| Peak working set of the process, bytes | 1737625600 | 1826639872 |
| Maximal observed sum of the group RAM, bytes | 1745084416 | 1836838912 |
| Saved checkpoint, bytes | 47899519 | 47899519 |

These are single measurements with JIT and the launch order; a speed-up/slow-down is not claimed. The full harness includes training, answers, loading/saving and diagnostics; the sum of the step times is separate. The sampler observes the process and the descendants by parent PID and can miss short-lived children; it does not measure the full peak of the group, of the build, of the computer or of the whole work of the author/model. managedAllocatedBytes in raw are the accumulated allocations over the life of the process, not simultaneously occupied RAM. VRAM N/A, GPU was not used. Units/Flow were not created: the native neural trainer and generator were checked. Layers: 4 blocks; the numbers of tensors are given separately. The full steps, allocations/CPU/process receipts are next to them.

The preparation kept the errors: build 1, an ambiguous Parameter; build 2, Decode accepts List<int>; build 3 succeeded. Two native attempts ended before the first lesson: a name conflict Config/config when writing the JSON and a mismatch of the semantic name of the embedding with the public version-one key `base.000000`. Both failure receipts record 0 issued/completed steps and 0 answers; then only the harness wrapper was fixed. Builds 4/5 succeeded. Only the completed before/after performed training. After the baseline the only build of the product is the isolated TensorCore, 0 warnings/errors. [Commands and attempts](commands.md).

The checkpoint C50 SHA256 `6f4d0284ea823ba99932b0f28576855c14205703115b48c983c7a9f03749179b` is kept; its original bytes did not change. Config/tokenizer did not change. The after runtime and the trained checkpoint are kept locally for a separate next comparison; the current package does not change bias and does not launch DPO. Requested gpt-6-astra / ultra; there is no runtime attestation. The independent reading/decision of the parent follow separately; this worker did not perform commit/push.
