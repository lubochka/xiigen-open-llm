# 24. The old "DPO pair value" measured another training operation

16.10.2026. READ_ONLY_RESEARCH. Read are E29/E29V2, their saved results and the small ProbeNeuralNetwork. There are no launches and no changes of the algorithm. This is a continuation of the search of wrongly interpreted old experiments; the negative E29 is not used as a proof of the uselessness of DPO.

## What was done by the sources

[E29DpoPairValue.cs](../../../35.ExperimentsV2/Experiments/E29DpoPairValue.cs):21–53 extracts the transitions between the predicates of files, chooses a part of the files with a large variety of predicates, then repeats their transitions three times in a frequency table. `chosen` here means a chosen file, and not a preferred answer to a prompt; there is no separate rejected answer, reference policy and DPO log-ratio. BuildBigram94–103 really trains the counters. Evaluate106–114 chooses the most frequent next predicate. It is useful to consider this as an experiment about the weighting of a trainable memory, and not as a finished test of neural DPO.

The saved [E29 of 1 May](../../../35.ExperimentsV2/results/E29-DPO-PAIR-VALUE/results/run-2026-05-01-001.json): 13 train files, 242 validation pairs, 7 chosen files; .3347→.3347. [7 May](../../../35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E29-DPO-PAIR-VALUE/results/run-2026-05-07-001.json) keeps the same accuracy. The repeated number is not counted as an independent confirmation on new sources. There is no conclusion that the frequency memory does not learn at all: two already trained states are compared, and not the state before the training and after.

[E29DpoPairValueV2.cs](../../../35.ExperimentsV2/Experiments/E29DpoPairValueV2.cs):22–66 trains a small network 22→32→22 on the next predicate, three epochs, with the doubling of some steps. `chosenIdx` is the first met position of each predicate type, not an assessment of the quality of an exact pair of answers. [ProbeNeuralNetwork.cs](../../../35.ExperimentsV2/Core/ProbeNeuralNetwork.cs):69–106 uses cross-entropy by the target and changes the dense weights/embedding/biases. This is not LoRA on a frozen language base.

[E29V2 of 1 May](../../../35.ExperimentsV2/results/E29V2-DPO-PAIR-VALUE/results/run-2026-05-01-001.json): trainPreds698, val183, chosenCount20, .2308→.2308; 2091 and 2151 training steps. The negative efficiency_gain means that the additional steps did not increase the chosen accuracy. It does not prove that the weights did not change or that DPO on texts is ineffective. The V2 source in commit `9121869780` coincides with the present one after the removal of the license; the exact executable SHA of the old JSON is not established separately.

## An essential problem of the V2 setup: the neighbourhood is created after the shuffling

Before the training the runner collects one list of all predicates, then passes **separate tokens** to [StratifiedSplit.cs](../../../35.ExperimentsV2/Infrastructure/StratifiedSplit.cs):12–36. The split groups by class, divides and shuffles train/val. Only after this E29V2 trains the pairs `(trainPreds[i], trainPreds[i+1])`; Probe.Evaluate112–120 likewise compares neighbours in the shuffled val.

As a result the task "the next predicate of the original program" is replaced by a neighbourhood in a new permutation. This follows from the order of operations; the saved permutation was not reconstructed here and its exact transitions were not counted. The conclusion is limited to this V2. In the first version of E29 the pairs are extracted inside the original file **before** the file split, therefore the same defect must not be transferred to it.

A real training of the network on such transitions is possible, but the success/failure reflects another task. A comparison with RP01, where the pairs of exact answers have their own context and response masks, requires another setup. A zero gain of the old table does not justify the exclusion of the mechanism from the future domain architecture.

## An additional exact limit of the small network

ProbeNeuralNetwork85–86 first changes W2 and then uses the already changed W2 for dH. Likewise 100–101 changes W1 before computing dEmb. Therefore this is not a simultaneous gradient of all layers by one saved forward state. The direction or the size of the influence on the old results are not measured; a small learning rate may make the difference small. This is not a property of the present RP01 DpoTrainer and not a proof of the wrongness of all results of the Probe.

## Small future checks, separately from each other

1. **The setup of the transitions:** one immutable set of source files; build real neighbouring pairs before a source-disjoint split, keep their origin; compare with the former token-shuffle protocol at the same network/number of steps. An accounting of coincidences by family is needed separately. A change of the score means an influence of the setup, not a proof of the quality of text generation.
2. **Weighting:** after fixing a correct task compare equal weights with weights defined in advance on one set and budget; do not declare a repetition of "varied" predicates automatically a quality of DPO answers. The kNN memory may be researched by a separate consumer with the same contrasts.
3. **Gradient Probe:** on one small fixed input/target compare one operation with saved forward weights for all derivatives and the old order; check the loss/parameter delta, then separately the quality on the same panel. Now neither a numeric check nor training were executed.

This packet excludes a wrong interpretation of a concrete old negative result. It does not establish the sought positive transfer "matrix→kNN" and does not replace a further search for such a donor.
