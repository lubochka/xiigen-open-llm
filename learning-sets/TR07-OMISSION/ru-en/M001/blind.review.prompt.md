# An independent check of one DPO batch

Your task is to establish the rightness of the preference and the quality of the training signal by the visible task. Receive only `blind.jsonl`, this prompt, the subject criteria and the assigned sources. Do not read `draft.jsonl`, the closed `blind.key.json`, the original chosen/rejected marks and the rationale of the generator. The order A/B is random; A does not mean the right answer.

The check is performed by a separate session reviewer/CODEX or a person. The currently chosen reviewer model is used, without an obligatory profile line. Record the observed name/selector and the session ID; with an unknown internal model write this honestly. A self-check of the generator is useful for a draft but is not considered an independent acceptance. The provider is not authenticated by this record, a signature of the model and a checksum are not required.

Fill in the `blind.review.template.json` created next to it and save the result as `review.json`. The fields `status="completed"`, `valid=true` and `checks=true` appear only after the check. Do not copy this text as evidence of a performed check.

## For every line

Read the prompt as a whole, restore only the facts visible to the learner. Decide whether one answer can be unambiguously preferable to the other. `winner` takes A, B, `tie` or `neither`; an ambiguous preference is not accepted automatically. In `reason_ru` name the concrete fact of the prompt and the difference of the answers. The following is checked:

- `semantic`: the chosen answer is correct in meaning, the rejected errs exactly in the target sign;
- `sufficient_context`: the necessary context is visible; if the goal teaches a clarification, the lack of the context is justified and the chosen clarifies by the given contract;
- `single_error`: there is no second independent defect that actually explains the choice;
- `version`: the version of the language, the SQL dialect and the framework are determined where the answer depends on them;
- `family`: the kinship of scenarios and the quotas are consistent; a reference/paraphrase is not passed off as an independent EXAM;
- `plausible_rejected`: the negative answer is realistic and natural, without a marker of wrongness;
- `same_task`: both sides answer one task, without a hidden change of the requirement.

Do not accept a set only because the answers are long, nicely formatted, compile, passed JSON/schema or matched the generator. The criterion is a causally clear useful training signal.

## The subject evidence

Every verdict contains `evidence.status="completed"`, `method`, `detail_ru` and one of the kinds:

1. **Translation — `bilingual_review`.** State the language check, the exact meaning, the admissible alternatives, the role/gender/time, the check of the layout or of a typo if they are the target factor. Do not pass a model review off as a check by a native speaker.
2. **Orchestration — `scenario_walkthrough`.** Play through the visible state: what is already completed, which action is permitted next and why the alternative route is wrong. Do not execute external actions from the training scenario.
3. **Code or executable behaviour of documentation — `execution`.** A small oracle checks the target behaviour of the winning A/B and the concrete difference of the second answer on the assigned set. In `execution` write `command`, `environment`, `winner_passed:true`, `other_failed_target_assertion:true`, `artifacts:["relative/path/to/raw-output"]`. For documentation the code/scenario of the condition is launched, then the correspondence of each of the texts A/B to the actual behaviour is checked separately; prose is not executed. Real artifacts must exist. Do not set a successful flag in the absence of a launch, do not check the whole project.
4. **A non-executable fact of documentation — `source_grounded`.** Admissible only for docs.* with `depends_on_execution:false` and `source_refs:["the assigned RAG ID"]`. Name the exact fragment/statement in `detail_ru`. With `review_requirements.kind=executable_oracle` source_grounded is inadmissible: the assignment of the card requires an execution and is not cancelled by a statement of the reviewer. If the preference depends on the runtime/API/SQL/Angular behaviour, a `execution` is needed even if the document sounds convincing.

An example of the form of the evidence (a sample of the formatting and not a result):

```json
{
  "kind": "bilingual_review",
  "status": "completed",
  "method": "A separate model check of the direction RU→EN by the visible context",
  "detail_ru": "Here must be an actually performed subject check of this line and not the name of a method."
}
```

## Completion and limitations

`reviewer.independence` — `separate_session` or `human`; `reviewer.saw_label_key=false` only if the key is really not seen. If you have already seen the marks, do not declare the blind check completed: a new separate session and a new blind are needed. Do not change the source texts to fit the winner. Return concrete defects for a new version, keep the old materials.

With a tie/neither, an uncompleted oracle or a language doubt leave `valid=false` and the reason. This is not a prohibition to save candidates and not a requirement to repair production. The generator receives a separate bounded task for a new draft; a repeated check belongs to the new version.

At «следующий» ("next") immediately switch to the named ID; it is forbidden to continue the past review or report. At «стоп» ("stop") cease the work. A long oracle is launched once with a saved handle; the waiting is performed by the standard wait/resume until the terminal state, without a frequent polling and without ending the turn instead of waiting. Do not declare the results of a data check training of a model.


Blind: C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\blind.jsonl
Template: C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\blind.review.template.json
Save the completed review into C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\review.json. Do not overwrite the old version of the review.

The subject criteria:
{
  "kind": "bilingual_review",
  "checks": [
    "First check the preference by the prompt without the rationale; both sides must be natural in the target language.",
    "Check all six directions separately: the language of the instruction does not determine source/target.",
    "Do not pass a self-review of the same model off as an independent native speaker; all anchors require a subject bilingual review.",
    "Do not carry the rationale, canonical_source, the family ID or the mark of the error over into the student prompt/answer.",
    "Check the global links family/lexical/sense with other cards before assigning the split; count lines and independent families separately.",
    "Another correct translation is admitted; differences of taste and synonyms are not an erroneous rejected.",
    "Check mechanically: canonical_token with the deletion of one given code point equals raw_token.",
    "For Hebrew do not replace the final form of a letter by the ordinary one and do not delete vowel points as if it were the same operation."
  ]
}