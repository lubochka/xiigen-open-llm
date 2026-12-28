# P24 evidence card

P24 created redacted SkillSelection runtime holdout rows before any comparison or promotion.

Rows accepted: 4.

Candidates rejected: 3.

Why the rows may be used as holdout:
- sourceFamily is absent from both compared checkpoints;
- pairId is absent from both checkpoints;
- the rows were not used for training, and common training is forbidden for them;
- the prompts are represented only as redacted summaries and hashes;
- leakage controls block exact prompt, source id, path, filename, candidate order and pair id.

No-overclaim statement:
This is only a eval/holdout rows ledger. It does not prove semantic quality, SkillSelection readiness, full API readiness, runtime promotion or common model replacement.

Next:
P25 must run the side-by-side comparison only on these accepted holdout rows and keep promotion blocked until a separate passing runtime gate.
