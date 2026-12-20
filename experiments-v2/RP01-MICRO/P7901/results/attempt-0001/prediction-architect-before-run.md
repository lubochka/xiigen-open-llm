# Experiment 79: the prediction of the architect BEFORE the run

Recorded by the parent-architect before the work order was issued, by the live code of the mechanism.
It was not passed to the executor.

## What is read in the code

`12.SemanticCompiler/Prediction/GrammarMaskFilter.cs`, 130 lines.

`PredictNext(prev2, prev1)` (lines 36-48): if there is no mask for the context OR it
is empty, a fallback to `_predictor.PredictNext(prev1)`, that is, to a prediction by
frequencies without a mask. Otherwise the kind with the greatest probability by
the same frequency model is chosen from the mask, at equality the smaller number.

`ValidContinuations(prev2, prev1)` (lines 57-62): returns the mask or an EMPTY
set. That is, "the context is unknown" and "the mask is empty" can be distinguished here, but in
`PredictNext` they lead to one and the same fallback.

The passport assigns: the frequency model and the codec from the training set are **the same**
in the two arms, only the tables of the grammar differ, by the sources of the training.

## The main conclusion from which everything else follows

Since the frequency model is common, and the mask influences only through the selection inside
the admissible set, **a divergence of the two arms is possible only on those contexts
(prev2, prev1) that are present in the examination set and are absent from
the training one**. At all other positions the tables match or are both absent, and
the answer is obliged to be identical.

## The prediction

1. **Arm A has more records in the table of the grammar than B.** A is trained on
   the training set plus the open examination one, B only on the training one.
   The difference equals the number of contexts unique to the examination.

2. **Blocked lawful references: A has zero or about zero, B more than
   zero.** The mechanism: if a context occurs in the training set but the lawful
   continuation from the examination did not occur in the training set, the mask of B does not contain this
   continuation and chooses from an incomplete set: the lawful reference
   is blocked. In A it is in the mask, because A saw the examination.

3. **The accuracy on the panel of A is higher than that of B.** And this is **a leak and not an improvement**:
   A guesses more often exactly because it was trained on what is being checked.
   The passport directly forbids considering the gain of A a valid improvement, and the report is obliged
   to say this.

4. **A has more falsely permitted ones than B.** The mask of A is wider by the amount of
   the examination transitions, therefore it permits more, including what
   is not admissible by the training grammar.

5. **At the positions where the context is absent from both, the answers are identical.** Both
   go into one and the same fallback by the common frequency model. This is obliged to be
   visible in the readings as a match of the answers, and this is the main control of the cleanness of
   the setting: if such positions give different answers, then what differs is not
   only the source of the training of the grammar.

6. **The training triples remain admissible in both arms**: the passport requires
   this as a control, and the mechanism ensures it: the training transitions get
   into the mask of both arms.

7. **The size of the table of A is greater, the costs of A are not smaller.** A growth of the table is not
   an improvement.

## What the experiment will not prove

It will not prove that a masking by a grammar is useful in general: it compares two
sources of the training of one and the same mask. It will not prove a generalisation: the reference is the kind of
the next node by the parser, and the positions are taken from the same files. It will not prove
anything about the product: arm A is invalid on purpose. It will not give a right to transfer
the result of A. An independent checker is not involved.

## A risk of the setting named in advance

If all the answers of the two arms match, this will mean that in the examination
set there is not a single context that is absent from the training one. Then the leak simply
did not show itself on this panel: this is a lawful result, and to fit the panel,
the number of positions or the files for the sake of a divergence appearing is FORBIDDEN.
