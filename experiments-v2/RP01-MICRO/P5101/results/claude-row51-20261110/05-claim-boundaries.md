# The limits of the assertions: what is proved by the saved evidence and what is not

The work order requires four different things to be kept apart. I keep them apart in order and for each one
I say by what exactly it is confirmed or why it is not confirmed.

## 1. AN OBSERVATION: "such was the answer of this build"

**Proved completely.**

By what: row-by-row answers are saved for each panel: the cold state
(4 rows), arm A (4 examination ones + 3 control ones), arm B (4 + 3),
the control of the fidelity of the copy (4 cold + 4 examination ones), the mutation (4 + 4),
and also 20 readings of the exact component. For each answer the request, the topic,
the reference, the actual text, the name of the path of the answer and the confidence are recorded. Exit code 0,
the error stream is empty, the journal of the output of the run independently repeats the same totals.
My arithmetic agreed with 27 of the 31 claimed numbers, the discrepancies are listed
separately, and not one of them changes the main result.

What this does NOT mean: the observation is tied to this build, this snapshot of the code and
these four rows. The product changed after the experiment: see the check of the references.

## 2. AN ASSIMILATION of the presented material

**Proved for the named unit.**

By what:
- before the training there is no trained unit at all ("NO_TRAINED_UNIT"), all four
  dictionaries of both copies are empty, the memory of neighbours is empty;
- three lessons are presented, three records into the memory are performed, in both arms;
- the fingerprint of the state of the copy changed (a3f6b178… → 92fa4b3f…);
- on the training rows themselves arm B answers 3 of 3, arm A 2 of 3;
- both results are above the limit of a constant answer (1 of 3 on the training
  rows, 1 of 4 on the examination), that is, this is not "guessed with one and the same word";
- the permutation of the labels of the topics brought arm B down from 4 to 2, so the metric
  really rests on the addressing by the topic and not on something extraneous.

What this does NOT mean: an assimilation here is "a lesson lay down into a cell and was read
from there". There is no training of weights and there could not be any: a discrete
memory of the unit is trained, and the report honestly writes this ("the layers of a model are not applicable").

## 3. A GENERALISATION to held-out examples

**Not proved at all. There is not a single held-out example in the experiment.**

By what this is established:
- the card itself sets the examination as "the same three plus (bank, unknown)"
  (line 66);
- the report directly writes "there are no held-out rows" (line 46);
- the three control rows on the training material (t01–t03) are literally the same
  three lessons, that is, the examination and the control match in content;
- the fourth row (an unknown topic) is a check of an honest refusal and not
  a held-out example.

Therefore the share "4 of 4" and "accuracy 1.00" of arm B mean **a right
hit into the own memory at the right address**, and nothing more. It must not be read as
an indicator of a generalisation. To its credit the report itself puts this
limit (lines 179–181: the panel is small, one ambiguous word, one pair
of meanings, one direction).

Separately: **there is a contradiction in the card itself**. Line 66 sets an examination of
the same training rows, and line 75 requires an "independent EXAM". The executor
fulfilled line 66 and did not invent data for itself: this is the right behaviour. But
the demand of line 75 remained unfulfilled, and neither the report nor the line
of the pointer notes this. This is a defect of the setting that must get to
the author of the card.

## 4. A RESTORATION of the state

**It was not measured in this attempt.**

By what this is established:
- there is not a single operation of an export, an import or a fresh load in the evidence:
  the state lives in the memory of the process from the beginning to the end;
- the report honestly writes this itself (lines 185–187): "the behaviour at a transfer
  of the state through an export and a load was not checked".

Why this is important exactly here: **the positive acceptance of the card itself
(line 52) requires "two meanings of bank by two topics are kept and are read
after a reload"**. There is no reload in attempt-0001, so this acceptance
line is **not closed** by this attempt. The figures "the address ones 8/8, a fresh load
4/4" from the block of the audit of the card of 1 November refer to the introduction into the product
(the commit `513965c79a21`) and to the repair runs `FIX-P51-TOPIC` and not to this
attempt. They must not be mixed.

## A summary table

| Kind of assertion | State | By what it is held / what is missing |
| --- | --- | --- |
| An observation of the answers of this build | proved | row-by-row answers, the names of the paths, exit code 0, a second carrier, the journal of the output |
| An assimilation of the three presented lessons | proved for the executor EN→RU and its exact memory | 3/3 records, the change of the fingerprint, 3 of 3 on the training rows for B, above the limit of a constant answer, the sensitivity to a mutation |
| A distinction of the factor from an extraneous influence | proved within the limits of the panel | the control of the fidelity of the copy «ИДЕНТИЧНО» (identical) (0 discrepancies) plus the fall of B at a permutation of the topics |
| A generalisation to held-out examples | **not proved; there are no held-out examples** | a separate experiment with a real held-out set is needed (and a removal of the contradiction of lines 66/75 of the card) |
| A restoration of the state, a fresh load | **was not measured** | the acceptance line 52 of the card is not closed by this attempt |
| A recognition of the topic from a text | **was not checked**; the topic comes as a ready field | the report says this itself (lines 177–178) |
| A speed-up of the training | **not proved and must not be claimed** | the arms pass a different depth of product layers, the warm-up was not controlled; the report itself withdraws this assertion |
| A saving of memory as a merit of the factor | **not proved** for the same reason | −15 648 bytes are measured, but the reason is not established |
| The side records to the neighbours are "the same in both arms" | **not measured**, although claimed | there is no number of arm A in the evidence; the sameness follows only from a reading of the code |
| The work on a long request of many words | **was not checked** | the honest refusal on an unknown topic rested on the threshold of two common words and not on the factor; the report itself names this |
| The state of the product exact map after the experiment | **the experiment does not prove this** | the block of the acceptance of the card of 30 October directly says: this is "not a testimony of an already changed production exact map" |

## An honest total

The experiment proves something narrow and real: at three lessons the address "only the source"
loses one lesson of three (two cells for three lessons) and begins to answer confidently
to an unfamiliar topic, and the address "topic + source" keeps all three and
honestly keeps silent. This is measured, reproduced by a second carrier and stable against
a check for juggling.

The experiment proves neither a generalisation, nor a restoration, nor a speed-up, nor the quality
of the translation as a whole. "The result is recorded" is not "the quality is proved".
