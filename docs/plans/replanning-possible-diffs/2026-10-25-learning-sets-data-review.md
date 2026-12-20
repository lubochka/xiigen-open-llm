# A content review of the preparation of the learning-sets — 25.10.2026

Checked is the preparation in `C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation`. One P2 remark is found about the consistency of the markup samples and of the data separation rules. In a limited sample of 224 records no confirmed erroneous semantic preference chosen/rejected is found. This is not a permission for an automatic acceptance of future sets and not a confirmation of the whole corpus.

By the clarification of the user Kiro has not yet created the sets; the future results catalogue is `C:/Projects/llm_mvp_core/learning-sets`. The absence of ready candidates, of accepted TRAIN/DEV/EXAM and of training is not a defect of the executor now. The setup of the catalogues, of the external RAG, of the launch and of the roles is checked separately by the parent agent; this document does not duplicate its conclusion.

## Phase and the limit of authority

Phase: `READ_ONLY_RESEARCH`. Read are the texts and JSON/JSONL, the parsing, counting and comparison of the data were executed by short own programs. The scripts `sets.py`, `verify_preparation.py`, repository verification scripts were not started; their code was not imported and not executed. Generation, inference, the native SQL/.NET/Angular oracle, training, tests, builds and Git changes were not executed. The only written file is this report. The correction proposed below is **not applied**.

The executor of this review: the sub-agent `/root/learning_set_quality`. There are no nested sub-agents. This is one limited research packet, not N independent checks and not a formal CODEX selection/review receipt.

## P2 — the active samples link independent scenarios by one word

**A confirmed discrepancy.** The new contract says: "A coincidence of a word in two independent scenarios by itself does not create a common split-group" (`02-DATA-CONTRACT.md:86`); `04-QUALITY-AND-SPLITS.md:44` also separates the family of a lexeme from the origin of a scenario. But in 36 active curriculum samples `lex:*` is at the same time in `metadata.lexical_family_ids` and `metadata.leakage_group_ids`.

A concrete example: `curriculum/translation.json:116–127`, `example_id=TR07-OMISSION.ru-en.REF01`. The value `lex:ru:билет` (the Russian word for "ticket") is written in both arrays; a separate scenario link already exists as `source:v2-ref.translation.ticket-on-table`. The mirror in `curriculum/reference-examples.jsonl:1` contains the same markup. The full coverage of this feature in the JSONL: lines 1–6 and 40–69, in total 36 records (TR07-OMISSION, TR07-TRANSPOSE, TR07-VALIDWORD, TR08-LAYOUT, TR10-CONDITIONAL).

**Why this affects the preparation.** The read `tools/sets.py:144–158` adds all `leakage_group_ids` from the curriculum examples to the list of public origin. In `tools/sets.py:219–233` these groups take part in the global split comparison and in the ban of public families for DEV/EXAM. There is no exception for `lex:*` in these sections.

Consequently, if the generator takes the acting markup of the sample as a template and indicates `lex:ru:билет` in `leakage_group_ids` of a **new independent** DEV/EXAM scenario, the row will fall under `PUBLIC_REFERENCE_IN_HELD_OUT`, even when the scenario does not originate from a public example. With the same template between new TRAIN/EXAM a `RELATED_FAMILY_SPLIT_LEAKAGE` is possible only because of a common word. This is a conclusion from the code, **not a result of an executed probe**. An independent scenario with the lexeme only in `lexical_family_ids` is not blocked by this mechanism.

The remark concerns an inconsistent sample of the preparation. It does not prove that Kiro has already copied such markup, that the current reference corpus contaminated the exam or that the acceptance refused in a real launch. All 728 checked records so far have `split=reference`.

**A limited correction, only a proposal.** Align the active curriculum JSON and JSONL: keep the lexical link in `lexical_family_ids`, the scenario origin — in `family_id`/`origin_family_id` and the scenario `leakage_group_ids`. Keep a common split for translations, typos and keyboard layouts of one original scenario. If an exam on unseen words is needed, introduce it as an explicitly assigned lexical split, as the contract already requires. Keep the old versions. Do not remove all lineage checks from the utility: they protect against a real leak of derivatives of a scenario. A future check after a separate permission: independent scenarios with one lexeme must not conflict; derivatives of one scene through another language/typo must remain linked.

## What is checked directly

Fully parsed are nine active JSONL with reference examples:

| File relative to preparation | Lines |
|---|---:|
| curriculum/reference-examples.jsonl | 351 |
| domains/coding/reference-examples.jsonl | 24 |
| domains/coding/reference-examples-v2.jsonl | 36 |
| domains/documentation/reference-examples.jsonl | 36 |
| domains/documentation/reference-examples-v2.jsonl | 36 |
| domains/orchestration/reference-examples.jsonl | 65 |
| domains/orchestration/reference-examples-v2.jsonl | 66 |
| domains/translation/reference-examples.jsonl | 60 |
| domains/translation/reference-examples-v2.jsonl | 54 |
| **Total** | **728** |

Observations from this parse: 728 unique `pair_id`; all have `split=reference` and `provenance.generator_model=reference_authoring_not_a_kiro_run`; exact repeats of `prompt` and of the full triplet `prompt/chosen/rejected` are not found. Semantic paraphrases are not excluded by this comparison. A check by a standard JSON parser is not equal to a launch of the strict validator of the project and by itself does not confirm the ban of repeated JSON keys.

`sources.lock.json` contains 57 sources. All 49 objective descriptions of the four curriculum packets have the status `REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED`. `pilot-queue.json` contains 119 streams; `scale-plan.json` — 162. Read are the fields and separate records of these registries; this is not a full independent check of the quotas and of all commands. Historical PASS reports were not used as evidence of the current semantic correctness.

## The exact semantic coverage

In the counted sample the full prompt and both alternatives of the following 224 records are read:

| File / area | Counted records | Number |
|---|---|---:|
| domains/coding/reference-examples.jsonl | all lines 1–24 | 24 |
| domains/coding/reference-examples-v2.jsonl | all lines 1–36 | 36 |
| domains/documentation/reference-examples.jsonl | all lines 1–36 | 36 |
| domains/documentation/reference-examples-v2.jsonl | all lines 1–36 | 36 |
| domains/orchestration/reference-examples.jsonl | lines 1–36 | 36 |
| domains/orchestration/reference-examples-v2.jsonl | lines 1–24 | 24 |
| curriculum/reference-examples.jsonl | OR-ARCH-DECOMPOSE-REF-01…08 and OR-QA-REVIEWER-COVERAGE-REF-01…08, lines 324–339 | 16 |
| curriculum/reference-examples.jsonl | TR02-COREFERENCE and TR05-MODALITY, only ru-en/en-ru, REF01…04; lines 276, 277, 282, 283, 288, 289, 294, 295, 300, 301, 306, 307, 312, 313, 318, 319 | 16 |
| **In all** | | **224** |

Checked was: whether the visible condition is enough, whether the preference follows from this condition, whether two admissible answers are not assigned to opposite sides, whether the answer format is kept. For code this is a static reading and an analysis of the meaning, **without a claim about compilation or execution**. A semantic check of 224 rows does not mean 224 independent families or 224 checkers.

Additionally read are fragments of other translation examples, SQL-SAVEPOINT, cards and metadata; the output of some big readings was cut. Therefore these partial readings are not added to 224. The remaining **504 records have no full counted semantic review here**. Hebrew did not receive a full language acceptance in this packet. The binding of all source excerpts to the original Git blobs, the whole source RAG and a near-duplicate search by meaning are not checked either.

## What confirms the quality of the preparation in the checked sample

- In `curriculum/reference-examples.jsonl:276` Dina stays inside, Vera leaves; chosen names Dina. In the counterfactual variant `:288` Dina leaves, and chosen changes to Vera. The context is visible to the learner, and not hidden in the metadata. The diagnostic requirement to replace the pronoun by a name is stated directly.
- In `curriculum/reference-examples.jsonl:300` the right to enter is given at a physical impossibility; in `:312` there is a physical possibility at a ban. Accordingly `is allowed` / `is able` changes. This is a content contrast, and not two equivalent wordings.
- In `domains/coding/reference-examples-v2.jsonl:4` the last occurrences in the original order are required: for `[1,2,1,3,2]` `[1,3,2]` is set. Chosen goes from the end and then reverses the result; rejected keeps the first occurrences. The preference follows from the condition; the execution was not checked.
- In `curriculum/reference-examples.jsonl:325` the proposed split breaks the explicitly set atomicity, and `keep` is chosen. In `:339` the available checkers cannot execute the required SQLite oracle, and `coverage_gap` is chosen. These answers do not pass off the absence of a necessary check as a success.

The contracts also distinguish the preparation and the admission: `02-DATA-CONTRACT.md:11–15` forbids public references in a closed check, requires subject evidence and forbids correctness labels in the answers; `04-QUALITY-AND-SPLITS.md:9,64–66` requires language/oracle evidence and does not equate JSON with quality; `10-CODEX-AND-CHINESE-ROLES.md:29–42` separates the choice, the generation, the blind review and the receipts. The presence of rules does not prove their execution by a future Kiro session.

## Rules and skills read by address

Read in full are `02-DATA-CONTRACT.md` (90 lines), `04-QUALITY-AND-SPLITS.md` (72 lines), `10-CODEX-AND-CHINESE-ROLES.md` (52 lines). `06-SOURCES-AND-SKILLS.md`, `16-CONTEXT-AND-TRANSACTION-CASES.md`, `curriculum/INDEX.md`, the curriculum JSON and two cards are read by address; I do not claim a full loading pass of the whole project.

`skill_load_status`: the context-mode SKILL and `C:/Users/usr01/.codex/RTK.md` are read in full; `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `output-readability-gate-SKILL.md` — addressed excerpts, not a full loading; `human-communication-GLOSSARY.md` — the whole content text 1–46. The AGENTS instructions are received in the current context; there was no full rereading of the canonical AGENTS/CLAUDE here. Not one unfinished skill is marked as fully loaded. Context Mode was first used for the selection of the material; after two hung readings it continued with short limited outputs through the terminal. The encoding errors of the first own reading are corrected; this is not a launch of a check of the project.

## The binding of the remark to the content

Hashes and file times are recorded only for the files supporting the remark P2. Paths relative to preparation; time UTC.

| File | SHA-256 | mtime UTC |
|---|---|---|
| curriculum/reference-examples.jsonl | `8302f704c71c243c7f9a0434431eae68705385312af64e37179bcfbc7ac6d428` | 2026-10-25T11:13:25.976093Z |
| curriculum/translation.json | `c8b2c9fc60039c76af6473afbaae217cad513466d34138ab3906926e5b8d3ae4` | 2026-10-25T11:13:27.341040Z |
| tools/sets.py | `168f41043474a2381661ac5515bd9f6c925ee1d88f78e462d60ab871662f637a` | 2026-10-25T09:53:57.871105Z |
| 02-DATA-CONTRACT.md | `49d8dacf8b8b05e4ed2d2164c68d54484e7f02d3a52d28ddc5fecfb48dd5bb00` | 2026-10-25T09:25:04.922528Z |
| 04-QUALITY-AND-SPLITS.md | `e694bf6a737f2beb5d7126b3eff47f2126fa15366bc1b084f15d5ff7ed033458` | 2026-10-25T09:25:04.927045Z |

Before the return of the packet five hashes are compared again in `2026-10-25T11:39:02Z`: all matched. A repeated parse gave 728 records, 728 unique IDs and only split=reference. The report itself is read back: the Russian text displays, there are no U+FFFD replacement characters. A parallel executor may change the files after this moment. The line numbers of the JSONL mean the number of a physical line/record, not a line of a decoded multi-line prompt.

```text
claim_scope: a limited content review of the preparation; 1 static remark P2
evidence_scope: 9 JSONL / 728 records parsed; a full counted semantic review of 224 records; an exact readback of the samples and of the code
count_claimed: 1 evidence packet; 0 executed oracles; 0 generated or accepted sets
independent_evidence_count: 1 packet of this worker; not 224 independent reviews
subagent_id_or_NONE: /root/learning_set_quality
downgrade_needed: the full corpus, Hebrew quality, Kiro execution, runtime acceptance and training are not confirmed
```
