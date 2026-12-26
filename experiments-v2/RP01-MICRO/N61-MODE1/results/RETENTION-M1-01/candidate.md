# RETENTION-M1-01: the candidate of the transfer: do not overwrite the input features of a route with the next lesson

The status: a candidate for a decision of Luba. The product code is not changed by this experiment. The ground is `report.md` and the raw data next to it.

## What exactly to correct

The file: `42.ProjectWikiDomain/PromptFlowGroundingModel.cs`, the method `Train`, after the existing checks of the admission.

Now the weights of the features of a route are assigned as a whole: `_weights[pair.FlowRef] = BuildWeights(pair)`. It is proposed: if there already are weights for this route, merge the **input** features by taking the maximum for each token (a comparison of the keys without regard to case), and take all the other fields from the fresh `BuildWeights`, as now. Do not change the index of nearest neighbours, the tokenization, the confidence, the final extraction and the composer of the answer.

## What justifies it

It is measured by a valid A/B on an identical shown skill: after the next lesson of the same route the control answers the retention task with the route of **another** task, LAB-B, and with another task's plan body (right → wrong), and the change keeps the right answer (right → right), at the same time acquiring the new paraphrase and not breaking the competing route and the negative query: 4 of 4 against 3 of 4. The mechanism is confirmed structurally: the number of the input features of the route in the control remained 8 (replaced), in the change it became 12 (merged); the states of the arms before the third lesson are identical according to the semantic hash.

## What to check before the transfer

1. **Contradictory corrections.** The experiment covers two agreed wordings of one plan. If the next lesson **corrects** the previous one, the merging may keep outdated features. A separate experiment with a contradictory pair is needed and, probably, a rule of priority by time or by an explicit correction marker.
2. **The growth of the memory.** The features per route grow with each new paraphrase (here 8 → 12 tokens). On a real volume an estimate of the growth is needed and, possibly, a limit with eviction.
3. **The aggregate hides the loss.** The acceptance must look at the transition of each task and not at the total share: in the control the sum "3 of 4" is the same before and after, although the old skill is lost.
4. **The costs.** The differences in time here are within tens of milliseconds in one process and are dominated by the start-up and the just-in-time compilation; the price has to be measured on a real volume.
