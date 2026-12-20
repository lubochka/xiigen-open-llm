# RMS-COORD-ALLOC-01, an array of coordinates inside real training steps

The subject is the programming language C#; the task is the sign of a subtraction; the mechanism is a one-layer transformer with attachments. The executor is the default model of the session.

**The execution is performed.** Both arms went through, four updates each, the step of the optimiser 404. The first build fell on two compilation errors of the host before the access to the model; its journals are saved in the root of the attempt.

**The validity: for a comparison of the cost it is valid, the training goal is open.** All four updates are performed, the weights are written, the frozen ones did not change, the inputs and the state are the same. But the common start acquired one row of two: it answers "plus" both to "9-4" and to "4-9", not higher than a constant answer.

**The hypothesis is confirmed on the main axis.** The allocations are 9.46% smaller with a result that is the same bit for bit; the time and the processor of B are higher.

## What was changed

The only factor is the computation of the index in an element-by-element multiplication with an extension of the form. The normalisation calls it twice, and in the original code a service array of coordinates is created for each element. Arm B counts the same index by an integer division without an array. The data, the order of the operations, the graph and the optimiser did not change; the branch is chosen once per call.

## What it was checked on

Two training rows ("9-4" → plus, "4-9" → minus) and two examination ones ("8-3", "3-8"). Four updates per arm in the order T1, T2, T1, T2 from the restored common start.

## The state before and after, the price of the training

| What was compared | A before → A after | B before → B after | B−A / limit |
|---|---|---|---|
| The training "9-4": accuracy; error | right; 1.3479 → 1.3276 | right; 1.3479 → 1.3276 | matched |
| The training "4-9": accuracy; error | wrong; 2.4280 → 2.4030 | wrong; 2.4280 → 2.4030 | matched |
| The examination "8-3" / "3-8": right ones | 1 of 2 → 1 of 2 | 1 of 2 → 1 of 2 | no training was done on the examination |
| Online losses of the four steps | 1.146562; 1.209005; 1.142293; 1.203877 | the same values | measured before their own update |
| Trainable weights after | — | matched arm A | the writing of the parameters is confirmed |
| **Bytes allocated over the four steps** | **13 642 856** | **12 352 616** | **−1 290 240 (−9.46%)** |
| Time of the four steps, ms | 78.6 | 91.5 | +12.9 (+16.5%); no causality is established |
| Processor, ms | 78.1 | 93.8 | +15.7 |
| Garbage collections 0/1/2 | 2/1/0 | 2/1/0 | matched |
| Peak of the memory of the process, bytes | 42 233 856 | 42 409 984 | +176 128; the whole process |

The common start is paid for once: 400 updates, the loss 6.6209 → 1.2143, 1.9 seconds, "9-4" is acquired. The budget of an arm: 4 updates, 8 readings, generations zero.

## The gains and the deteriorations

The gain: with weights, losses and answers that are the same bit for bit 1 290 240 bytes of allocations are removed, 9.46% of the price of the four steps.

The deteriorations next to it: the time is greater by 12.9 ms, the processor time by 15.7 ms; one measurement 80 ms long, I do not establish the reason. The peak of the memory is higher by 176 128 bytes. The quality did not grow: "4-9" remained wrong.

## The limits of the conclusion and the candidate

The comparison of the cost is correct: the same inputs and state, all the steps are performed, the factor changed only the mapping of the index. The training goal is not closed: one row of two is acquired, the examination did not shift. The candidate is in `candidate.md`.

The raw files: [A](A/code-sign.json), [B](B/code-sign.json), [the build](build.stdout), [the errors of the build](build.stderr), [the output of A](A/code-sign.stdout), [the errors of A](A/code-sign.stderr), [the output of B](B/code-sign.stdout), [the errors of B](B/code-sign.stderr), [the course](execution.json), [the factor](one-factor.diff), [the sources](source-copy-manifest.json).
