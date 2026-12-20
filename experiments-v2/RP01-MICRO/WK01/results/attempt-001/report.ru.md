# WIKI-FEATURE-KEYS-01, separate keys of the features of the router: there is no useful gain

## 1. The status and the passport

The status is `NO_GAIN`: the training took place in both arms, the quality of the route matched completely, the price of the corrected arm is higher. The source code is the pinned state `ab583032562d6656de9dd5ca6fa0a325fd4b1f30`. The subjects are the documentation of programs and questions about the project wiki; the task is to choose the route of a request. The data are simulated by the author of the card, the fingerprint `90d70b9c6998d921465720ac743e095aade7d3f5126b937ae7dd2ee6305ce63d`, 4 training and 6 examination rows. The executor is the default model of the session, there was no checker.

## 2. The quality of the route

| Indicator of 6 requests | A before | A after | B before | B after | ΔA | ΔB | ΔB−ΔA |
|---|---:|---:|---:|---:|---:|---:|---:|
| The route and the goal chosen rightly | 0 | 3 | 0 | 3 | +3 | +3 | 0 |
| Chosen wrongly | 0 | 1 | 0 | 1 | +1 | +1 | 0 |
| Refusal of a choice | 6 | 2 | 6 | 2 | −4 | −4 | 0 |
| The group "identifier against words", right of 4 | 0 | 2 | 0 | 2 | +2 | +2 | 0 |
| The group "simple control", right of 2 | 0 | 1 | 0 | 1 | +1 | +1 | 0 |

Row by row after the training, all six, including the inconvenient ones:

| Request | The route expected | A after | B after | Outcome |
|---|---|---|---|---|
| K-Q1, an identifier | the training of the builder of the trace | the right route and goal chosen | the same | right |
| K-Q2, an identifier | the answer by the wiki | a refusal, the route "not the wiki" | the same | **not chosen** |
| K-Q3, an identifier | the training of the builder of the trace | the right route and goal chosen | the same | right |
| K-Q4, an identifier | the answer by the wiki | the training of the trace chosen | the same | **an error** |
| K-Q5, a control | the training of the builder of the trace | the right route and goal chosen | the same | right |
| K-Q6, a control | the answer by the wiki | a refusal, the route "not the wiki" | the same | **not chosen** |

The decisions of the arms matched in all six rows. A visible skew: all three requests about the trace are decided rightly, and all three requests about the wiki are not, two refusals and one error in favour of the trace. The inner numbers diverged all the same, and exactly on the rows with a collision:

| Request | A: confidence / lead | B: confidence / lead | The sense of the shift |
|---|---|---|---|
| K-Q1, the trained `load_customer` | 0.893 / 0.229 | 0.894 / 0.236 | the right answer is slightly firmer |
| K-Q2, the same words separately | 0.271 / 0.011 | **0.462 / 0.019** | a strong shift, but not enough for a decision |
| K-Q4, "save order" separately | 0.862 / 0.075 | 0.859 / **0.060** | the wrong answer is slightly less confident |
| K-Q3, K-Q5, K-Q6 | — | — | the numbers matched to the digit |

## 3. The price of the non-empty training

| Indicator | A | B | B−A |
|---|---:|---:|---|
| Bytes allocated | 227 648 | 325 280 | **+97 632 (+42.9%)** |
| Snapshot of the state, bytes | 9 737 | 10 135 | +398 (+4.1%) |
| Managed heap before the training, bytes | 1 364 056 | 1 364 056 | 0 |
| Managed heap after the training, bytes | 1 585 080 | 1 691 736 | **+106 656** |
| Time, ms | 6.087 | 4.010 | −2.077; one short process |
| Processor, ms | 15.63 | 15.63 | 0; one step of the counter |
| Peak of the memory of the process, bytes | 33 910 784 | 33 951 744 | +40 960 |

## 4. The proof of a real training and the limits

The weights really were updated: 72 presentations and 3 updates in each arm, the state changed, non-zero parameters 94 in A and 95 in B. Before the training both arms refused a choice on all six requests, after it they choose. The same native `RouteForEvaluation` reads the answers, and only the text of the request without the reference is fed to its input; the state did not change during the reading: the fingerprints before and after the reading matched. The panel is tiny, one short process per arm, the time includes the warm-up of the environment; the publication gate is closed, no readiness of the product is declared.

## 5. The verdict on each useful indicator

Right choices, errors and refusals: there are no changes between the arms: `NO_GAIN`. The price is a measured deterioration: the allocations are larger by 42.9%, the snapshot is larger by 4.1%; this is expected, the keys became longer. The time is smaller in B, but the processor time is the same and equals one step of the counter, therefore I do not consider the difference in time a signal.

Separately from the training result: the collision of the keys is confirmed, there are 38 features in A against 39 in B, that is, in the original encoding two different features shared one coordinate, and exactly the confidence and the lead on the rows with it diverged. By the rule of the card this is a diagnostics of the mechanism and not a useful gain. No candidate of a change is written out, no record is added to the summary list of changes. The decision about the product remains with the owner.

The raw data: [arm A](A/report.json), [arm B](B/report.json), [the snapshot of A before](A/before-snapshot.json), [the snapshot of A after](A/after-snapshot.json), [the snapshot of B before](B/before-snapshot.json), [the snapshot of B after](B/after-snapshot.json), [the only factor](../../one-factor.diff), [the origin](../../source-provenance.json). Next to it in the directory: `intent.json`, the receipts of the issue and of the return of both arms, the output of the arms, the journals `sdk`, `restore`, `build`, the copies of the data and of the origin inside `A/` and `B/`.
