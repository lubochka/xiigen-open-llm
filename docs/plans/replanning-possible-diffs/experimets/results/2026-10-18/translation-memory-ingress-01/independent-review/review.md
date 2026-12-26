# The independent review of the delivery of the parts of a lesson

18.10.2026. Reviewer: `/root/translation_ingress_review`. Requested model/effort: `gpt-6-astra / ultra`; there is no runtime attestation of the model. The checked candidate: `2487d2c43ba76f3efe31d2355188355952e42100`.

**Accepted in the checked scope; no blockers found.** The change delivers 16 already set correspondences of parts from the same 8 lessons into the existing Executor memory. The independent recomputation of the saved answers confirms **11/24 → 19/24**, gained `ev01`–`ev08`, lost `[]`. This is one independent reading of the code and the evidence, without a repeated execution of the program.

## The code and the actual consumers

- In `27.TranslationDomain.Tools/Program.cs:4465–4469` the reader reads the optional `phrase_mappings`; the absence of the field and `null` give `null`. In `:5146–5147` the field of the row has the type `IReadOnlyList<ExecutorPhraseMapping>?` and the default `null`; in `:4687` the builder passes it to `ExecutorOutput`.
- Two CLI consumers exist: the routes `:71` and `:80` lead to regeneration and continue-training. The first calls reader/builder/training in `:2379/:2387/:2393`; the second in `:4113/:4163/:4169`. The presence of these calls was checked by the code; the full CLI was not launched by this review or by the author's measurement.
- The diff of the candidate relative to the parent contains in the directories Domain/Tools only these three changes `Program.cs`. `TranslationMachine.TrainStructuredBatchAsync` calls the trainer in `27.TranslationDomain/TranslationMachine.cs:107–112`; the existing `TrainOnExample` keeps the mapping through `AddPhraseMapping` in `TranslationTrainedUnits.cs:453–455`. The existing composition begins in `:798`. These implementations are not changed.
- The saved 8 `legacy-examples.json` are bytewise equal between the versions. The absence of the optional field was checked by the author's converter; `null` and `[]` are confirmed only by a static reading of the branch parser/foreach; there is no separate runtime proof for them in the checked package. This is not hidden as a performed test.

## The independent reconciliation of the saved data

The recomputation was performed in memory, without writing into the author's artifacts and without launching `score.cjs` as a whole.

| Check | Result |
|---|---|
| All 8 records of input-hashes | Matched the current bytes |
| All 74 records of artifact-hashes | Matched the current bytes |
| All 70 saved baseline binaries | Matched the manifest |
| `train.json`, `eval-inputs.json`, `panel-gold.json`, `score.cjs` | Bytewise equal to the original P125 |
| Gzip corpus and legacy | The unpacked bytes equal the saved JSONL |
| 8 lessons P125 → corpus → materialized examples | The order, source/chosen, 16 mappings are kept; SVO is kept |
| Before/after materialized examples | Only `ChosenOutputJson.PhraseMappings` differ: 0 → 16 |
| Initial checkpoint JSON | Equal after excluding the single field `exported_at_utc` |
| 24 inputs of the panel | Identical by ordered `id`, `bucket`, `source` in both raw |
| The frozen scorer from P125 on both raw | All saved score fields were reproduced exactly |
| Right / accepted | 11/12 → 19/22; coverage 12/24 → 22/24 |
| Accepted wrong | `cc03` → `cc01`, `cc03`, `cc04` |
| Checkpoint hashes from the state receipts | Matched for all three states of both arms |

In the receipts of both arms after training: version 0.1.1, 8 exact entries, 24 KNN entries, 8 identities, 1 batch; phrase entries 0 → 16. The canonical trained/after-eval hashes inside each arm are equal. The initial canonical receipts equal `4eaf4c3c37dc7576f96f9aedb5dd902e5883984504519186a394ed7b2cfc0e42`; the reviewer independently confirmed the structural equality of the JSON, but did not re-execute the .NET serialization of this hash.

Gold is absent from the native harness: `harness/Program.cs:44–55` reads the corpus and trains; `:59–67` reads only `eval-inputs.json` and writes the native answers. `score.cjs:5–9` applies the unchanged scoring function after reading raw. The evaluation fields are not fed into the model.

## The link source → build → measurement

The whole 126-line `harness/Program.cs` was read. The checks of Tools DLL/PDB/source are in `:77–87`, of the Domain DLL/PDB and of eight source checksums in `:99–115`; a mismatch interrupts the execution before training. The guards are not switched off. Reflection calls the real private reader/builder in `:35–42`, then the native training and the ordinary orchestrator Flow in `:55/:61–65`.

The current bytes of the Tools DLL/PDB and source matched the provenance of both arms: for the baseline `source-before/Program.cs` was checked, for after the working source. The old source equals the parent git blob, the new one the candidate blob after normalizing only EOL. The Domain DLL/PDB and all 8 source checksums matched; no differences of the loaded assemblies other than Tools were found. Domain DLL SHA256: `395995130c266d23a2f6ac1b2da9e90fc4544d64524b5eb8ed38221e85182683`. The reviewer did not launch the PE/PDB reader again: the linkage relies on the viewed guards, the saved successful receipts and the independent readback of the hashes.

The saved baseline PID 21988 ended `16:04:04.7639225Z`; the before guard belongs to the old source. The first Tools build kept exit 1 / CS0006; the fixed isolation of the build ended with exit 0 in `16:06:16.3951802Z`, 6 warnings / 0 errors. After PID 23480 started in `16:06:28.9276408Z` and ended with exit 0. Harness build log: 0 warnings / 0 errors. This is a reading of the already saved build/runtime receipts, not new launches of the reviewer.

## The limits of the acceptance and of the performed review

The report correctly describes the memory training of the existing translation unit and does not claim neural training of weights, a proven speed-up, the keeping of the quality of other languages or a launch of the full CLI. The growth of accepted wrong answers is stated explicitly. The behaviour accepted by the user is not redefined: this review does not require additional guards, conditions or a repair of the verifier.

The review is limited to the delivery of the data and the saved comparison of identical lessons. New experiments, builds, tests, inference/training, a full CLI check, a check of the neural Student, commit/push were not performed. The reviewer did not check the remote publication; a separate confirmation by the parent is not passed off here as an own Git readback. The product code, binaries, checkpoint and the author's raw did not change. The only created file is this `independent-review/review.md`.

Governance coverage: a targeted reread of `AGENTS.md`, `CLAUDE.md`, all five assigned skills (`architect-behavior-classifier`, `planning-session-startup`, `plan-review`, `generated-code-review`, `output-readability-gate`) and the human communication dictionary; the first screens and the relevant sections. There was no full fresh load of all the tens of thousands of lines of these files. In addition the context-mode skill was read; it was used for reading and analysis. New subagents were not created.

```text
claim_scope: one independent code/evidence review of lesson transport at candidate 2487d2c43ba76f3efe31d2355188355952e42100
evidence_scope: exact diff/source, saved native outputs/checkpoints/provenance/build receipts, independent JSON score/hash readback
count_claimed: 1 review; 0 new product/runtime executions
independent_evidence_count: 1 reviewer packet (this file)
subagent_id_or_NONE: /root/translation_ingress_review
downgrade_needed: no; accepted scope excludes full CLI, independent rerun and neural weight learning
blockers: none in bounded review
```
