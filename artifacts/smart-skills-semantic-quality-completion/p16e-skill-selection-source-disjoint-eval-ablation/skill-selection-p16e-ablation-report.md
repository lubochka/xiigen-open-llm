# P16E: ablation report

## The result

72 ablation rows over the reserved eval/holdout material were checked.

Shortcut leaks: 0.

## Controls

1. `remove_prompt_signals`: checks whether or not the choice rests only on the surface prompt summary.
2. `remove_task_context_signals`: checks whether or not the choice rests only on the task/context boundary.
3. `candidate_order_permutation`: checks whether or not the skill is chosen because of the order of the candidate list.
4. `remove_diagnostics_only_candidate_order_guard`: checks that the diagnostics-only guard is not a selection authority.
5. `source_id_title_path_leakage_attempt`: checks whether or not provenance/source/path-like material helps.
6. `exact_prompt_memorization_attempt`: checks whether or not a row passes thanks to exact prompt memory.

## What this proves

At the level of the P16D schema evaluator no shortcut leak was found: candidate order, source/title/path/id and exact prompt do not give a hidden positive pass.

## What this does not prove

This is not semantic-quality readiness. The positive source-disjoint eval did not pass: 0 pass, 8 fail, 4 gap. Therefore an ablation pass without a positive eval pass stays only no-shortcut evidence for the current weak candidate.
