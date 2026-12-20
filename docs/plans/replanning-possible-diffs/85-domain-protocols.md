# Domain protocols and prompts

<!-- BEGIN mandatory-learning-and-recovery-2026-10-21 -->
## Mandatory rules for a card and any of its prompts

**Finding the tool and waiting for its own operation is the duty of the executor.** Before issuing a command read [contract 31](experimets/31-tool-discovery-and-wait.md) and the real skills/references indicated there; in the catalogue of the current environment find the launch and wait/resume/status, read their schema and keep the provider, handle, start time, H/R and deadline. Do not invent a Kiro API by a Codex example, do not ask the user to choose a tool or to run a command instead of the executor.

**Waiting is not equal to useless polling.** One issue of the entry; then the regular bounded wait/resume of the same session/cell/process ID until a terminal exit or the original experiment deadline. A normal wait may be repeated at silent/running. Two fast non-blocking reads without progress require switching to wait; if it is broken/the answers contradict each other, an independent reading of H/R/claim/exit and of its own PID+start. Do not enter Start-Sleep into a busy terminal. The limit of one wait ≤60 s is not the limit of the experiment; a yield/RPC timeout does not prove an exit/kill/zero spending. After the diagnostics a live process continues to be waited for. The absence of a log does not prove that there was no launch. Do not issue the entry again "synchronously for 25 minutes", do not pick results-NN, do not delete claim/partial, do not shorten TRAIN/steps to two minutes for the sake of the tool. At UNKNOWN keep the unknown spending and analyse the existing launch. Luba's STOP/NEXT take effect immediately.

**Without actual training the task is not done.** Before the execution the recipe must contain the exact original file/method, learner→changed state→consumer, TRAIN/EXAM, the assigned before and the final budget of a sufficient training set. For retention/restore require a shown skill before the intervention; for acquisition a cold start with a check of the acquired behaviour is admissible. Updates, loss, hash and a random correct token by themselves do not prove a skill; partial token learning must not be declared a whole answer/rule. Unit/BPE must really train the memory/rules and read the obtained state. Restore/consumer admits a provably trained artifact without retraining for the sake of a counter.

**0 → 0, an absence of training or an incomplete A/B is not a completion of the experiment.** Record execution_status, learning_validity and hypothesis_status separately; at invalidity the training goal is OPEN. Keep the raw evidence and continue the allowed fix of the setup, and not only write "invalid" and report a success. Do not look for another checkpoint/model/host, do not change the seed/factor, do not increase the steps until PASS: the exact corrected recipe is assigned by the author of the card before a new attempt. Do not delete old experiments. A late saving error does not zero the updates that took place; an unknown number is null, an unexecuted arm is "not measured".

Any useful measured improvement in **a valid training comparison** is a success of its metric/domain; a growth of accuracy is not required, regressions are recorded next to it. A diagnostics of an invalid setup does not close the training goal. The default model of the executor without an override; the exact H/R/entry are below. The report is a Russian R/report.md. The current editing of documents does not allow a runtime. Luba's direct STOP/NEXT take effect immediately even while the goal is open.

The full final order of diagnostics and the criteria: [contract 30](experimets/30-failure-recovery-and-learning-validity.md). At a conflict with the old text below, this block acts.
<!-- END mandatory-learning-and-recovery-2026-10-21 -->

> **Update of 20.10:** the profiles below are a historical design of variants, not an automatic series over all languages and topics. The concrete subject, Student, inputs, host, commands, limits and the next step are assigned by a card of [the single index](experimets/cards/00-execution-index.md). The executor neither chooses nor searches for them. [The acting policy](experimets/00-execution-policy-2026-10-20.md) replaces the old common admissions/bans; the model of the executor is its default session model, the Student is indicated separately. The current phase is only research and documentation.

16 October 2026. **Only a design of checks. Nothing described here was launched.**

The domain sets the meaning of a right answer, and the mechanism the way to get it. LoRA, kNN and the tokenizer are not three domains. One mechanism is checked on several domains only when there is an applicable input and a real recipient of the result. The examples below describe future cases; this is not a created and admitted training set.

For the execution the common conditions [81](81-validation-program.md), a concrete P-ID card from [83](83-check-catalog-and-prompts.md), one profile below and the template [82](82-result-reporting-and-examples.md) are taken. All variants have exactly identical inputs, except the explicitly chosen intervention. Historical results are not recomputed retroactively under a new criterion.

## The applicability map

| Profile | Task | Which P-ID groups to use when a corresponding consumer is present |
|---|---|---|
| D01 / CD | Understanding and documenting C# | P01–P14; P16–P27; P39; P41–P43; P68; P70–P72; P75–P80. Choose a concrete link, not the whole range. |
| D02 / CS | C# AST, code analysis, classification and rules | P16–P18; P26–P50; P71–P74; P77; P79–P80. |
| D03 / SQL | SQL and the meaning of a table result | The common P01–P27, if the route uses them; P29–P33 for formulas/ranking; P69 for schema retrieval. The real SQL consumer must be named, its presence is not assumed. |
| D04 / TR-ENRU | EN→RU translation | P01–P25 for the neural/common path; P28; P43–P59; P60–P67 by the applicable direction; P75–P78. |
| D05 / TR-RUEN | RU→EN translation | The same common mechanisms, but separate data and results; especially P51–P67. The EN→RU history does not replace this check. |
| D06 | Morphology, parts of speech, links of words | P16–P18; P23; P28; P43; P45; P47; P51–P56. |
| D07 / RT | Intent and the choice of a domain/route | P20; P23; P30–P34; P38; P40–P42; P49–P50; P62–P64; P73. |
| D08 / WK, FL | Execution traces and a multi-step task | P18–P25; P38–P42; P44–P50; P70. |
| D09 / GR | An answer by sources and the knowledge graph | P16–P25; P30; P32; P60–P64; P69; P74. |
| D10 | TypeScript/Angular | Analogues of the structural and replay questions only with its own parser and a real consumer; the Roslyn conclusions are not carried over. |
| D11 | HE→EN and separately EN→HE | A conditional extension of the language contrasts; each path, the language of the tokenizer and the direction are confirmed before training. |
| D12 | ES→EN and separately EN→ES | A conditional extension of the language contrasts; its own forms, admissible variants and meaning rubric. |

The range is a search orientation, not a promise that all items are active in this domain. The applicability is confirmed by a concrete call and the data type from the card. A missing consumer gives the status "a component experiment, the product effect is not checked", and not a failure of the quality of the domain.

## The common quality rubric

Before the experiment record for each case 2–4 checkable meaning points and separately a critical contradiction. The assessment of a case is the share of the fulfilled applicable points; the total of the domain is the average first inside the families, then between the families. Points that are inapplicable are excluded from the denominator, and do not become free points. The composition and the weights are fixed in advance.

This rubric is for new experiments; it does not replace the scorer of an already started campaign. Besides the partial score show full solutions, critical errors and acquisitions/losses. One can have a useful partial gain at the former number of fully right tasks.

## D01. Documenting and understanding C#

**The meaning of the result:** the answer correctly explains the behaviour of a concrete method, and does not repeat a nice common template.

**Minimal differences:** `x < limit` against `x <= limit`; `s == null` against `s.Length == 0`; `a - b` against `b - a`; a return value of 0 against 1; an exception against an admissible result; the order of two operations with a side effect. As a meaningful case one can take a method returning `s is null ? 0 : s.Length`: assess separately the null branch and the ordinary length. For `<`/`<=` the value at the boundary is mandatory.

**Controls:** an identical behaviour with another variable name; an identical form of code with a changed condition; borderline null/an empty string/equality. For an overflow name checked/unchecked and the type in advance, otherwise the gold is ambiguous.

**Material:** for a check of tokens 3 contrasts without training are enough. For a small L the initial design is 8 training meaning cases, 4 DEV and 8 check cases from other sources or compositions; this is the budget of a pilot, not a guarantee of detecting an effect. TEST cannot be built only by renaming TRAIN. If the question concerns the common prefix of DPO, change only the way of training the prefix, not the size of the set and the base at the same time.

**Metrics:** right meaning points and critical errors; preference separately; the time to a set meaning level, tokens, RAM. When comparing an initial/warm base, the cost of its preparation is taken into account separately and in the full cost of the scenario.

**Prompt:** "For P-ID compare A/B on D01. Fix the semantics of the chosen methods and the checks of null/boundary/order. Show both sides of each pair after the real tokenization and masking. After an allowed L get the own answers of the Student, assess the branches of the behaviour separately. Keep the renamed control and the new meaning contrast. Do not replace the output of the trained Student with a reference description".

**Good:** the answer correctly distinguishes `<` and `<=` at equality. **Bad:** "performs a check of the value" is counted as an explanation of both opposite branches.

## D02. C# analysis and structural rules

**The meaning of the result:** a classifier or a memory chooses the right class/rule by the structure of the code and the context of the project. Generating text is not required here.

**Differences:** an identical AST with another semantically significant constant; the order of operators; two files with an identical node name; an identical local fragment in different enclosing contexts; a rare class; a security error against only formatting.

**Controls:** formatting and renaming without a change of meaning; another project with the same class; a borderline ambiguous category. Separate TRAIN/TEST by project or original family, if a transfer between projects is claimed. Fix the real label IDs, do not invent them from the name of a folder.

**Metrics:** macro-F1 and a confusion matrix with the support of each class; the number of wrongly blocked correct decisions; the cost of retrieval/memory training; errors on new projects separately from familiar ones. A rare class with zero support does not get an invented perfect score.

**Prompt:** "In P-ID/D02 restore the meaning of the labels and the real structural input. Compare the chosen representation/rule on the same cases, holding the split and the order. Start with three structural contrasts. At L-memory show separately the gain from the added lessons. Do not declare a positive historical result false because of a defect that was absent in its saved split".

**Good:** the classification of formerly erroneous cases of another project improved. **Bad:** the accuracy grew because variants of one file got into both parts.

## D03. SQL

**The meaning of the result:** a query or an explanation corresponds to the result over the given tables. Equivalent queries are admissible, a coincidence of the text is not required.

**Differences:** NULL and three-valued logic; `<`/`<=`; INNER/LEFT JOIN with a missing row; COUNT(*)/COUNT(column); WHERE/HAVING; negation; the sort order. The control tables contain in advance both ordinary and distinguishing rows: for example one row with NULL, so that the COUNT variants differ.

**Controls:** renaming a column; duplicates; an empty table; an identical set of rows in a different order, if ORDER BY is absent. Name the SQL dialect and the bag/set semantics in advance.

**Categories:** S — manually set small tables and the expected logic; C — the real SQL/representing component; L — only at an existing allowed trainable SQL path; U — its real consumer. A simulation of the answer of the server does not prove the work of the SQL route.

**Prompt:** "For P-ID/D03 fix the dialect, the schema and the tables on which A/B give different results. Assess the truth of the answer by the rows, NULL and multiplicity, not by textual similarity. Find the real consumer. If it does not exist yet, limit the conclusion to the chosen level C/S and prepare the exact missing interface; do not create a second trainer".

**Good:** COUNT(*) and COUNT(nullable) are distinguished on a real distinguishing table. **Bad:** both queries are checked only on data without NULL and declared equivalent.

## D04. EN→RU

**The meaning of the result:** the participants, the action, the negation, the obligation, the quantity and the links of the sentences are kept. The beauty of the wording is secondary.

**Differences:** `Alice follows Bob`/`Bob follows Alice`; `must`/`may`; `not`/an assertion; singular/plural; a pronoun with an unambiguous context; a linked adjective/noun; a phrase through punctuation and a clause boundary. For a gender contrast give a context that really sets the sex/gender; do not apply a universal rule "after a feminine word everything is feminine".

**Controls:** an admissible synonym; a change of only the punctuation without a change of the relations; an unknown word; two possible referents. An ambiguous referent does not turn into an unambiguous gold retroactively.

**Material:** separately the recognition of a saved phrase, a new composition of familiar parts, a new meaning case. In a check of memory the needed answer/composition must be reachable by its claimed mechanism. In the neural path real generated answers, not a copy of the chosen side. EN→RU and RU→EN have different sets and reports.

**Prompt:** "In P-ID/D04 assess the preservation of the role of the actor, the object, the negation and the modality by points set in advance. Trace the input language, the direction key, the found words/phrases and the verifier up to the final answer. For the confidence code show the raw and the final value, but do not count them as meaning accuracy. For UTF-8 keep the bytes before decoding and the place of the corruption".

**Good:** the disappearance of `not` counts as a meaning error even at a nice translation. **Bad:** a coincidence of several Russian words gives a high quality, although the participants of the action are mixed up.

## D05. RU→EN

**The meaning of the result:** the same set of meaning relations, but another actual input, language, history and direction.

**Differences:** «Анна следует за Борисом» ("Anna follows Boris")/the reverse roles; «не должен» ("must not")/«может не» ("may not"); the word order while keeping the roles; the Russian cases; the context for a pronoun; a new correction of an old erroneous pair. An English input labelled RU→EN is not a positive experiment of translation from Russian.

**Controls:** a literal repetition of an already accepted lesson; a meaningful correction with similar words; an irrelevant history of another direction. For history admission show three outcomes separately: an exact duplicate, a new meaning, a correction of a former error.

**Prompt:** "In P-ID/D05 check the real Russian source and the direction key. Compare A/B on one meaningful correction, an exact duplicate and a lesson of another direction. Measure the usefulness of the admission: whether the right answer changed after accepting the lesson, and not only the counter of records. The old right lesson must remain available. Do not count an EN→RU check as RU→EN".

**Good:** a new negation in a correction is accepted and kept in the English answer. **Bad:** the history rejects it by a coincidence of words, and the report counts this as a successful deduplication.

## D06. Morphology, parts of speech and links

**The meaning of the result:** the context determines the role of a word and the links between words, including the role in another part of the sentence.

**Differences:** «они стали работать» ("they started to work") and «из стали» ("made of steel"); one token in different syntactic roles; an adjective linked with a concrete noun; a pronoun across phrases; a word unknown to the dictionary with a sufficient context. An explicitly written gold role/link is needed, and not only an approximate similarity of a vector.

**Controls:** a known dictionary case, an ambiguous one without a sufficient context and a new context of the same word. Separate the quality of the original POS/parse, the quality of the representation and the quality of the final decision. A wrong POS hypothesis must not automatically become a hard ban on a correct candidate.

**Prompt:** "In P-ID/D06 compare the decisions on one word in two contexts. Fix the parts of speech, the dependency and the referent separately, then show which of these fields the consumer really used. Check the usefulness of a learned memory and of a fixed rule at an identical input. Do not count an increase of the dimension as a proof of the preservation of meaning".

**Good:** the right role is conditioned by the context and improves the linked translation/decision. **Bad:** an exact label on TRAIN is passed off as a transfer to a new context.

## D07. Intent and the choice of a domain

**The meaning of the result:** the needed allowed route is chosen, and the decision inside this route is useful to the user.

**Differences:** C# code in a request to explain, fix or translate a comment; SQL inside natural language; an unknown intent; identical vocabulary with a different goal; multi-intent. The true goal is set by the scenario, not by the name of a helper file.

**Controls:** an unambiguous known domain; an ambiguous request with an admissible clarification; an unknown domain. Counting the exact routing accuracy is not enough: measure separately the quality after the route, false rejection and the cost of extra calls.

**Prompt:** "In P-ID/D07 pass identical observations to two choice policies. Show the actual condition of the choice and the consumer, not only the name of the router. Measure the correctness of the route and of the final decision. For hybrid compare the fixed and the trained policy on the same saved states; do not train four new states if only four variants of getting an answer are needed".

**Good:** the new route improved the final answer at a known price of additional calls. **Bad:** the router became more confident, but the downstream does not use the chosen domain.

## D08. Trace, Unit, Flow and a multi-step task

**The meaning of the result:** the necessary actions, their order, the links of the inputs/outputs and the conditions of execution are not lost.

**Differences:** check the access before writing/after writing; several outputs of one Unit; a dependence of the second step on the first; identical actions in different episodes; a real remediation against a common template phrase; training with a partially accepted batch.

**Controls:** a permutation of independent actions; dependent actions with a changed order; a refusal in the middle and a restoration; another's output object with a change after being added to the memory. A control refusal is set only in an allowed isolated future experiment, not in a working process.

**Prompt:** "For P-ID/D08 trace the original pair → subtasks → Unit inputs → changed state → ordinary answer. At each boundary keep the meaning difference chosen/rejected. Compare one concrete boundary A/B. If the training text was replaced by a template of the error type, show this separately from the quality of the trainer. For a restoration check both the absence of a double application and the presence of a new useful decision".

**Good:** after a lesson the order of dependent actions was fixed and this reached the final Flow. **Bad:** the Unit count grew or the JSON was saved successfully — so the multi-step training is successful.

## D09. An answer by sources and the knowledge graph

**The meaning of the result:** the needed evidence is found and it really influenced the right answer; irrelevant data did not replace the source.

**Differences:** a significant fact after a cut prefix; a fact only in metadata; two documents with an identical beginning and different relations; valid/stale/empty seeds; a link through two nodes; a new confirmed correction to an old fact.

**Controls:** a question without an answer in the corpus; an irrelevant addition to the pool of candidates; mixed valid/stale seeds; a source contradiction with a resolution rule set in advance. Assess the retrieval recall@k by the gold evidence and the final grounded answer separately.

**Prompt:** "In P-ID/D09 use a small corpus with the sources of the answer indicated in advance. Compare only the chosen property prefix/index/seed/fusion. Show the actual ContextText and who consumed it. If it is passed to no one, do not attribute the retrieval result to the product. Measure the search speed and the number of right answers separately".

**Good:** the needed late fact became available and changed an erroneous answer. **Bad:** a non-empty list of nodes returned, therefore the answer is declared grounded.

## D10. TypeScript/Angular — a conditional structural transfer

The mention of this domain in the new helpers does not confirm a ready training route. First name the real parser/consumer and do C on three contrasts: the order check→call, the optional/nullish behaviour with a language version named in advance, the synchronous/asynchronous order. Carry over the meaning of the E13 question, and not the Roslyn kind names. For Angular fix separately whether the TypeScript code or the template binding is checked; these are different inputs.

**Prompt:** "For P-ID/D10 establish a concrete language version and path. Give two semantically equivalent syntaxes and one close one that differs in behaviour. Show whether the real representation keeps the difference and whether the consumer uses it. If there is no path, return a limitation of applicability, do not create the whole domain for the sake of an experiment".

**Good:** the correctness of the choice on a real TS AST with a known cost. **Bad:** a successful C# ExpressionBody experiment is declared a proof for Angular.

## D11. Hebrew and English — each direction separately

This profile is applied only when a real language path is found. The first meaning contrasts: negation, subject/object, number, gender at a sufficient context, the preservation of a name and a quantity. Explicitly set participants remove the ambiguity. Check the real Unicode tokens and the target language; a Latin transliteration does not replace correct Hebrew, if the contract requires Hebrew.

**Prompt:** "For P-ID/D11 choose exactly HE→EN or EN→HE. Fix three contrasts with a checked language gold and allowed variants. Measure separately the preservation of meaning, the grammatical agreements and the encoding corruptions. Do not carry the Russian morphological heuristic over; the role/referent must follow exactly from this input".

**Good:** the negation and the roles are kept in a concrete direction. **Bad:** Latin words in the answer are counted as a success of EN→HE, or a success of EN→RU is declared a transfer without a measurement.

## D12. Spanish and English — each direction separately

The first pilot only after a confirmation of the consumer: an assertion/negation, different actors, singular/plural, an explicitly distinguished tense and modality. Admissible omissions of an expressed subject and variants of translation are set in advance by a language gold, and not by a rule of string coincidence. An ambiguous source gets several admissible interpretations or is excluded from the narrow causal panel before the experiment.

**Prompt:** "For P-ID/D12 choose ES→EN or EN→ES, fix the contrasts and the admissible grammatical variants. Compare one mechanism on the same inputs; show the meaning correctness and the price in time/memory. In the absence of the needed language path limit the result to C/S and mark explicitly that the training of the domain is not checked".

**Good:** different correct wordings get an identical meaning score. **Bad:** a right synonym is declared an error because of a mismatch with one reference.

## Cross-cutting mechanisms: not additional domains

### M1 / MM. The common memory and the typed Unit

Apply P16–P25 and P60–P64 to one really used payload from D01–D09. Minimally: one lesson, its paraphrase, a negative contrast; then the addition of an irrelevant lesson and of a correction. Check the absence of a loss of an old useful decision, of aliases and of a change of the stored Output through an external reference. For an immutable string and a mutable object the conclusions differ. Do not declare a generic bug active in a domain without a concrete type.

**Prompt:** "Name the actual TInput/TOutput and the call. Check one lesson before/after, the stability to an irrelevant addition and to a mutation of an external object. Count separately the memory, the retrieval quality and the quality of the final answer".

### M2 / PT. The neural core and pretraining

Apply P01–P14, P68, P75–P78 to D01, D03, D04 or D05 with a real tokenizer/state. First C on a small tensor/sequence at a numeric error; L is needed only for the question of an acquired behaviour. Distinguish the embedding, the projection, q/v-LoRA and the output layer. A change of the vocabulary requires a meaning compatibility of the IDs, an identical dimension is not enough.

**Prompt:** "Match the allowed parameters, the answer boundaries, the length and the mask with the current consumer. For a concrete P-ID separate the finite-difference/component correctness from training. Do not carry an old checkpoint over into another vocabulary. Measure the speed on identical work, and the sample efficiency on an identical target ability".

### M3 / DC. The transformation of material into trainable structures

Apply P06–P07, P13–P14, P18, P26, P39, P48 and P70 only to the real material→Unit/Flow/vector contract of the chosen domain. Begin with the preservation of one significant negation, operator, role or order. A finite refusal at an external public helper is not equal to a skip of NaN in the regular builder: check the actual input.

**Prompt:** "On one original meaning show each representation after the transformation and the exact difference of the two sides. Check its preservation up to the recipient of training. If the input is regularly rejected before the suspected section, record the protection and do not declare a bypass reproduced".

## Continuation between domains and the choice of the architecture

For the question of forgetting take the state after D01, save it, then train the allowed D04. Do not change the old D01 exam. Show the new acquisitions of D04, the losses of D01 and the full cost. The reverse order is a separate future question, not a mandatory third campaign.

For each domain the final table must contain: the applied architecture, the useful indicator, the price, the conditions of applicability and the uncertainty. A common winner is not assigned. For example, a memory may be the best by cost in repeating known situations, and another path in new compositions. This is a result that helps to choose the architecture by the task.
