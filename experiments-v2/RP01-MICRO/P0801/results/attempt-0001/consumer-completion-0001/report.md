# The additional check R28-S1: the choice of the character went through the real generator of text

28 October 2026. This is **not a new experiment and not a new training**: the record is added to the already paid
attempt `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001`. The first, obligatory part of the item R28-S1 is closed: the proof
that the choice of the character really goes through the real generator of text and not through a direct call
of the sampler.

## What was not proved earlier

In the eighth experiment the generator with the chosen sampler was only **created**, and the answers of the arms were obtained
by a direct call of the sampler. A created object and an accessible constructor do not equal a called consumer.

## How exactly the call is proved

1. The choosing function is wrapped by a counter: for each generation there is exactly one callback.
2. Inside the wrapper the chain of the calling frames is taken; the product `Inference.TextGenerator` stands in it.
3. The generator reported the number of the forward passes of the prefill and the decoding of the output character;
   its decision matched the character that the choosing function returned.
4. The logits received by the choosing function matched bit for bit the saved logits of the original attempt.
5. The generator of random numbers belongs to the text generator: after an output its next value equals
   the second value of the sequence of the seed, that is, exactly one is spent.

## The state after the training

Exactly the state that the original experiment saved is restored: the weights, the moments of the optimizer and the snapshot
of the generator of random numbers. The fingerprints agreed with those recorded in `metrics.json`. The step counter of the optimizer
remained **404**: additional updates zero, backward passes zero, there was no training.

## The expected against the actual

The expected characters are read from `arms.json` by the arm and the row; the reference of the right answer is read from
a separate `gold-oracle.json` and was not passed into the generation.

| Arm | Row | Expected | Output | Matched | Candidates | Probability of the reference | The reference is among the candidates | Random value |
|---|---|---|---|---|---:|---:|---|---|
| A | T1 | 43 "+" | 43 "+" | yes | 2 | 0.86879754 | yes | 0.12251277506468482 |
| B | T1 | 43 "+" | 43 "+" | yes | 1 | 1.00000000 | yes | 0.12251277506468482 |
| A | T2 | 43 "+" | 43 "+" | yes | 2 | 0.45708230 | yes | 0.12251277506468482 |
| B | T2 | 43 "+" | 43 "+" | yes | 2 | 0.45708230 | yes | 0.12251277506468482 |
| A | E1 | 45 "-" | 45 "-" | yes | 2 | 0.00000000 | no | 0.12251277506468482 |
| B | E1 | 45 "-" | 45 "-" | yes | 2 | 0.00000000 | no | 0.12251277506468482 |
| A | E2 | 45 "-" | 45 "-" | yes | 2 | 0.53939402 | yes | 0.12251277506468482 |
| B | E2 | 45 "-" | 45 "-" | yes | 2 | 0.53939402 | yes | 0.12251277506468482 |

## The boundary of the choice

In both arms there is one and the same **corrected strict** boundary of the accumulated probability "r < acc",
the same as in the product now. The historical experimental copy of arm B keeps the previous non-strict
boundary "r <= acc"; it did not change and is not declared a candidate of the product.

On these numbers the choice with the old and the new boundary **does not diverge at any of the eight outputs**.

## The retention and the negative control

The training row T1: the learned answer is retained by both arms.
The examination row E1: the negative control holds: the right character is absent among the candidates in both arms, the second rule cannot return it.

- Arm A: right answers 2 of 4.
- Arm B: right answers 2 of 4.

A narrowing of the composition of the candidates by itself is not a success: on T1 exactly the probability of the reference grew,
and on E1 the right character is lost even before the second rule.

## The actual dose and the total account

- By this work: generations 8, forward passes of the prefill 8,
  forward passes of the continuation 0, random choices 8, updates 0.
- The forward passes as a running total: the original 12 plus these 8 = 20.
- The four backward passes and four updates of the original attempt are kept without changes.
- The original 12 choices are 8 random and 4 component-wise ones; plus these 8 random ones = 20.
- Another 8 greedy choices of the original generations are counted separately; in all there are 28 calls of the choosing function over the two runs.

## What is NOT proved

- The transfer of the sequential cut-offs into the product is **not performed** by this and is not permitted: the product
  sampler `09.Inference/Sampler.cs` was not changed in this work order.
- The product sampler differs from the one that was there at the original attempt: this is a separate correction of the boundary of the accumulated probability to a strict one and not a change of the order of the cut-offs.
- The memory consumption and the working time of the sampler are **not measured**: the resource axis remains "not measured",
  this is the third part and a separate work order.
- Long answers, a final marker, several random values and equal values at the boundary of the number
  of candidates were not checked here.
- The composition of the candidates left is restored by a repetition of the arithmetic of the cut-offs and compared with the real
  output; this is not a direct observation of the internal tensor of the product.

Result: `CONSUMER_ROUTE_EXECUTED_AND_MATCHED`.
