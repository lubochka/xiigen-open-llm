# A candidate for a transfer into the product: a proposal to the parent, not a decision

The decision about a transfer is not taken by the executor. Below is an analysis under the rule
of the owner and a proposal.

## The rule by which I count

A transfer is justified if at least one thing is fulfilled:
(1) a significant gain of more than 5 % on a useful indicator without a significant
deterioration of others (the processor time is an exception);
(2) an explicit logical error of diagnostics, saving or restoration.

## A check against ground (1): a gain of more than 5 %

| Useful indicator | Arm A (the product) | Arm B (the factor) | Change |
| --- | ---: | ---: | --- |
| Right answers of the ordinary consumer on the panel of 4 rows | 2 (50 %) | 4 (100 %) | +50 percentage points, doubled |
| Right on the three training rows | 2 (66.7 %) | 3 (100 %) | +33.3 percentage points |
| False acceptances (answered where a refusal is needed) | 1 | 0 | removed completely |
| Right readings of the exact component of 4 | 2 (50 %) | 4 (100 %) | +50 percentage points |
| Lessons kept of the three presented | 2 | 3 | +1 lesson, the loss is removed |

The threshold of 5 % is exceeded by a large margin on four different indicators.
The limit of a constant answer on this panel is 1 of 4, therefore the result of arm B
is not reached by guessing.

Deteriorations measured alongside: not a single one was found for arm B on this panel.
This does not mean that there are none: the panel is four rows and one ambiguous word.

What does NOT count towards the gain, although the numbers look pleasant: arm B was trained
in 12.7 ms against 60.7 ms and allocated 15 648 bytes less. This must not be attributed
to the factor: the arms pass a different depth of product layers, and arm A
was executed first and carries the warm-up. The report itself withdraws this
assertion, and I confirm it: as "a speed-up" these numbers are counted neither as
a plus nor as a minus.

## A check against ground (2): a logical error of saving

**There is one, and it is explicit.** Three assigned lessons give only two cells: the lesson
(bank, finance, «банк» (a bank)) is silently overwritten by the lesson (bank, river, «берег» (a shore)), because
the address of the cell does not contain the topic. This is not a write failure and not an error of the measuring instrument; this is
a direct consequence of the form of the address, measured by a number (2 different keys after three
performed writes, 1 overwritten key). The second symptom of the same error:
on an unfamiliar topic the product arm gives out a concrete translation with the confidence
0.99 instead of a refusal.

In the end: the grounds (1) and (2) are **both** fulfilled.

## The deciding circumstance: this transfer has already been performed

A check against the live code (in detail in `03-code-reference-check.md`) shows
that items 1–3 of the proposal of the report are **already implemented** in the product:

- the field `_exactTopicSourceMap` with a typed key
  `TranslationExactSourceKey` (line 371 of the file
  `27.TranslationDomain/TranslationTrainedUnits.cs`);
- a lesson is written through the common address builder from the topic and the source (line 603);
- reading at the same address, with the comment "the topic is no longer ignored"
  (lines 391–400);
- the compatibility of the snapshots: the key schema version
  (`ExactSourceKeyVersion`) and a paired map (`TopicSourceMap`) are added to the export, the old list
  keyed by the source is written empty on purpose (lines 710–719), and the import
  restores the memory only from the paired address (lines 748–750).

The card confirms this independently: the block of the audit of 1 November names
the commit `513965c79a21`, addressed 8/8 and fresh load 4/4.

Moreover, the product chose **a stricter** variant than the report proposed:
the report allowed old records to be read "as the topic general", while the live code directly
refuses to rename silently an unrestorable topic and rejects an old
non-empty dictionary keyed by the source.

## What of the proposal of the report remained undone

1. **An observable outcome "no match for the topic" on the exact path.** In the live
   `Execute` on a miss the control silently goes to the path of phrases, then of words,
   then of neighbours; there is no separate visible outcome. In the experiment this outcome existed and
   was observed 1 time of 4 in arm B: it is exactly what distinguishes an honest silence from
   an arbitrary choice. Without it the fallback path is hidden, and the card requires that
   "later fallback paths are logged separately" (line 50).
2. **Protection of the nearest-neighbour path for an unknown topic.** Today an honest
   refusal on an unknown topic rests not on the factor but on the threshold of two common
   meaningful words (the constant `EnRuOrdinaryKnnMinimumSharedSourceTokens`
   = 2, line 351; the check is line 1256). On a long request of many words
   the path of neighbours can give out an arbitrary one of the two learned translations. The experiment
   did not check such a case, and the report itself names this as the fifth item.
3. **A check of the transfer of the state for the new key.** The acceptance line 52
   of the card ("are read after a reload") is not closed by this attempt. Whether it is closed
   by the repair runs `FIX-P51-TOPIC` (in the log directory there are
   `FIX-P51-TOPIC-attempt-0001` of 1 November and `attempt-0002` of 9 November) is
   a separate check, it is not part of this work order, and I did not do it.

## A proposal to the parent

1. Not to draw up "a candidate for a transfer" anew: under the owner's rule the ground
   for a transfer is proved twice (a gain many times greater than 5 % and an explicit error
   of saving), but the transfer itself is already in the product. I propose to record this
   as **a completed transfer whose acceptance is not this attempt's** and to direct the acceptance
   of the live code to the executor that works on the queue of transfers.
2. To leave two product questions open, each as a separate
   bounded slice: an observable outcome "no match for the topic" on the exact
   path and protection of the neighbour path for an unknown topic.
3. As a separate documentary work for the author of the card: to remove the contradiction of lines
   66 and 75 (an examination of training rows against the demand of an independent
   examination) and to record in the report of the experiment the snapshot of the code to which its
   line numbers refer; without a snapshot the references to lines became uncheckable already after
   ten days.
4. I changed neither the product, nor the card, nor the evidence, nor the index and performed
   not a single command of publication.
