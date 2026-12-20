# WIKI-MARGIN-01, a candidate of a transfer: to update a lesson by the margin and not by an "already right" answer

The status: a candidate for a decision of Luba. The product code is not changed by this experiment. The measured grounds are `report.md` and the raw data next to it.

## What exactly to correct

The file: `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs`, the method `Train` (in the pinned copy lines 65–79): the criterion of the update and the choice of the competing class.

Now: the predicted class is computed, and if it matched the expected one, the lesson is skipped entirely.

It is proposed: to compute the scores of all the classes, to take the best score **among all the classes except the expected one**; if `балл(ожидаемый) − лучший конкурирующий балл` (the score of the expected class − the best competing score) is less than the threshold 0.10, to perform the very same existing update: `+0,14·признак` (+0.14·feature) to the expected class, `−0,14·признак` (−0.14·feature) to the competing one, the shifts ±0.14. If the margin is not less than 0.10, the lesson is skipped, as now.

Important details of the edit: when the maximum is already with the expected class, the competitor is the second by the score, therefore the plus and the minus do not fall on one class and do not cancel each other; when the maximum is wrong, the competitor matches this wrong maximum. At equal scores the first admissible maximal index is kept. The method `DecideOrDefer`, the threshold of the inference, the sign of being trained, the list of the labels and their order, the number of epochs and the rate of the training do not change.

The forbidden substitutions of this edit: a fictitious sign of being trained, a weakening of the check of the trained signal, a switching off of the margin at the inference, an attachment of a successful gate of the publication.

## What this is grounded on

The present criterion does not train the model a single time from a zero start: 0 updates over 36 presentations, the state remains zero (features 0, non-zero parameters 0), all four examination rows get a refusal with zero confidence. The reason is a mechanical one: on a zero model all the scores are equal, the first maximum is the label with the index 0 (`ProjectWikiRequestRouterTraining`), and for a lesson of this same class the condition "predicted = expected" is fulfilled at once.

With the edit: 1 real update, the state changed (features 15, parameters 240, the snapshot 4 474 bytes), the target group "training of the router" 2 right of 2 with a margin of 0.23–0.24.

The price: parameters 15 → 240, the snapshot of the state 1 256 → 4 474 bytes, the allocations for the training transition +3 072 bytes, the peak of the process +20 480 bytes. The time of the arms is incomparable (A made no updates), no gain in speed is declared.

## What must be decided and checked **before** a transfer

1. **A regression of outside domains, a blocking one for an integration.** The requests "a translation of a greeting" and "the planning of a trip" went from a safe refusal to a confident wrong choice in favour of the training of the router. On this slice these are 2 rows of 2. A separate experiment with a training set balanced by classes is needed: a one-class set by itself inclines any classifier that has been trained to the only class, therefore the present regression is expected and is not separated from the effect of the set.
2. **The quality on mixed classes.** The threshold 0.10 is set in advance and was not selected on the examination. For a mixed set separate measurements are needed: other first labels, examples with a small but non-zero margin, and a check that the edit does not begin to overtrain the classes that are already confidently right.
3. **The cost in a real volume.** Here one update worked, after which the margin exceeded the threshold and the other 35 presentations were skipped. On a large set the share of updates will be another; the cost must be measured before a transfer.
4. **The consumer and the gate.** The downstream gate and the consumer are agreed by the ordinary process after a confirmation of the quality. The common product router did not take part in this experiment.

## The limits

The experiment measured one pair of starts: two lessons of one class and four examination rows of close English wordings. It did not measure a generalisation to other wordings and languages, mixed sets, neural training, preferences, publication, a restoration of the state and a stability in time. The source calls the model an "averaged token perceptron", but this experiment did not add an averaging of the weights and did not rename the known questions of the model into a new hypothesis. The permission of the publication is switched off in both arms; a transfer into the product remains a decision of Luba.
