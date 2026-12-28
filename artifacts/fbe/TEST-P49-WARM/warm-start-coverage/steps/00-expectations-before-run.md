# Expectations written out BEFORE the run — warm start, card 107

Recorded before the first build and before the first run. None of the numbers of past experiments
is re-measured here: 600 preparatory and 60 subsequent updates are the comparison dose
of experiment P49; it is not an input of this work order.

## Live code named before the run

- Training step: `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:71` — `TrainStep(int, int)`.
- The ordinary reader of the result: the same file, line 173, the public `Evaluate`.
- The private `Predict` (line 184) is not exposed: one labelled transition
  gives a hit or a miss; the specific class is not recovered.
- The trained state really used: five private fields of one
  instance: `_embed` (50), `_w1` (51), `_b1` (52), `_w2` (53), `_b2` (54).
- The caller of the training step in the live code that continues ONE memory:
  `35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs`: one instance `warm`
  is created on line 70, learns on the old lesson on line 72, then on the new lesson
  on line 76, and is read on line 77.
- A loader through the chosen interface: ABSENT. The class has exactly three public
  members: the constructor (56), `TrainStep` (71), `Evaluate` (173). No `Save`, no
  `Load`, no `Export`, no `Import`, no access to the state.

## What exactly is expected

- O1. A fresh untrained network misses on at least one old transition with a
  non-conflicting input. Otherwise the retention anchor would be a matter of seed luck, not
  memory, and the check must turn red.
- O2. Preparation on ONE instance, pass after pass, finds the minimal
  number of passes at which the old transition with a non-conflicting input is read
  correctly. Prediction: the number is small, the search limit is 400 passes. The exact
  value is not known in advance and is recorded as measured.
- O3. The chosen new transition is read as a miss BEFORE the dose.
- O4. The minimal dose of the new lesson is searched for in the same way on the same instance:
  limit 20 passes, prediction 1–6 passes. At the dose found, the new transition
  is read as a HIT. Zero training does not close the acceptance.
- O5. The previously correct transition is READ after the dose. Its value is recorded and
  may be either a hit or a miss: the card does not promise full retention,
  and the check does not require the wrong answers to stay unchanged.
- O6. The conflict of the same input with different targets is found separately and exactly on
  inputs 0 and 3: input 0: old target 1 (RETURN) versus new 3 (SAVE); input 3:
  old target 2 (LOAD) versus new 0 (NULL_CHECK). Renaming the labels does not
  correct the conflict.
- O7. The deliberate corruptions must turn red: (a) instead of continuing one memory a
  second fresh instance is created: the memory identity check turns red; (b) the previously
  correct transition is not read after the dose: the retention check turns red;
  (c) the dose limit equals zero, that is, there is no new training: the requirement of
  non-zero training turns red.

## Limits of the claim, written out before the run

- The continuation of one memory is proven by the identity of one instance and by the fact that
  the previous correct answer existed in THIS instance before the dose. A comparison of two
  newly created models is not a continuation of memory and is not done here.
- An improvement on a re-presented input is not called generalisation.
- The transferable state and the loader are owned by card 101, not by this acceptance.
