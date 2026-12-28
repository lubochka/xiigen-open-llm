# A causal recomputation from the saved data: the vector component was the sole maximum in 7 decisions of 12 but did not influence the answers a single time

Date of the analysis: 29 October 2026. This is **an analysis of already saved data** and not a new experiment: there are zero trainings, accesses to the model and new observations here. The original counters of the experiment were not changed by a single byte; this file is added next to them and clarifies their interpretation.

## What is corrected here and why

The report of the experiment in the table "What came out" contains the row "Decisions won by the vector: 0 of 12 (limit 64) and 7 of 12 (limit 128)" with the explanation "The representation began to carry the load". The counter was computed like this: a decision was called won by the vector if the winner is the sole maximum by the vector component. From this it **does not follow** that without the vector component the winner and the answer would become different: the other two components could point to the same candidate.

Checking this is the content of the analysis: with an unchanged set of candidates one component at a time is removed, and it is recorded separately whether the chosen example changed, whether the given answer changed and how the correctness changed.

## The source and its fingerprint

| What | Value |
|---|---|
| File of observations | `outputs.jsonl` next to this analysis |
| Fingerprint of the source (SHA-256 over the text with LF line endings) | `96e54498d7b8fe48fc724dbefa356298bc534134f64b8d2c8a174121fd2486c9` |
| Pinned snapshot of the repository | `7d0817d4693c713789b25c75798a2971c9add14a` |
| Trainings, accesses to the model, weight updates | 0, 0, 0 |

## How it was computed

The final score is restored by the same formula as in the experiment: **0.45 × the vector one + 0.35 × the lexical one + 0.20 × the pattern one**, with the rule in force that a tie is resolved by the ordinal number of the example (ascending). The set of candidates is taken from the saved trace and does not change.

The order of the check was exactly this:

1. **First the restoration.** From the saved candidates the winners of all 24 accesses (12 in every arm) are recomputed. All 24 matched the ones recorded in the data; the given answer of every access matched too. This condition was mandatory: had it not been met, it would not have been permitted to compute further.
2. **Then with one component removed at a time.** Its weight is set to zero, **the weights of the two remaining components are not readjusted** and stay as they were. This is how the contribution of exactly this component is checked and not a newly selected mixture.

The correspondence "chosen example → given answer" is taken from the saved observations themselves: in all 24 answered accesses every example invariably gives one and the same answer (the first "Dana", the second "approved", the third "Friday", the fourth "C#"), and the same correspondence is independently recorded in the composition of the set. Therefore the answer with another winner is determined and not guessed.

## What came out

Arm A: the input limit is 64 tokens; with the full score 11 of 12 answers are right.

| Component removed | Chosen example changed | Given answer changed | Right ones became | Lost | Acquired |
|---|---:|---:|---:|---:|---:|
| Vector | 0 of 12 | 0 of 12 | 11 of 12 | 0 | 0 |
| Lexical | 8 of 12 | 8 of 12 | 3 of 12 | 8 | 0 |
| Pattern | 0 of 12 | 0 of 12 | 11 of 12 | 0 | 0 |

Arm B: the input limit is 128 tokens; with the full score 11 of 12 answers are right.

| Component removed | Chosen example changed | Given answer changed | Right ones became | Lost | Acquired |
|---|---:|---:|---:|---:|---:|
| Vector | 1 of 12 | 1 of 12 | 11 of 12 | 0 | 0 |
| Lexical | 5 of 12 | 5 of 12 | 6 of 12 | 5 | 0 |
| Pattern | 0 of 12 | 0 of 12 | 11 of 12 | 0 | 0 |

The only access where removing the vector component changed anything at all is the held-out question about the release in arm B: the reference is "Friday", with the vector component the fourth example is chosen and the answer "C#" is given, without it the first example and the answer "Dana". **Both answers are wrong.** Therefore even in this single case the vector component did not add a single right answer.

## How the former counter should be read now

The former counter of "decisions won by the vector" (0 of 12 and 7 of 12) remains a right measurement, but it measures another property, and it should be called **"the sole maximum of a component"**: how many times the winner was the only maximum by this component. This is a property of the picture of scores and not an influence on the outcome.

The causal influence on the outcome is the three separate numbers above: the change of the chosen example, the change of the answer and the change of the correctness. According to them, in these data:

- **the vector component did not change a single answer in arm A and changed one answer in arm B, and it did not change the number of right answers in either arm (0 lost, 0 acquired);**
- the final correctness in both arms is held by **the lexical component**: without it the right ones that remain are 3 of 12 and 6 of 12;
- the pattern component changes nothing in these data.

## What is preserved from the former conclusions

The analysis does **not cancel** the main result of the experiment. What stays in force: at the limit of 64 tokens all four documents give one vector bit for bit, and at 128 four different ones; both arms answer right 11 of 12; acquired and lost between the arms are 0 each. The distinguishability of the representation is measured and confirmed.

## The limits of this analysis

It checks **only the final ranking** by the saved scores of the candidates. It did not relaunch the selection of candidates, did not rebuild the vectors and did not access the model, therefore it **is not** a full check of the contribution of the representation to the building of the list of candidates: if the vector component influenced which candidates get into the list at all, this would not be visible here. Such a check is a separate work with its own launch. The analysis also says nothing about corpora larger than four documents and about documents with a differing filler.

## How to reproduce this

The scripts and the run logs: [the folder of the evidence of the work](../../../../_runners/R29-AUDIT-R45-attempt-0001/). The recomputation is performed by `recheck-P23-P26-P28.py` (the audit script, without changes) and `r4-causal-recheck.py` (the analysis of the change of the answer and of the correctness, which are absent from the audit script). Both only read the saved data and check the fingerprint of the source before the count.
