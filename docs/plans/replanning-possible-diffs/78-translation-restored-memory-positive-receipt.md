# 78. A saved continuation of memory training is found, but its "generalization" has a narrow meaning

16 October 2026. READ_ONLY_RESEARCH. The search continues 75: the historical Tatoeba caller and its raw receipt. The named private Tatoeba report from STATE39 is absent on this machine. However another independent positive path is found — `continue-translation-training` with the saved original and continued checkpoint. Neither commands nor models were launched again.

**What is confirmed:** the archive shows the addition of a new corpus pair after loading the former memory, the preservation of the old records and an answer through kNN to a non-identical string. **What it does not show:** a quality gain from the new pair, a Russian→English translation or a neural DPO/LoRA. This is a useful successful mechanism of continuing the memory, which should be kept as a separate architectural donor.

## Primary binding

- [continue-report.json](C:/Projects/llm_mvp_core/artifacts/phase38/translation-v1-continued-probe/continue-report.json) is read fully.
- [The state after the continuation](C:/Projects/llm_mvp_core/artifacts/phase38/translation-v1-continued-probe/translation-v1-continued-checkpoint.json) is analysed as JSON; the inspected KNN entries, history, identities, executor maps and common fields.
- The source before the continuation: `models/translation/translation-v1/translation-v1-checkpoint.json` **in commit** `5fa0f242b9f24c2045f4ca07742bfe6baaf48bb5`, not the present file with the same name.
- In the same commit `training-data/translation/translation-v1/corpus.jsonl.gz` contains two rows. Its SHA256 `53559e02f6f0a5eb54d85e6e424afb97c8bd1d364f5a7c8aa10c891430abd9ac` is computed anew by the Git blob and coincided with the report. The gzip was only read/unpacked in memory; the data were not imported and not rewritten.
- The present training manifest has 12 pairs and another hash `dac67097…`; substituting it into the historical proof would be an error. The retained continuation artifact between 5fa0 and the present HEAD has an empty diff.

## What changed in the saved state

| Field | Before | After |
|---|---|---|
| Version |0.1.1 |0.1.2 |
| Structured identities |safe-001 |safe-001 and safe-002 |
| KNN entries |3 representations of one lesson |6 representations of two lessons |
| Exact-source memory |`add null check ValidateToken` |Kept, `launch worker thread` added |
| History |regenerate-001, rows1 |Supplemented by continue-001, rows1 |
| accuracy_after |0.3333333333 |0.3333333333 |
| Tatoeba loop state |Not used by this proof |null |

The three former KNN records are present in after exactly; the three new ones belong to the second lesson and different signatures. These are not 6 independent lessons. The new pair: `launch worker thread → Launch worker thread.` The old lesson: `add null check ValidateToken → Add a null check to ValidateToken.` The rejected side of each row is set separately in the corpus; the further CLI creates an executor example ([BuildTranslationContinueExample4677–4694](C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/Program.cs:4677)).

[ContinueTranslationTraining4073–4125](C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/Program.cs:4073) reconciles the hash of the corpus, loads the checkpoint, collects the former ExampleIds and excludes them from the chosen rows. Then it calls TrainStructuredBatchAsync, saves the checkpoint and collects the route evidence ([4163–4191](C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/Program.cs:4163)). This is a real chain of changing the memory by the source. The matched saved states and the report support a concrete historical continuation; the executed binary is not attested by a separate hash in the read report.

## What a successful answer through kNN means

The report keeps two rows:

| Query | Adapter | Answer |
|---|---|---|
| `add null check ValidateToken` |executor-ru_en-exact-source |Add a null check to ValidateToken. |
| `add a null check before ValidateToken` |executor-ru_en-knn |Add a null check to ValidateToken. |

The second row differs from the exact source and passes through kNN. This is meaningful evidence of using the learned memory on a variant of the wording, and not only of a successful saving of a file.

But both probes belong **to the old safe-001**, which was already in the original checkpoint. They do not check the new safe-002 and do not contain a paired before/after result. So a successful probe cannot be passed off as a quality gain caused by the lesson just added.

Besides, the corpus and the probe pass English source/target at `source_language=ru`, `target_language=en`, direction RU_EN. In [RunTranslationRouteProbe4753–4772](C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/Program.cs:4753) these labels are set explicitly. This is a check of the technical route and of the memory; it does not prove an understanding of a Russian source or a correct automatic choice of the language.

The field `non_exact_probe_proves_generalization` is computed as Success && !BootstrapOutput && !ExactSourceHit. There is no comparison with the gold or independence of the family in this predicate ([4721–4725](C:/Projects/llm_mvp_core/27.TranslationDomain.Tools/Program.cs:4721)). The same predicate is confirmed in Program@5fa0,968–972. The field `exact_memory_leakage_proven` here means "the separation of the routes is recognized as controlled", and not a literally proven leakage; the name does not replace reading the formula. We do not throw away the positive fact of the route, and we narrow the broad term generalization.

## The link with Tatoeba and other domains

In [STATE39](C:/Projects/llm_mvp_core/docs/plans/STATE-PHASE-39-EN-RU-SCRIPT-AWARE-COMPOSITION.json:46) there is the exact address of the private report and an admission of a contaminated panel with exact1.0. The checked address `C:/Users/usr01/Documents/xiigen/private-corpora/tatoeba-2026-05-23/pilot-private-2500w80-phase39` does not exist. Therefore we do not confirm its raw rows and do not use the secondary record as a new success. In the found continuation checkpoint `tatoeba_loop=null`, and the report names another command: this is not the missing Tatoeba receipt from 75.

The new positive material belongs to the memory of the executor and the restoration of the state. It supports a separate path "a lesson → exact/signature memory → an ordinary adapter response". It does not establish a historical transfer of an unsuccessful matrix into a successful kNN and does not explain the RP01 q/v-LoRA. The saved records are useful to match with these neural mechanisms without substituting one kind of training for another.

## One future limited control — not executed

Take the unchanged original checkpoint5fa0 and prepare in advance two queries to **the new** lesson safe-002: an exact one and a meaningfully equivalent non-identical one, plus a contrast of the action/object which cannot be answered with the former text. First determine the right answers and the real language/direction. After a separate authorization compare the states before/after adding only safe-002, the routes, the correctness on the new contrasts and the preservation of safe-001. Do not count the number of signatures as the number of lessons. The flag !ExactSourceHit does not replace a meaning assessment. This is a control of memory/transfer, not a LoRA experiment.

Coverage: the exact JSON and the historical gzip/two corpus rows, the scoped Git history/diff, the addressed CLI methods and the historical predicate; the other private corpora and the whole translation archive were not examined. Only this Markdown is changed. The document is a continuation of the search, not a completion of the research.

