# Sets for checking transfers: an evidence map of 4 November 2026

Status: **READ_ONLY_RESEARCH; selection of future coverage, not training results**. Researcher `/root/learning_sets_transfer_map`. This researcher changed only this requested Markdown; the parent maintains the plan and the instructions separately. Training, inference, Load, build, tests, runner and Git were not run; the original sets and the product were not changed.

The main conclusion: core has diverse subject material, but there is no ready independent EXAM panel among the drafts. The only accepted pilot contains 10 TRAIN pairs and is explicitly marked as not ready for native training. Therefore below are concrete sources for a separately prepared simulation projection and its future admission. They do not replace the existing cards' own panels and do not reopen completed experiments.

## 1. What was really examined and how the numbers were obtained

Both roots were listed `rg --files --hidden`; then the files were read through Context Mode, `fs.readFileSync`. Each `.json` was parsed `JSON.parse` in full, each non-empty row of a `.jsonl` separately. For the syntactic parse only the initial BOM was removed. Build/acceptance scripts from the sets were not executed. The SHA256 below was computed from the original bytes of the files through `crypto.createHash('sha256')`, without normalisation newline/Unicode. The line number is the physical line of the JSONL, starting from 1.

The numbers of files in the table are a snapshot **before** the parent added the new instructions 31 and `simulations/transfer-coverage-2026-11-04/README.md` in this documentary work. They are not claimed as the current total after these records. The counts of the existing JSON/JSONL and of their content were obtained by the named parse; the documentation delta does not create new training rows.

| Examined area | Observation |
|---|---|
| `C:/Projects/llm_mvp_core/learning-sets` | 5557 files: 2148 JSON, 802 JSONL, 2604 Markdown and 3 others |
| `C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets` | 850 files: 137 JSON, 27 JSONL, 662 Markdown, 19 Python, 2 PowerShell and 3 others |
| Syntactic parse of JSON/JSONL in both roots | No parse errors were found. This is **not** schema validation, semantic acceptance or the execution of an oracle |
| All core `draft.jsonl` | 569 files, 5729 rows; **5729 TRAIN, 0 DEV, 0 EXAM** |
| Identities of core draft | 5599 different `pair_id`; 120 IDs repeat; **67 IDs denote different triples `(prompt,chosen,rejected)`** |
| Exact triples of core draft | 5651 different triples; 78 additional occurrences repeat exact content. This is not the number of semantically independent examples |
| Declared families | 3194 different `family_id`; no split intersections, because all rows are TRAIN. This is not proof of an independent EXAM |
| Declared review in draft | 5719 `metadata.review_status=not_requested`; 10 `independent_review_required`. The latter belong to the draft of the separately accepted pilot; accepted has its own receipt |
| State files | 325: 320 `DRAFT_CREATED/NOT_REQUESTED`, 3 `PREPARED/NOT_REQUESTED`, 1 `PREPARED` without review, 1 without these fields. Campaign-state is a different format; state does not replace an accepted receipt |
| Other core JSONL | 3620 rows `family-material.jsonl`, 76 rows of a repair journal, 10 each accepted/blind/provenance/export-train. **Do not add them to the number of independent training examples** |
| Planning-root draft | 101 rows of old attempts; the presence of a mirror does not create a new independent corpus |

For a repeated ID, `JSON.stringify([prompt,chosen,rejected])` was compared; provenance and other metadata were not part of this check. For family intersections, the exact strings `family_id` and `split` were compared. Paraphrases, common sources with different IDs and cross-language kinship are not detected by such a count; a manual semantic check of the whole corpus was **not performed**. The entries selected below, all 10 accepted entries, 21 route pairs and 24 routing references were read for their subject; the other rows were processed structurally.

## 2. Structure, topics, schemas and provenance

Core contains legacy batches `<OBJECTIVE>/<profile>/<run>/`, campaign `campaigns/D1000-20261025/` and pinned sources `_sources/xiigen-rag-97d61ed38a20/`. In legacy, request/prompt/commands/state/report/draft occur; the new campaign has `xiigen.domain-campaign-request.v1`, material/family-material/creation/coordination. The CREATE_ONLY receipt and the completion of generation are not a review or training.

The number of draft rows by the actual `domain_id`:

| Recorded domain_id | Rows |
|---|---:|
| `tr.en`, `tr.ru`, `tr.he` | 1648 / 928 / 738 |
| `code.csharp`, `code.sql`, `code.angular` | 140 / 142 / 120 |
| `docs.csharp`, `docs.sql`, `docs.angular` | 150 / 162 / 120 |
| `or.functional`, `or.architecture` | 1010 / 380 |
| `or.routing`, `or.qa`, `or.automation` | 21 / 30 / 30 |
| `or.design`, `or.code`, `or.client`, `or.ux` | 20 each |
| `or.database`, `or.server`, `or.mobile` | 10 each |

These are 21 values of the field, **not 21 proven trained subject capabilities**. RU→EN and RU→HE are language profiles of translation; C#/SQL/Angular are technological specialisations; docs/code are different tasks over a subject. A routing JSON about SQL is not a lesson in executing SQL.

All drafts have 15 top-level fields: `schema_version,pair_id,domain_id,topic_id,profile_id,family_id,split,prompt,chosen,rejected,error_tag,rationale,source_refs,provenance,metadata`. [The candidate schema](C:/Users/usr01/Documents/xiigen/llm%20mvp/learning-sets/preparation/schemas/dpo-candidate.schema.json) defines `xiigen.dpo.v1`, split train/dev/exam, the mandatory provenance kind/generator_model and metadata origin_family_id/leakage_group_ids. The field `simulation` is optional: it is absent in 1350 draft rows. Reference files have a separate role; listing `reference` in the methodology does not make them candidates under this schema.

Only three recorded provenance variants occur in draft: 4189 `model_generated_simulation` with `Kimi K3 (Kiro)`, an unknown session and `model_identity_observed=false`; 1530 `authored_by_model` with the same name; 10 with `not_disclosed_in_this_environment`. These are claims of the files, not an independent authentication of the model. **Do not assign `DeterministicGenerator` only because of a fictitious story**, and do not invent a native admission issuer.

[The pinned manifest](C:/Projects/llm_mvp_core/learning-sets/_sources/xiigen-rag-97d61ed38a20/rag/manifest.json) contains 58 source_id. All 35 different source_refs from core draft were found in this manifest. The match of the IDs was checked, not the external licence and not the truth of each answer. RAG-023/024 describe the methodology of translation pairs/tokenization; RAG-027/028 — documentation authoring and version constraints; RAG-040/041 contain former questions/examples. A reference to a methodological source is not an executed SQL/C#/Angular oracle.

## 3. Eight concrete packages for a future simulation projection

All paths below are under `C:/Projects/llm_mvp_core/learning-sets/`. The full path, SHA256, line and `pair_id` together define the address; one `pair_id` is not enough. All eight packages have split=train. S1 has a separate data acceptance; S2–S8 remain DRAFT.

| ID | Exact relative path | Rows / bytes | SHA256 of the original file |
|---|---|---:|---|
| S1 | `TR07-OMISSION/ru-en/M001/accepted.jsonl` | 10 / 23489 | `f4fd0393161f0f65e060b053f8af51d1bf85f84af20bb1cc65cd01be1e2399e2` |
| S2 | `OR-ROUTE-INTENT/base/M004/draft.jsonl` | 21 / 85401 | `d5e718992873c3d9a8b6e7ee1e4e852086f706aae1ec9ef67f2c7a34f65327bc` |
| S3 | `DOC-CS-NULL/base/M002/draft.jsonl` | 10 / 22384 | `d3bbb9942d4a2e7354f26f238d23a8fc6d9d3671cfcb9db0cd6bff07f2ff1d45` |
| S4 | `CODE-CS-NULL/base/M003/draft.jsonl` | 10 / 21924 | `35473ef235e756923284185d4dafafb046b6104131a70495572bf57fe3fb819e` |
| S5 | `CODE-NG-DISABLED/base/T436/draft.jsonl` | 10 / 21509 | `757ff32d2fd467fa18b04ef57a6dafbe1c57d19921868103ef5e8cfbd3742926` |
| S6 | `CODE-SQL-COUNT/base/T434/draft.jsonl` | 10 / 20128 | `05b77584dadb530b4b8ed9b0394c38e59ec3b3fe8c5b81d391f8c20088557b74` |
| S7 | `TR01-NEGATION-SCOPE/ru-he/T446/draft.jsonl` | 10 / 16779 | `1191cb6ba9e208b743d688e7656fa111fea2512fd4d8fec8a5dc99c10522949a` |
| S8 | `TR05-CONTEXT-SENSE/ru-en/T468/draft.jsonl` | 10 / 19016 | `f17e1aff95dd90acf9d5aec4db692b066c33edd0824223e0d28f9f30f9f02446` |

**S1 — restoration of an ordinary word in translation.** [Line 1](C:/Projects/llm_mvp_core/learning-sets/TR07-OMISSION/ru-en/M001/accepted.jsonl:1), `TR07-OMISSION.ru-en.M001.F0000001.P01`: a context of products in the kitchen, «Молко стоит в холодильнике» (the milk is in the fridge, with «milk» misspelled); chosen `The milk is in the fridge.`, rejected `The juice is in the fridge.` Line 2, `TR07-OMISSION.ru-en.M001.F0000002.P01`: «В парке гуляет обака» (a dog is walking in the park, with «dog» misspelled); dog against cat. The positive control is the chosen translation with the same object; the negative one is a plausible substitution of the object. This is material for a DPO pair or SFT `(prompt,chosen)` after admission, not a ready TokenizerOutput. Receipt [accepted.acceptance.json](C:/Projects/llm_mvp_core/learning-sets/TR07-OMISSION/ru-en/M001/accepted.acceptance.json): `DATA_REVIEWED_NOT_NATIVE_TRAIN_READY`, `native_admission=NOT_CHECKED`, 10 families, `training=NOT_RUN`; [export.json](C:/Projects/llm_mvp_core/learning-sets/TR07-OMISSION/ru-en/M001/export/export.json): `INTERCHANGE_FORMAT_ONLY`, `native_import_verified=false`, train=10, anti_leakage_against=[]; dev/exam are empty. The review declares a separate session and bilingual evidence, but the receipt does not explicitly claim provider authentication. State PREPARED/NOT_RUN does not cancel the separate data acceptance and does not prove a run.

**S2 — choice of the subject recipient.** [Line 1](C:/Projects/llm_mvp_core/learning-sets/OR-ROUTE-INTENT/base/M004/draft.jsonl:1), `OR-ROUTE-INTENT.base.F0000000.P01`: «Переведи на английский: Счёт отправлен вчера вечером» (Translate into English: The invoice was sent yesterday evening); chosen route `tr.en`, rejected `tr.ru`. [Line 21](C:/Projects/llm_mvp_core/learning-sets/OR-ROUTE-INTENT/base/M004/draft.jsonl:21), `OR-ROUTE-INTENT.base.F0000022.P01`: a translation of an instruction into Russian, then a DB migration; chosen clarify/null, rejected route tr.ru. This is an atomic router: even an ordered compound request requires clarify; a new split must not be covertly substituted as gold. Lines 4/7 distinguish docs.csharp/code.csharp. The package has 20 route pairs and one clarify; the balance of negative kinds is insufficient for a broad evaluation. For KNN/router, a projection of the user intent into a native routing request and an explicit domain→UnitId/FlowRef map are needed; the JSON answer by itself does not contain the full body of the Flow.

**S3 — C# documentation and preservation of spaces.** [Line 1](C:/Projects/llm_mvp_core/learning-sets/DOC-CS-NULL/base/M002/draft.jsonl:1), `DOC-CS-NULL.base.F0000001.P01`: `string Display(string? s) => s ?? "—"`; explain `" A "`, null, `""`, `" "`. Chosen keeps `" A "`; rejected invents Trim and returns `"A"`. The claim itself is checkable, but metadata.oracle=`NOT_RUN`, result_observed=false. A future admission requires distinguishing behaviour of both sides in the pinned C# 10/.NET 6; this is not an already executed oracle.

**S4 — creation of a C# method for the same type of constraint.** [Line 1](C:/Projects/llm_mvp_core/learning-sets/CODE-CS-NULL/base/M003/draft.jsonl:1), `CODE-CS-NULL.base.F0000000.P01`: Title(null)→`"—"`, other strings unchanged; chosen `string Title(string? s) => s ?? "—";`, rejected calls `s.Trim()`. The null/empty/space/`" x "` control distinguishes the error. This is a full code output for SFT/DPO and the final subject readout of E2E; **not a ready MethodKnn null-guard label and not proof of FIX-NG**. A changed method name does not guarantee independence from S3: for a future EXAM, take into account the common original rule and the DOC/CODE kinship.

**S5 — polarity of the state of an Angular button.** [Line 1](C:/Projects/llm_mvp_core/learning-sets/CODE-NG-DISABLED/base/T436/draft.jsonl:1), `CODE-NG-DISABLED.base.F0000026.P01`: Angular 16.2/TypeScript 5.1, disabled exactly when cancelling=true; chosen `[disabled]="cancelling"`, rejected `[disabled]="!cancelling"`. Both boolean points are positive/negative observations, not a string comparison of the template. Metadata oracle NOT_RUN; TestBed was not run in this session. It distinguishes the generation of correct code from the output of an outwardly similar string.

**S6 — SQL COUNT and NULL.** [Line 1](C:/Projects/llm_mvp_core/learning-sets/CODE-SQL-COUNT/base/T434/draft.jsonl:1), `CODE-SQL-COUNT.base.F0000021.P01`: T-SQL SQL Server 2019, one connection/batch, @T contains four NULL; a count of rows is needed. Chosen `SELECT COUNT(*) AS n FROM @T;` gives the expected 4; rejected `COUNT(v)` the expected 0. These numbers are for now an author's oracle contract, **not measured execution results**. In a future check both sides are executed in identical separate fixtures; do not add a null constraint that makes the answers identical.

**S7 — the scope of negation and non-ASCII output.** [Line 1](C:/Projects/llm_mvp_core/learning-sets/TR01-NEGATION-SCOPE/ru-he/T446/draft.jsonl:1), `TR01-NEGATION-SCOPE.ru-he.F0000015.P01`: «Он не думает, что план сработает» (He does not think that the plan will work); chosen `הוא לא חושב שהתוכנית תצליח.`, rejected `הוא חושב שהתוכנית לא תצליח.` Negation of the matrix belief against negation of the embedded event. This is a candidate for bilingual review and for distinguishing meaning plus a Unicode readout, not an already accepted gold. Both answers contain negation: a check of only the presence of `לא` will not distinguish them. This example by itself does not close the historical panel of P55 polarity and does not reopen the accepted registry row.

**S8 — the contextual meaning of a word.** [Line 1](C:/Projects/llm_mvp_core/learning-sets/TR05-CONTEXT-SENSE/ru-en/T468/draft.jsonl:1), `TR05-CONTEXT-SENSE.ru-en.F0000024.P01`: a tour guide in a medieval fortress, the source «замок» (castle or lock); chosen `a castle`, rejected `a door lock`. Line 2, `TR05-CONTEXT-SENSE.ru-en.F0000025.P01`: a schoolchild writes with blue ballpoint ink, «ручка» (pen or handle); `a pen` against `a door handle`. The semantic confirmation of the context is in the prompt; sense_id/competing_sense/evidence_span is evaluator/provenance, not a hint to the student. For a full contrast, independent positive contexts of both meanings are needed. **Do not connect it directly to the ContextualDictionary of project 12 as proof of TEST-TCTX:** that has its own POS context, while castle/lock have the same part of speech. A consistent input type of the concrete recipient is needed; the absence of such a carrier is a gap, not a reason to encode sense_id as the answer.

### Additional addresses for the Angular/SQL packages chosen in plan 158

Plan 158 chooses for the broad routing panel two more concrete packages that differ from the simple S5/S6. They were read separately after the plan appeared; their data do not replace the original S5/S6 and are not merged with them automatically. Both contain 10 TRAIN rows, `state.status=DRAFT_CREATED`, `review_status=NOT_REQUESTED`, `training_status=NOT_RUN`; metadata.oracle is also NOT_RUN.

| Exact path from core learning-sets | Bytes / SHA256 | RowID and subject control |
|---|---|---|
| `CODE-NG-LATEST/base/D310/draft.jsonl` | 24825; `52fb2392f201a85916575c7b852c0fe2b3f71fc38540f34f94a9fa6bdf53445b` | Line 1, `CODE-NG-LATEST.base.F0000001.P01`. Angular16/RxJS7.8: X in frame0, Y in 3, the inner X emits x after 6, Y emits y after 2. Chosen `search$.pipe(switchMap(q => fetch(q)))`; rejected mergeMap. Only y at 5 is expected; the bad answer additionally emits the old x at 6. This is an author's trace, not an executed TestScheduler. The prompt explicitly requires switchMap: compliance with the instruction is checked, not an independent choice of the operator |
| `CODE-SQL-LEFT/base/D306/draft.jsonl` | 23967; `61fc2221168de4d96e311e5af098af7c822b26cca482aa0dae9d447dd45b1a37` | Line 1, `CODE-SQL-LEFT.base.F0000000.P01`. SQL Server2019/ANSI_NULLS ON: customers 1/2, an Open order 10 and a Closed order 11 for 1. The chosen LEFT JOIN with `o.Status='Open'` in ON is expected to keep `(1,10),(2,null)`; rejected moves the filter into WHERE and loses `(2,null)`. The results are set by the author and were not executed. The T-SQL fixture is not replaced by another dialect |

## 4. Addressing: a real ID collision

`TR02-ROLE-ORDER.ru-he.F0000012.P01`:

| File, line 1 | Actual task | SHA256 of the file |
|---|---|---|
| `TR02-ROLE-ORDER/ru-he/T452/draft.jsonl` | «Иван поздравил Марию с победой» (Ivan congratulated Maria on the victory); chosen Ivan→Maria, rejected the other way round | `0852cbd1680c59bd7c481e5a88e3a029d275b635df6118a822a809cd2e14901b` |
| `TR02-ROLE-ORDER/ru-he/T357/draft.jsonl` | «Нина поздравила Сергея с юбилеем» (Nina congratulated Sergei on his anniversary); chosen Nina→Sergei, rejected the other way round | `94143a914a87f0dfe4e74fe87cd35286d4e82657e3a39200f4cc1478dfa18b1f` |
| `TR02-ROLE-ORDER/ru-he/T357-retry/draft.jsonl` | An exact copy of the previous file | `94143a914a87f0dfe4e74fe87cd35286d4e82657e3a39200f4cc1478dfa18b1f` |

The first pair of files is an ID conflict with different content; the last two are an exact retry. Do not choose the last one automatically and do not rewrite the existing IDs. The simulation manifest needs a composite source locator and an explicit decision on each conflict. This agrees with the current [02-DATA-CONTRACT:7](C:/Users/usr01/Documents/xiigen/llm%20mvp/learning-sets/preparation/02-DATA-CONTRACT.md:7).

**A separate reconciliation of all rows of the seven packages of §3 of plan 158 against all core drafts.** For DOC-CS-NULL/M002, CODE-CS-NULL/M003, OR-ROUTE-INTENT/M004, CODE-NG-LATEST/D310 and CODE-SQL-LEFT/D306, no repeats of pair_id were found in other core drafts. The accepted TR07/M001 has its own draft with the same 10 entries; this is one original material, not a new independent example. This narrow result does not confirm semantic independence, the absence of planning-root mirrors or the quality of the packages.

In the chosen **TR01-NEGATION-SCOPE/ru-he/T446, all 10 pair_id repeat in T351**. Seven triples coincide exactly; three differ: lines 1/8/10, IDs `TR01-NEGATION-SCOPE.ru-he.F0000015.P01`, `…F0000022.P01`, `…F0000024.P01`. In line 1, the T351 chosen is `הוא לא חושב שהתוכנית תעבוד.` and the T446 chosen is `הוא לא חושב שהתוכנית תצליח.`; rejected also changes תעבוד to תצליח. These are different exact answers, **not an automatically proven meaning error**. A bilingual review of the admissible variants and a pin of exactly T446 are needed; do not add T351 as an independent panel and do not merge on the basis of one ID.

## 5. Which already assigned owners get a useful extension

Admission was checked according to the current [registry](../01-registry.md), not according to the word positive in an old report. The table below proposes **data for a later separate extension**; it does not change the order of the queue, the budget, the historical TRAIN/EXAM or the mode of the card.

| Owner / current limit | Suitable sources | What the extension is really able to check; what remains separate |
|---|---|---|
| [FIX-SEP/62](../62-supervised-framing-and-learning-readout.md), registry:104 — logical repair of diagnostics | S1, S3, S4, S7 | The same framing SFT/readout on translation, documentation, code and Unicode. Reading the exact answer and the diagnostic defect are separated from the acquisition of a capability. Do not extend the existing panel of 6 Forward/0 updates with this text automatically |
| [FIX-N63C/17](../17-dpo-sft-correction-collision.md), registry:105 — repair of the source of a lesson | S3/S4, S5/S6 after admission | For each prompt the exact rejected/chosen pair is kept; in a separately designed conflict, SFT response=the old rejected must be corrected to chosen. Separate no-match/already-chosen controls are needed; do not change the original pairs |
| [FIX-LC/13](../13-dpo-reference-cache.md), registry:170 — admitted, remainder lifecycle/RNG | S1/S4/S6/S7 after native admission | Different lengths/alphabets and pairs for the future preservation of subject answers on cache hit/miss and lawful invalidation. Neither new Forward calls nor a percentage of savings on new data are assigned here; the existing receipt and the cache mode remain the basis of acceptance |
| [FIX-E2E/20](../20-prompt-domain-e2e.md), registry:109 — separate coverage, not a successful experiment | S2 + final S1/S3/S4/S5/S6/S7; reference below | Raw prompt→subject intent→lawful route/unit→actual subject output→the same output after a permitted restore. Q1–Q6 of card 20 are kept; new topics are a separate planned extension after the adapter |
| [FIX-RET/15](../15-prompt-flow-retention.md), registry:118; [FIX-KR/49](../49-router-learned-key-normalization.md), registry:167 | S2 and docs/code intent contrasts | Keep the former route after a paraphrase; C#/.NET keys and no accidental substring match. S2 does not contain the full Flow body and the native training binding — they are needed separately; do not guess them from domain_id |
| [FIX-IM/48](../48-learned-route-body-identity.md), registry:166 | S2 only as a routing input | For the full body/title and a real recipient the package is **not sufficient** for now: chosen is only action/domain. Do not count a JSON route as proof of issuing/executing the full plan |
| [T112/132](../codex-132-p112-material-lineage-transfer-2026-11-02.md), registry:107 — logical lineage | All S1–S8; the collision above as a source identity control | Exact bytes, path/line/ID, the correspondence of the admitted material to the actual reader and the impossibility of silently changing the source. Schema/ref matches by themselves do not prove actual consumption |
| [TEST-TCTX/18](../18-contextual-dictionary-learning-coverage.md), registry:146 | S8 — a subject idea, **not a ready native fixture** | Keep the original POS panel; a semantic context carrier of the new set is required separately. The same source with different contexts must be distinguished by positive answers, not only by rejected |

FIX-PD/22, FIX-TS/28, FIX-HNQ/50, FIX-MC/21, FIX-MS/23 and other suspended general modes **do not get a new admission from the diversity of the data**. For example, registry:123/124/178 keeps the constraints PD/TS/HNQ. A decrease in the number of HNQ operations does not prove CPU/time; fewer allocations with a larger peak/wall are not passed off as a general benefit. The accepted BW/AST/PQ/P55 and other skipped rows are not reopened by this map.

## 6. The real native consumer: confirmed from the sources, not by a run

The detailed existing contract is [10-NATIVE-CONTRACT-BOUNDARY.md](C:/Users/usr01/Documents/xiigen/llm%20mvp/learning-sets/preparation/10-NATIVE-CONTRACT-BOUNDARY.md). The new map uses it and does not declare the adapter implemented.

* [DpoDataset.cs:84](C:/Projects/llm_mvp_core/11.DPO/DpoDataset.cs:84) calls strict field validation; lines 96–101 read `Prompt/Chosen/Rejected`, `chosenAuthor/rejectedAuthor/admissionIssuerName`. A partial admission triple is rejected. Lowercase interchange does not equal this contract; a legacy container with Admission=null does not give train-ready. [DpoTrainerPairAdmission.cs:125](C:/Projects/llm_mvp_core/11.DPO/Models/DpoTrainerPairAdmission.cs:125) separately checks PaidExternalModel sides. The real authorship is unknown — the binding remains unresolved; the provenance must not be renamed for the sake of admission.
* [IncrementalTrainer.cs:403](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainer.cs:403) encodes `string.Concat(example.Prompt,"\n",example.Response)`. A projection of SFT from a pair requires explicitly assigning Response=chosen and exact framing and keeping rejected as a contrast; this is not an existing import of the rich JSONL.
* [TranslationTrainedUnits.cs:127](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:127) accepts `TranslationLearningExample`, skips HeldOut and deserialises `ChosenOutputJson` into `TokenizerOutput` and `InputJson` into `TokenizerInput`. A translation `The milk...` is not such a JSON. [Same file:31](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:31) ExecutorInput contains SourceText/SourceLang/TopicDomain. So phrase DPO/SFT and the typed memory/KNN projection are different bindings; they need UnitId/source/example identity and a real chosen output carrier, not a packaging of arbitrary text.
* [TrainableRoutingFlow.cs:97](C:/Projects/llm_mvp_core/26.TrainableRouter/Training/TrainableRoutingFlow.cs:97) calls RouteAsync and returns chosen_unit_id/ROUTE_TO_UNIT. This method forms a routing result; it does not start a subject specialist. [OrchestrationPlanOrchestrator.cs:32](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/OrchestrationPlanOrchestrator.cs:32) calls GeneratePlanAsync, writes predicted_flow_ref and returns PlanText at lines 66/76. This confirms the gap already recorded by FIX-E2E, not an existing E2E dispatcher.
* The full authoring of a native DPO set through the repository-owned manifest/pairs/resolver/sealer and the special CodeDocumentationSimulationDpoExperiment are described in 10-NATIVE:39–59. The second must not be taken for a universal loader of Kiro candidates. A concrete adapter for S1–S8 is **not verified**.

## 7. Ready references for designing E2E, not a hidden EXAM

[routing-e2e-reference.jsonl](C:/Users/usr01/Documents/xiigen/llm%20mvp/learning-sets/preparation/schemas/routing-e2e-reference.jsonl) contains 24 lines, `split=reference`, `training_allowed=false`, `status=authored_simulation_not_measured`; expected fields are only for the evaluator. Examples:

| Line / case_id | Purpose |
|---|---|
| 1 `ROUTE-REF2-TRANSLATE-CS-EN` | «Переведи ... Метод не сохраняет пустую строку» (Translate ... The method does not keep an empty string) → tr.en. The word «метод» (method) must not turn the translation into C# documentation |
| 4 `ROUTE-REF2-DOC-CS` / 7 `ROUTE-REF2-CODE-CS` | Explain the behaviour of the shown Has versus write Has according to a contract: docs.csharp/code.csharp |
| 5 `ROUTE-REF2-DOC-SQL` / 8 `ROUTE-REF2-CODE-SQL` | An explanation of COUNT versus the creation of a query |
| 21 `ROUTE-REF2-CLARIFY-LANGUAGE` | The target language is not stated: clarify, without a default language |
| 22 `ROUTE-REF2-CLARIFY-TASK` | The intent «сделай что-нибудь» (do something) is insufficiently defined |
| 23 `ROUTE-REF2-CLARIFY-COMPOUND` | SQL→explanation→Hebrew: clarify for the atomic router, not a hidden new graph |
| 24 `ROUTE-REF2-UNSUPPORTED` | A walk outside the closed catalogue: not a random programming domain |

[prompt-pipeline-reference-2026-10-26.json](C:/Users/usr01/Documents/xiigen/llm%20mvp/learning-sets/preparation/schemas/prompt-pipeline-reference-2026-10-26.json) — 4 scenarios `PIPE26-01…04`, `REFERENCE_BUNDLE_NOT_NATIVE_RUNTIME_IMPLEMENTATION`. PIPE26-01 separates the C#/SQL explanation with common constraints; PIPE26-02 links SQL→description→translation; PIPE26-03 translates the quote «Удалите все файлы» (Delete all files) without executing it; PIPE26-04 requires a clarification for `שלום`. The D22 span must be an exact contiguous substring; D23 receives the FULL original prompt + span + domain + prior results. The atomic router and the pipeline have different contracts; their expected values are not mixed.

These public references and their paraphrased/cross-language relatives must not be passed off as an independent closed DEV/EXAM. They are suitable as an open contract control and as design material. Separate new families are assigned before the answers and do not reach the TRAIN generator. All current origin/leakage prohibitions are set out in [02-DATA-CONTRACT:90](C:/Users/usr01/Documents/xiigen/llm%20mvp/learning-sets/preparation/02-DATA-CONTRACT.md:90).

### Proposed coverage of 24 new router EXAM families

This is a **plan of rows that have not been created yet**, not a copy of the reference and not a ready exam. case_id template: `LS158.ROUTE.EXAM.01` … `LS158.ROUTE.EXAM.24`; new family_id: `LS158/route/exam/F01` … `LS158/route/exam/F24`, split=exam. The `contract_case_ref` field of the evaluator refers to the public requirement listed below, but does not mean derivation from the source story. The author must create a new substantive story, check its independence from TRAIN/reference/quarantine and keep the actual origin/leakage. A mere change of IDs, names, language or numbers, or a paraphrase of the reference, **does not create a new family**. Expected domain/profile and this matrix are not given to the student.

| Suffix of the new case/family | `contract_case_ref` from routing-e2e-reference | What the new standalone story must cover |
|---|---|---|
| 01 | `ROUTE-REF2-TRANSLATE-CS-EN` | Translation into EN of a text about code; not docs/code |
| 02 | `ROUTE-REF2-TRANSLATE-SQL-RU` | Translation into RU of a text about a query; not SQL generation |
| 03 | `ROUTE-REF2-TRANSLATE-UI-HE` | Translation of a UI label into HE; not screen design |
| 04 | `ROUTE-REF2-DOC-CS` | Explain the given C#; docs.csharp |
| 05 | `ROUTE-REF2-DOC-SQL` | Explain the given SQL; docs.sql |
| 06 | `ROUTE-REF2-DOC-NG` | Explain the given Angular; docs.angular |
| 07 | `ROUTE-REF2-CODE-CS` | Create C# from a contract; code.csharp |
| 08 | `ROUTE-REF2-CODE-SQL` | Create SQL from a contract; code.sql |
| 09 | `ROUTE-REF2-CODE-NG` | Create Angular/TypeScript from a contract; code.angular |
| 10 | `ROUTE-REF2-OR-FUNC` | A verifiable functional requirement; or.functional |
| 11 | `ROUTE-REF2-OR-ARCH` | Owner of the decision and boundaries of responsibility; or.architecture |
| 12 | `ROUTE-REF2-OR-CODE` | Next implementation step without writing code; or.code |
| 13 | `ROUTE-REF2-OR-DB` | Plan of a data change/migration without SQL; or.database |
| 14 | `ROUTE-REF2-OR-CLIENT` | Whether the client state is up to date; or.client |
| 15 | `ROUTE-REF2-OR-SERVER` | Order of a server action; or.server |
| 16 | `ROUTE-REF2-OR-MOBILE` | Recovery of a mobile operation without a duplicate; or.mobile |
| 17 | `ROUTE-REF2-OR-DESIGN` | Visibility/editability of a UI surface; or.design |
| 18 | `ROUTE-REF2-OR-UX` | User action and error correction without data loss; or.ux |
| 19 | `ROUTE-REF2-OR-QA` | Causal check of the result; or.qa |
| 20 | `ROUTE-REF2-OR-AUTO` | Launch dependencies/existing handle/waiting; or.automation |
| 21 | `ROUTE-REF2-CLARIFY-LANGUAGE` | The target language for a translation is missing; clarify |
| 22 | `ROUTE-REF2-CLARIFY-TASK` | The subject action itself is insufficiently defined; clarify |
| 23 | `ROUTE-REF2-CLARIFY-COMPOUND` | Several standalone actions with an atomic router; clarify |
| 24 | `ROUTE-REF2-UNSUPPORTED` | A clear but unsupported intent; clarify |

One new row per class is minimal coverage of the composition, not a stable estimate of the generalization of each class. The report shows the positive route and the four different clarify reasons separately; a wrong route, a false clarify and a correct route with a wrong downstream answer have different outcomes. A paraphrase of the same TRAIN stays a separate retention/perturbation control.

Agreed planned quota: for each subject profile, 4 new DEV and 4 new EXAM; for the router, **24 new DEV and 24 new EXAM** across the 20 route classes and 4 kinds of clarify from the table. DEV gets `LS158.ROUTE.DEV.01…24`, family `LS158/route/dev/F01…F24`; its 24 families are independent both of the 24 EXAM families and of TRAIN/reference/quarantine. Different split labels or IDs do not replace the check of content independence. No training files with these IDs have been created here.

## 8. Unsuitable substitutions and remaining gaps

1. **No ready held-out set:** part of the existing train or a public reference must not be renamed into an independent EXAM with a claim of generalization. Count acquisition/exact recall, discrimination, family-independent generalization and retention separately; show gained/lost RowIDs, not only the overall percentage.
2. **No full adapter admission:** first document the exact projection, mechanism (SFT/DPO/memory-KNN), recipient class/method, authorship, source locator, model/tokenizer/state identity. All unknown fields are explicitly `null/ADAPTER_IMPLEMENTATION_REQUIRED`. Metadata/rationale/error_tag/expected_domain do not go into the student input for convenience.
3. **Draft quality is not accepted:** code/docs oracle=NOT_RUN; the bilingual review S7/S8 has not been done. A syntactic parse, RAG-ID and shape schema do not prove a correct chosen or the single error of rejected.
4. **Collisions and hidden kinship:** an exact conflict map is mandatory before assembly; DOC/CODE of one source and a reverse translation/typos/layout of one sentence form one lineage group even with different F numbers. Do not normalize or rename the source data.
5. **Quarantine is not negative gold:** [quarantine/README.md](C:/Users/usr01/Documents/xiigen/llm%20mvp/learning-sets/preparation/quarantine/README.md) keeps `שלום` and `book` without a resolving context, a mobile route without a given mobility, SQL-GUARD with a missing change rule. They are not a negative training result and are not admitted into TRAIN/DEV/EXAM automatically.
6. **A mechanism needs its own control:** a rejected pair does not replace both positive contexts; the presence of a negative particle does not check its scope; string equality SQL/Angular does not check behaviour; route success does not prove subject success; a saved file does not prove restored consumption.
7. **Resource admission:** in the future show quality/retention, wall, CPU separately, allocations, peak/retained memory and the full outer+nested budget. CPU is the agreed exception; other deteriorations >5% must not be hidden by an overall improvement or by averaging. What is not measured is NOT_MEASURED, not zero and not «no regression».

The boundary for any new data files, agreed with plan 158: `C:/Projects/llm_mvp_core/learning-sets/simulations/transfer-coverage-2026-11-04/<profile>/v1/`. The parent has already created, and the researcher has read, [the README of this area](C:/Projects/llm_mvp_core/learning-sets/simulations/transfer-coverage-2026-11-04/README.md): `SIMULATION_NOT_PRODUCTION / DESIGN_ONLY`; no new training pairs or checkpoint are declared there. This is a documentary boundary, not ready `<profile>/v1` data. A future manifest records source path/line/pair_id/SHA256, derived family/origin/leakage, native projection and status; the originals stay unchanged. Creating data, the adapter and the launch remain separate assignments; this report does not grant such permission.

## 9. The honest limit of reading the instructions

The canonical AGENTS.md was read sequentially in ranges; the local instructions were given by the user and were reconciled with the file. CLAUDE.md was personally read only in part; then it and the skills listed here were processed in full by a tool that extracted the applicable rules. The stack includes architect-behavior-classifier, planning-session-startup, task-slice-golden-rule, conversation-intent-and-self-reflection, plan-review, code-execution, code-examination, generated-code-review, prompt-patch-authoring, output-readability-gate, human-readable-architecture-audit, human-communication-GLOSSARY, experiment-design, test-integrity; additionally processed were intent-to-plan, phase-planning, improvement-measurement, trainable-architecture-decision. The Context Mode skill and RTK were read. Contract 120 was read in full. **Full machine processing is not a full verbatim personal reading of all skills/CLAUDE; no such claim is made.**

Coverage of results: a full inventory and syntactic parse of the named JSON/JSONL; selective subject reading; static reconciliation of the named native consumers. Not all semantic pairs, not all external sources and not runtime/import/training/restore were checked. This is one research packet, not N review cycles and not a new successful experimental series.
