# P14: the origin of the sides of the pair is preserved; the accuracy did not grow

28.10.2026, Q015 / P14-PRIMARY-01. **The measured result:** B preserved the authorship of both sides through the real store and the materialization; the deliberately lossy carry-over A preserved only chosen. This is a confirmation of the separate storage in force and not a found defect of the product.

| Indicator | A: one authorship | B: separate authorship |
|---|---:|---:|
| Right kinds of authors after Store and Prepare | 1/2 | 2/2 |
| Exact texts prompt/chosen/rejected | 3/3 | 3/3 |
| Admission / real DPO updates | yes / 1 | yes / 1 |
| Fresh AdamW, step | 0 → 1 | 0 → 1 |
| Changed q/v values | 896/896 | 896/896 |
| Right answers before → after | 2/4 → 2/4 | 2/4 → 2/4 |
| T1 retained / T2 acquired | yes / no | yes / no |
| Time of the whole branch, s | 0.8812 | 0.3552 |
| CPU, s / bytes allocated | 0.6094 / 29,221,880 | 0.4688 / 28,310,712 |

The actual rejected is the saved answer "+" of S0 on T2; the chosen "−" is set by the generator. The regular passport "without an external teacher" is the same; downstream receives the texts, the passport and the kinds only from GetAll. The negative control with two identical kinds gave identical carry-overs.

The changes of logP of the right answer after DPO that are common to A/B: T1 **−0.003409**, T2 +0.003958, E1 **−0.009113**, E2 +0.002192 nat. The answers before/after: `+, +, −, −`. This is an identical shift of both models and not a gain of B. The conditional rule and the generalization are not proven; the retention refers only to T1, acquired earlier. The base, reference and RNG are unchanged; the moments of the optimizer are nonzero. H64: 79,936 parameters, 896 trainable, 1/1 layer; native Unit/Flow did not change. DPO LR=1e−5, beta=0.1, AdamW .9/.95/1e−8, decay=.01; native StepVector does no clipping. SFT400 is the origin, the moments are not imported.

The first preparation missed the mandatory bound passport: exit1, 4 Forward, 0 updates. Only the local adapter was corrected. The continuation used the former acquisition/before without receiving the answers again and finished with exit0. In all **20 Forward / 4 Backward / 2 updates**, Add **3 = 1 erroneous preparation + 2 successful ones**, GetAll/Prepare 2 each. All the original raw data are kept.

Runtime 4.1476 + 1.9742 = **6.1218 s**; the builds 58.7336 + 8.4464 = **67.1799 s**. The continuation: peak RSS 61,448,192 bytes, allocations 63,359,056. The time/allocations of the branches include the restoration, Store and the writing; the order A→B without repeats does not prove a causal speed-up. A repeated training is not required. NEXT **Q016 / P15-PRIMARY-01**.

Proofs: [original exit](exit.json), [error](failure.json), [acquisition](acquisition.json), [link of the continuation](continuation-01/continuation-link.json), [terminal](continuation-01/status.json), [metrics](continuation-01/metrics.json), [after](continuation-01/after.json), [A material](continuation-01/A/consumed-material.json), [B material](continuation-01/B/consumed-material.json), [A update](continuation-01/A/update.json), [B update](continuation-01/B/update.json), [source](continuation-01/source-manifest.json).
