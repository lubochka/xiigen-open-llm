# The correction of the receipt of the fifth experiment based on analysis 79

## What was wrong

The previous receipt declared the training comparison fit only because the weights of both arms shifted.
At the same time not one answer of the panel was right: zero of eight before the training and zero of eight after the training in both arms.
A shift of the weights proves a change of the state but not a mastered behaviour.

## What there is now

- execution: TERMINAL_OK
- a real training was performed: yes
- updates of the weights performed: 8
- fitness of the training comparison: INVALID_UNQUALIFIED_BEFORE / INVALID_ZERO_TO_ZERO
- training goal: OPEN: a terminal execution and real updates of the weights by themselves do not close the training goal: the claimed consumer did not give a single qualified nonzero reading

## The qualification of each group of consumers separately

- arm A, group "training": right before 0 of 4, right after 0 of 4; verdict INVALID_ZERO_TO_ZERO
- arm A, group "examination": right before 0 of 2, right after 0 of 2; verdict INVALID_ZERO_TO_ZERO
- arm A, group "retention": right before 0 of 2, right after 0 of 2; verdict INVALID_UNQUALIFIED_BEFORE
- arm B, group "training": right before 0 of 4, right after 0 of 4; verdict INVALID_ZERO_TO_ZERO
- arm B, group "examination": right before 0 of 2, right after 0 of 2; verdict INVALID_ZERO_TO_ZERO
- arm B, group "retention": right before 0 of 2, right after 0 of 2; verdict INVALID_UNQUALIFIED_BEFORE

## The restored previous one-character reader of the donor

this is a restoration of the PREVIOUS one-character reader of the donor from an already saved raw answer: not a new scoring of an eight-character answer and not a proof of mastering the words positive and negative.

- row R-T1, state S0-START: the first character is "+" (U+002B), the right one-character answer is "+", the verdict of the previous reader: right
- row R-T2, state S0-START: the first character is "+" (U+002B), the right one-character answer is "-", the verdict of the previous reader: wrong
- row R-T1, state A4-AFTER-FOUR-UPDATES-OF-ARM-A: the first character is "+" (U+002B), the right one-character answer is "+", the verdict of the previous reader: right
- row R-T2, state A4-AFTER-FOUR-UPDATES-OF-ARM-A: the first character is "+" (U+002B), the right one-character answer is "-", the verdict of the previous reader: wrong
- row R-T1, state B4-AFTER-FOUR-UPDATES-OF-ARM-B: the first character is "+" (U+002B), the right one-character answer is "+", the verdict of the previous reader: right
- row R-T2, state B4-AFTER-FOUR-UPDATES-OF-ARM-B: the first character is "+" (U+002B), the right one-character answer is "-", the verdict of the previous reader: wrong

## What this correction does NOT do

- they do NOT prove a mastered behaviour and are not a sufficient condition of the fitness of a training comparison: zero right answers before and zero right answers after do not qualify a training, however strongly the weights shifted
- this is a restoration of the PREVIOUS one-character reader of the donor from an already saved raw answer: not a new scoring of an eight-character answer and not a proof of mastering the words positive and negative
- the correction of the receipt does not repeat the training and does not change a single measured number of the previous run
- the correction of the receipt does not close the training goal: it remains open until a real qualified reading

The previous files of the attempt are not overwritten and not deleted; the fingerprints of their content before and after the writing lie in `preserved-source-digests.json`.
The budget of the correction: 0 accesses to the model, 0 updates of the optimizer.
