# The preparation of the learning-sets and the check of the future work of Kiro

Date: 25.10.2026. Phase: reading and checking the preparation, without generation, training and a change of the packet.

**By Luba's clarification, Kiro has not created anything yet. The assigned place of the future results is `C:/Projects/llm_mvp_core/learning-sets`. Therefore now the preparation is checked, and not the quality of an already executed generation.** The absence of results is not an error of the executor. The acceptance of the first batch and the choice of the material for it were not executed in this review.

## What requires attention before the first batch

| Question | Established fact | What is required of the executor |
|---|---|---|
| Working paths | In `14-GENERATION-CAMPAIGN.md:11–22` and in the first command `execution-queue.json` `C:/x/lsets` remained. Luba assigned another root. The catalogue `C:/Projects/llm_mvp_core/learning-sets` does not exist yet at the moment of reading — this is expected before the start of the work. | Use the root assigned by Luba and the same `--work-root` for the preparation, check, registration and export. For the first assigned stream the command `prepare` creates the catalogue `C:/Projects/llm_mvp_core/learning-sets/TR07/ru-en/M001`; the absence of this catalogue now does not require a repeated launch of anything. |
| Availability of the RAG | `C:/x/xp-rag` is absent. In the current library `preparation/rag/manifest.json` contains only `schema_version`; this is not a full source for `prepare`. The full RAG is found in the local Git objects, see below. | Before the call of the generator fix a really available `--rag-root` containing the full `rag/manifest.json` and `rag/sources/RAG-NNN.md`. Do not substitute the sources by similar documents and do not count the short headers in `preparation/sources` as the needed fragments. |
| P2: lexical groups in the active samples | In 36 active curriculum references `lex:*` are included in `leakage_group_ids`, whereas the current rules separate the lexical family from the origin of a scenario. The validator treats such groups as common for the separation of the samples. | Align the active markup of the examples and the contract before copying this sample into new batches. Keep the lexical link separately, and leave the origin of the scenario in the split groups. Do not delete the old data. Detailed records and the limits of the conclusion are in [the content check](2026-10-25-learning-sets-data-review.md). |

The first two items are conditions of the local launch, and not evidence of bad work of Kiro. The third is a confirmed discrepancy of the preparation; a refusal on a real new batch was not observed, because there is no generation yet.

The working paths of the packet admit an adaptation: `03-GENERATION-AND-KIRO.md:13` allows an existing checkout in another place and explicit `--rag-root` / `--work-root`. Changing the chosen model for this is not required.

## The found source of the RAG

The check is executed by reading Git objects in `C:/Users/usr01/Documents/xiigen`, without switching branches, fetch, checkout or extracting files:

- The local ref `origin/main` pointed to `48566132e35de822446fbc42d60d8f4728a755ca`.
- The catalogue in this commit: `llm mvp/learning-sets/preparation/rag`.
- The manifest contains 57 sources. Read are the bytes of all 57 `rag/sources/RAG-NNN.md`; their SHA-256 matched `local_excerpt_sha256` in the current `sources.lock.json`: 57 matches, 0 absent or changed fragments.
- The local branch `main` did not contain this catalogue. Therefore the instruction "take main" without an exact ref and a working path is insufficient for this checkout.

This confirms the presence of the needed bytes in the local Git, and not the presence of a ready working RAG catalogue and not a content check of all 57 primary sources. I did not create a working copy of this packet within the review.

The dependency is essential: [`sets.py:302`](<C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation/tools/sets.py:302>) reads the manifest from the passed `--rag-root`, requires the assigned source ID and checks the hash of every fragment before forming the prompt. An empty manifest must not be considered an admissible fallback.

## How the acting preparation is arranged

The main entry point is [`00-START-HERE.md`](<C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation/00-START-HERE.md>), the current queue is [`execution-queue.json`](<C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation/execution-queue.json>). It has 162 streams; the packet describes 119 cards and 728 active public references. The number in the historical queue does not assign the next launch. The first assigned stream is `TR07-OMISSION`, profile `ru-en`, a batch of 10 rows.

The roles are fixed in [`10-CODEX-AND-CHINESE-ROLES.md`](<C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation/10-CODEX-AND-CHINESE-ROLES.md>):

1. CODEX chooses one topic, profile, objective, sources and families. This is a separate decision bound to a concrete `request.json`; a review of this folder does not replace it.
2. Kiro uses the Chinese model actually chosen by the user for the creation of candidates. Its real name is kept; the name of the evaluator model must not be substituted into `generator_model`.
3. CODEX independently solves the tasks from a blind A/B packet. It is not given the preference key and the author's explanation of the right side. The profile of the checker indicated in the packet as `astra 6 ultracode` is confirmed by an available configuration, and not by an invented name or a receipt from the generator.
4. The content assessment and the necessary language/executable evidence precede `validate → audit → merge → compose → export`.
5. The export remains an exchange format. It does not prove compatibility with the native learner, the training of the Student or an improvement of the model. This is a separate later stage.

`prepare` only assembles the request, the prompt and the templates. It does not call the Chinese model or CODEX. The saved receipts and hashes provide the link of the artifacts; the packet directly admits that this is not an authentication of the identity of the model on the side of the provider.

## What to check the first actual Kiro batch by

These are criteria for a future reading of the results, not an order to start additional models or training in this session.

| Check | Sufficient evidence | What is not considered sufficient |
|---|---|---|
| The needed task is executed | `request.json`, the chosen objective/profile, the assigned families and the original prompt; the related decision of the choice of the material | A topic heading without an exact task; a successful launch of `prepare` |
| The generation really took place | A saved answer of the chosen Chinese model, the actual name and the link with the request | Author's references renamed into generated; filling the template `PENDING` with guesses |
| The preference is meaningful | All necessary conditions are visible in the prompt; `chosen` satisfies them; `rejected` has a concrete essential defect; an independent A/B-review with a reason | JSON without syntax errors; a swap of the sides; an answer right only thanks to hidden metadata |
| The set measures the needed skill | One objective and profile, assigned positive/negative classes and opposite context cases where the card requires it | A constant answer "clarify" or "wait"; a one-class set instead of the assigned controls; an unnoticed change of the task |
| The samples are independent | The origin of a scenario and of its derivatives is kept; translations, typos and rewordings of one scenario remain in one split; public references are not passed off as a closed EXAM | Only new `pair_id` or different text rows; an erroneous merging of all independent scenes with a common lexeme |
| The evidence fits the domain | For translations — an actual language analysis of the pair; for `code.*` — the required check of both candidates on identical inputs and version; for `docs.*` — a fitting proof of the fact by the acting contract | `passed=true` without a related confirmation; a source citation instead of the necessary check of the behaviour of the code |
| The real history is kept | Linked raw/draft/review/release, corrections with origin, a report about accepted and rejected rows | A replacement of an erroneous source by a successful version without history; declaring the whole batch good by one example |

For the first batch of 10 rows the content analysis must cover every pair. This does not give a right to call the future thousands of rows of quality: the control is applied to the next actual batch and its artifacts. The quality of the data and the presence of a measured training effect remain different conclusions.

The wait for the work of Kiro is also checked by facts: the existing handle and the state of the concrete process, then the completion and the actual results. An early yield is not equal to a refusal; a promise of a future notification is not equal to a completion. A duplicating launch, an endless reading of an empty file and unrelated work "while we wait" do not replace the wait. The packet already refers to the corresponding rules in [`06-SOURCES-AND-SKILLS.md:50`](<C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation/06-SOURCES-AND-SKILLS.md:50>).

## What is checked and what is still unknown

Read are the entry points, the roles and the essential parts of the contracts, queues and `tools/sets.py`: preparation, separation of families, check, acceptance, merging and export. The saved reports `context-release-checks-2026-10-25.json` and `context-assembly-checks-final-2026-10-25.json` are read as historical evidence of the preparation, not as checks executed by me. The first of them indicates zero real CODEX/Chinese calls and zero trainings; its hashes `sets.py`, `verify_preparation.py` and `index.json` matched the current files.

A slice of the content was checked by one researcher `/root/learning_set_quality` on Astra ultra; its concrete coverage and result are saved in [a separate document](2026-10-25-learning-sets-data-review.md). A programmatic parse of all 728 references is not equal to a semantic check of all 728: the content coverage is limited to the groups indicated in that document.

Not executed were `sets.py`, the check scripts of the packet, builds, tests, model calls, generation or training. Not changed were `learning-sets`, datasets, the runtime state, the product code or Git. The check does not cover all 252 files of the folder line by line and does not establish the quality of the current Kiro model: there are no results of its work yet.

**Status:** the structure of the preparation is studied; noted are a discrepancy of the active samples and two setup conditions of the first launch. The executor and the generated sets are not accepted yet. The next subject of the check is the actual first batch in the catalogue assigned by the user, without a repetition of this general review.
