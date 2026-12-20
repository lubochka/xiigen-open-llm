# What was checked in this analysis

Date: 23 October 2026. Work: an explanation of the saved experiments and navigation through the sources. A new experiment, training, build or transfer of an experimental edit into the product were not performed by this analysis.

## Correspondence to the request

| Requirement | Where it is met |
|---|---|
| A plain description of the essence of the experiments | 12 thematic sections of SIMPLE-EXPLANATION.ru.md |
| State the exact stage of the change | The pipeline map, the tables and the field stage in each card |
| The usual arrangement → the change → the result → the mathematics | The main explanation and the separate reference BOOK-FORMULAS.md |
| Reliance on the book and the actual experiment | Pinned links, printed/PDF page numbers, separate levels of checking |
| Keep useful results without exaggeration | The early E48, the late E24, resource optimizations, losses and negative controls |
| A convenient RAG for future passes | 76 cards, 1030 sources, lexical search, an instruction for continuation |

## Applied project skills

The rules relevant to the task from `docs/skills` of the pinned snapshot of the project were applied:

- `architect-behavior-classifier-SKILL.md`: establish the real producer, the saved state and the consumer; distinguish memory and gradient training.
- `phase-planning-SKILL.md`: determine the verifiable result of this pass and the sequence source → mechanism → explanation → retrieval.
- `plan-review-SKILL.md`: compare the coverage with the request and not turn the study into an unordered runtime project.
- `generated-code-review-SKILL.md`: check the method bodies and the mathematical conditions, rather than trust names and outdated comments.
- `prompt-patch-authoring-SKILL.md`: prepare an exact task for the next study with sources, a scope of action and conditions for stopping claims.
- `human-readable-architecture-audit-SKILL.md` and `human-communication-GLOSSARY.md`: explain through input, action and observed result, keeping the difference between the mechanisms.

This is an application of the rules to the study and the text. A full execution of all historical project procedures and a new architectural audit of the product are not claimed.

## Independent checks of the text

A check of the experimental claims and a check of the mathematical formulas were performed separately. They read the main text and the primary sources related to it; these are checks of sources, not independent repeated launches.

After the remarks the following were corrected and re-read:

- **E40V2:** the trust levels are set by labelled templates with seven features, not computed from the input confidence.
- **E25/PQ01:** the whole gain of the repeated panel belongs to familiar POS sequences; on new ones 2/6 remained. The contribution of the bigrams alone is not isolated separately.
- **E24:** the late positive run is kept together with the absence of a link between the trained KNN and the measured consumer.
- **MKSC01:** the typo of the primary report about before-target is separated from the actual raw; both A/B links are given.
- **Frozen output:** the general gradient is denoted by g_z; the particular CE case p−t is not passed off as the full DPO gradient.
- **DPO:** exact-pair with a sum over the mask is separated from legacy with averaging; the shown loss does not include the outer weight of the pair.
- **Context:** a match means the presence of a common POS tag, not the equality of two arrays.

The mathematical check after the corrections: `PASS_BOUNDED_MATH_AND_EXPLANATION`. The check of the experimental explanation is accepted in the checked volume. Separately checked were the clarity of README/RETRIEVAL and 11 routes to the sections of the main explanation.

## The boundary of the sources

The main source ref: `916c93cc96a674fd65d82b382c5277532fc5b717`; the book: `d80d25515ba7e475a1cd9111d3f012e9b3805bee`. For the historical code of E18 a separate version `530c1e0581fa854574bd8608a7576a80236f2ebd` is given.

The catalogue includes all 479 Markdown paths of the folder under study and all 350 Markdown paths of the book. This is the completeness of the navigational metadata, not a claim of a line-by-line check of 829 documents. From the book the needed source sections and explanatory notes were read by address. For 49 candidate cards the level of checking is kept conservatively: a summary section is not turned into a personally re-checked primary experiment.

An obtained text, reading an essential section and reproducing an experiment are different levels. The states `text_materialized`, `metadata_only` and `lfs_pointer` are kept in the catalogue. Additionally the field `path_verification` shows whether the existence of a path is checked by the Git metadata/the obtained file. The primary paths from summary candidates that were not in the loaded trees were checked by addressed presence queries; they are not declared fully read.

Git LFS may hold raw results or binary states not obtained in this pass. For them the available report is quoted with the corresponding reservation. The bitwise equality of models in the optimizations is given from the protocols; a new comparison of all checkpoint files was not performed.

## Check of the navigation and of the execution of the search

Checked were the structure of JSON/JSONL, the uniqueness of 76 cards, 277 links from the cards, the accuracy of the tree coverage, 162 local links/anchors and 466 pinned links to source paths. Eight search checks cover the context of book, LoRA, E06, E24, BPE, MC01/AdamW and the original mathematical sections; no errors were found. These are checks of a new navigational tool, not tests of the product or a repetition of old experiments.

The search reads only the JSON files published next to it. A generation service and a vector database are not deployed. The cards are ready for connection to another RAG, but its quality was not measured in this pass.
