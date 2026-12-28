# P23 - runtime holdout ledger for SkillSelection

Verdict: no accepted holdout rows were created.

Reason: Not a single row was found locally that has at the same time an accepted runtime-ready form, a proven separation of source family and pair id against both checkpoints, and also a ban on training on this row.

Candidates checked in the gap ledger: 36.

Why this is an honest result:
- P16E and P16E2 are useful as evidence, but the reports themselves say that this is schema-only, not runtime evaluation.
- P21 explicitly records that source-disjoint proof equals false.
- P22 already found zero accepted runtime-eval rows.
- The P16B/P17C rows must not simply be renamed to holdout: the candidate checkpoint was already trained on part of their families, and the rest have no accepted runtimeInvocationReady proof.

What was not done:
- the side-by-side comparison was not run;
- training was not run;
- the common and candidate checkpoints did not change;
- promotion and runtime/common replacement were not performed.

Next correction:
Create new redacted local SkillSelection runtime holdout rows from approved source families that are in neither of the two checkpoints; record the proof of the source-family and pair-id exclusion; then run only the ledger gate anew before any comparison.