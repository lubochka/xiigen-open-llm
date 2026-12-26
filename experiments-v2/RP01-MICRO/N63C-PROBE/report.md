# N63C-PROBE: the same collision, but on a really trained "before"

A diagnostic instrument and not an experiment of the queue. The card `N63-CORRECTION-COLLISION`
did not change and was not repeated; its partial result lies separately in
`experiments-v2/RP01-MICRO/N63C/results/`.

## Why it is needed

The card has four updates with a learning rate of 1e-5. At such a volume
there are zero right tokens of the answer in all the states, that is, the "before" is empty for certain, and
under the project owner's rule such a test is not valid. The instrument first makes the "before"
real, and only then applies the same collision DPO→SFT.

## What is done

1. The lawful authority is acquired by a real native
   `TrainSupervisedNextTokenStep` on the **right** text `Abs`: 600 updates,
   the loss 7.759556 → 0.0000280.
2. The state is saved by the native `SaveCheckpoint` (`authority-acquired.bin`).
3. Both arms are restored from **one** acquired state and got one
   real correcting DPO step on T1 each. The step matched to the digit in both
   arms: the loss 0.13489959, the reward margin 2.02036, the accuracy 1: so the starting
   state is really the same.
4. Then each arm got **100** real SFT updates: A with an outdated
   mistaken text equal byte for byte to the rejected side of the DPO; B with the corrected one.

The differences from the card, declared explicitly: the learning rate of the acquiring phase is 1e-4 instead of
1e-5; 600 updates of the acquisition; 100 SFT updates per arm instead of one;
the state `W_auth` is added between the untrained base and the correcting DPO.

## There is a training before the collision

| T1, the preferred text | The untrained base W0 | After the acquisition W_auth |
|---|---|---|
| Right tokens of the answer | 0 of 23 | **22 of 23** |
| chosen NLL | 7,307878 | 1,109919 |
| margin | 0,227969 | 1,106386 |
| Average rank of the right token | 301.35 | 1.65 |

This is a successful training "before". The learning curve: 25 updates: 0 tokens,
50: 1, 75: 4, 100: 7, 125: 13, 150: 17, 175: 20, 225 and further: 22.

## The main measurement: what a matching outdated SFT does

| T1 margin | W_auth | After the correcting DPO | After the SFT of the arm |
|---|---|---|---|
| **A, the outdated mistaken text** | 1.106386 | 1.125295 | **−0.119724** |
| **B, the corrected text** | 1.106386 | 1.125295 | **1.115156** |

| T1, right tokens | W_auth | After DPO | After SFT |
|---|---|---|---|
| A | 22 | 22 | 20 |
| B | 22 | 22 | 21 |

The sign of the preference in arm A **turns over**: the model begins to prefer
the mistaken text. The likelihood of the rejected side grew from −2.233270 to
−0.996080, while in arm B it remained −2.219427. In the process, the correcting DPO worked
identically in both arms. The lawful authority is destroyed exactly by the matching
outdated supervised lesson and not by the order DPO→SFT itself.

The first loss of the SFT confirms the content of the lesson: in arm A 0.944940 (something
opposite is being learned), in arm B 0.0000275 (the text is already known).

## The deteriorations and the limits side by side

| Indicator | W_auth | A after SFT | B after SFT |
|---|---|---|---|
| Q1 margin, a close transfer | 0.110926 | 0.160820 | 0.131369 |
| Q2 margin, a control of another rule | 0.057255 | **−0.215157** | 0.028257 |
| Q1 / Q2 right tokens | 0 / 0 | 0 / 0 | 0 / 0 |
| T1 teacher-forced complete answer | no | no | no |

Along the way arm A turns over the control Q2 as well. The examination rows are not mastered in
any state: 0 right tokens, a generalisation is not claimed. The complete answer is not
reproduced anywhere: the maximum is 22 of 23 tokens. Arm B retrains the same text
that was acquired, therefore its preservation is expected almost trivially;
the measured quantity is the size of the destruction in arm A.

| Price | A | B |
|---|---|---|
| DPO wall, ms | 7574.97 | 3867.09 |
| SFT wall, ms (100 steps) | 49 653.71 | 47 131.92 |
| DPO allocated, bytes | 936 867 616 | 936 771 760 |
| SFT allocated, bytes | 25 259 233 592 | 25 259 197 888 |

The budget: 60 scoring passes, 2 DPO updates, 200 SFT updates of the arms,
600 updates of the acquisition, 0 generations, 0 calls of an external teacher. The total peak
of the process is 1 180 323 840 bytes, the whole run 632.0 s. One process and the order A→B:
the time and the memory are observations with a causality that is not established.

## The conclusion

On a trained "before" the hypothesis of the card is confirmed and measurable: a supervised lesson
whose text matches byte for byte the rejected side of the correction turns over
the lawful preference from +1.125 to −0.120, while the corrected source keeps
it at +1.115. The product code is not changed, `AutonomousTrainer` and the public
`IncrementalTrainer` were not called, the passport of the teacher was not forged, nothing
is accepted into the canonical tree.

The raw data: `results/n63c-probe.json`, the states `results/authority-acquired.bin`,
`results/A_stale_rejected_text/`, `results/B_corrected_text/`. The logs: `build.log`,
`cycle.log`.
