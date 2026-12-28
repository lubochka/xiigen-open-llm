# P24 - redacted runtime holdout rows for SkillSelection

Verdict: a small legitimate holdout ledger was created. Accepted rows: 4.

What is accepted:
- the rows were taken only from local skill/guide source families that are in neither the common checkpoint nor the candidate checkpoint;
- raw private text, exact prompt, path, filename, source id, pair id and candidate order are not used as authority;
- every row contains redacted summary, hashes, available skills, expected selected skills and an explicit not-used-for-training flag;
- every row is marked as runtimeInvocationReady, because it has all fields for a future SkillSelection runtime request.

What was rejected:
- candidates with already represented skill families: 3;
- these candidates were written into the gap ledger, not turned into accepted holdout rows.

The proof boundary:
P24 did not run the side-by-side comparison, did not train the model, did not change checkpoints and did not perform promotion. This is only the preparation of an honest eval/holdout ledger.

The next action according to the plan:
P25 may compare the common and candidate checkpoints only on the accepted P24 rows. Even after that, promotion will stay forbidden as long as a separate runtime gate has not passed.
