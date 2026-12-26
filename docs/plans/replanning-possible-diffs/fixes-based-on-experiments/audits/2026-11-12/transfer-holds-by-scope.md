# Why 24 general modes were stopped and what to do for each card

This is an analysis of the 24 rows marked «ПРИОСТАНОВЛЕНО» (SUSPENDED) in the main block of 117. The area of benefit, the reason for the limitation and the concrete return condition are recorded here. These rows do not delay the neighbouring allowed transfer. The source of each comparison is the report of the original experiment at the link. The numbers below are taken from its subject summary in the registry. For a disputed price, reconcile the window, the denominator and the units with the primary report.

CPU growth by itself is acceptable. The time of the whole training, memory and errors in the answers are separate indicators. An insignificant gain is acceptable in the second queue. A new error when the original number is zero is stated as an absolute count. For a change of a general mode with a real price beyond the tolerance, the executor presents a concrete choice. Already assigned repairs, reading of saved results and targeted QA continue.

<a id="hold-mc"></a>
## Q04 · Continuing SFT with the saved optimizer moments

**Benefit.** Answer error (NLL): 0.000311516 → 0.000155598 (−50.05%) and 0.000312368 → 0.000159683 (−48.88%).

**Answers.** Training teacher-forced reading: 33/33 tokens in both variants. Before the second lesson there were 3/4 exam preferences in both arms; after, A 2/4, B 3/4. B kept one preference lost by A: a difference of +25 p.p., not an acquisition of a new full answer. There are 16 generations in total, 4 in each A0/A1/B0/B1; the presence of the phrase "Returns the" equals 0/4 in each state. `NOT_GRADED_BY_CODE_EXECUTOR` is not an evaluation of full correctness. [Reconciliation of the original data](../../evidence/2026-11-04-postq011-executor-context-review.md).

**Price.** Memory peak 838 893 568 → 1 254 211 584 B (+49.51%). On D4 the outcome of B −0.19882 is worse than A −0.15271; both are better than their own start −0.20064, but the D4 preference stays wrong. This is not an evaluation of full free generation. An optimizer file of 426 788 B was added.

Qualify the promised resumption of SFT separately. Compare the restored moments by name and the RNG before the second lesson. The broad mode needs a way to remove the peak of +49.51%. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/MC01/results/attempt-0001/report.md). [Card in the queue](../../01-registry.md#work-fix-mc).

<a id="hold-ks"></a>
## Q17 · The method label describes its own body

**Benefit.** False target categories 2 → 0.

**Answers.** After training A 2/4 → B 4/4 (50% → 100%; +50 p.p.). Target cases 0/2 → 2/2; controls after training 2/2 → 2/2.

**Price.** Allocations 1 112 → 2 136 B (+92.09%).

The original variant for ordinary bodies already exists. For an expression-bodied method check the actual label generator and a control of a nested body. Keep the C# area and measure the volume of allocations on the same labelling. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001/report.md). [Card in the queue](../../01-registry.md#work-fix-ks).

<a id="hold-fsr"></a>
## Q18 · A static field does not get a false null-check label

**Benefit.** False null labels 4 → 1 (−75%).

**Answers.** Right answers 7/11 → 10/11: 63.64% → 90.91% (+27.27 p.p.).

**Price.** Label preparation: 9.88 → 916.02 ms (+9 171.46%); allocations 85 000 → 3 329 632 B (+3 817.21%). CPU 15.6 → 781.3 ms. One error on a feature collision remained.

In the C# labelling generator, distinguish a static field from an access through an instance. Check the false null-check through the real TrainFileActionKnn. The price of full semantic labelling prevents enabling it for all files. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/FSR01/a001/results/report.md). [Card in the queue](../../01-registry.md#work-fix-fsr).

<a id="hold-n63r"></a>
## Q21 · The replay buffer keeps the last lesson of the domain

**Benefit.** Retention of the selected old lesson is noticeably better.

**Answers.** Old A07: trained start 22/49; after A 2/49, B 15/49 (+26.53 p.p. A→B), C 4/49.

**Price.** The new N01 22 → 18 right tokens (−18.18%), N02 28 → 25 (−10.71%), the old A01 2 → 1. Allocations 5 863 987 776 → 12 124 886 728 B (+106.77%); time 12 217.55 → 28 327.05 ms (+131.86%). 800 against 1200 updates.

Compare the eviction policy in one domain with an equal number of updates and one saved start. The control has 800 updates, the variant 1200. The old answer is kept better, the two new ones are learned worse. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/N63R-PROBE/report.md). [Card in the queue](../../01-registry.md#work-fix-n63r).

<a id="hold-pd"></a>
## Q25 · DPO does not compute the empty tail of the sequence

**Benefit.** Allocations 4 455 460 456 → 4 110 381 856 B (−7.75%); time 36 605 → 17 934 ms (−51.01%).

**Answers.** The training answers 33/33 and 69/69 are kept in A and B. Free generation was not measured.

**Price.** Memory peak 1 348 935 680 → 1 714 892 800 B (+27.13%). The final weights are not bitwise equal; NLL is slightly worse.

Check only the valid-length branch after the DPO preparation. Keep the original digest, the mask and the full target. For the general path the peak and the numerical difference of the weights are open. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/PD01/results/attempt-0001/report.md). [Card in the queue](../../01-registry.md#work-fix-pd).

<a id="hold-ts"></a>
## Q26 · A training batch uses one tokenizer snapshot

**Benefit.** Copies 2 → 1; preparation allocations 3 967 792 → 3 496 456 B (−11.88%).

**Answers.** Both training answers 33/33 → 33/33; the final weights of A and B matched. The exam was not measured.

**Price.** Preparation: 255.8833 → 630.7126 ms (+146.48%); CPU 93.75 → 218.75 ms (+133.33%). The process peak 996 028 416 → 1 127 182 336 B (+13.17%). The training itself 40 761.4969 → 28 204.5139 ms (−30.81%): this is a different window, not a preparation speed-up.

Isolate PrepareExecution of one DPO call, reconcile the tokens of both sides and the state. Count preparation, training and the process peak separately. The speed-up of the second window does not explain the price of the first. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/TS01/results/attempt-0001/report.md). [Card in the queue](../../01-registry.md#work-fix-ts).

<a id="hold-igc"></a>
## Q28 · Creating a tensor does not copy the array twice

**Benefit.** The median allocations per update 1 879 191 087.2 → 1 878 565 130.4 B (−0.03331%).

**Answers.** 66/66 training tokens are kept.

**Price.** Peak 1 333 448 704 → 1 451 937 792 B (+8.89%); time 124 313.6508 → 148 449.0313 ms (+19.41%), the ranges overlap; CPU +9.20%.

Check the ownership of the initial gradient and the absence of an alias on the real backward. Removing one copy does not eliminate the noted growth of the peak. The general mode requires qualifying this price. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/LFG01/results-01/report.md). [Card in the queue](../../01-registry.md#work-fix-igc).

<a id="hold-lft"></a>
## Q29 · The immutable Linear matrix is not transposed every time

**Benefit.** Allocations 13 631 888 → 12 124 496 B (−11.06%).

**Answers.** After preparation 2/2 training ones; after the window A and B 2/2. Exam 1/2, no gain is shown.

**Price.** Time 16.4268 → 17.9350 ms (+9.18%). Peak +0.70%; a new cache of 249 856 B.

Limit the lifetime of the cache to the time of SFT with frozen weights. Check the reset on restore and on a weight change. The criterion for the general path is the time of the whole such lesson. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/FTR01/results-01/report.md). [Card in the queue](../../01-registry.md#work-fix-lft).

<a id="hold-agc"></a>
## Q30 · Writing the gradient does not make an extra copy

**Benefit.** Allocations 1 847 691 280 → 1 761 735 608 B (−4.65%); time 15 965.7 → 13 375.3 ms (−16.23%).

**Answers.** 46/46 training tokens and one exact training answer are kept; the exam was not measured.

**Price.** The heap right after the step 422 111 616 → 450 573 384 B (+6.74%); after a full collection +0.00157%. GC 110/10/4 → 114/14/8.

Check the isolation of the first write and the accumulation of the second contribution. Match the heap right after the step against the same window of A. A measurement after a full GC does not remove the regression of the working window. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/AGC1/results/report.md). [Card in the queue](../../01-registry.md#work-fix-agc).

<a id="hold-rpe"></a>
## Q33 · Rotary positions reuse the frequencies

**Benefit.** Constructions 4 → 1; allocations 13 640 016 → 13 623 456 B (−0.1214%).

**Answers.** Training 1/2 → 1/2, exam 1/2 → 1/2; the final state is the same.

**Price.** Time 93.571 → 110.826 ms (+18.44%); a new cache of 1 344 B is retained; CPU 78.1 → 109.4 ms.

Analyse the repeated reading of frequencies in training with the same dim/theta/length/offset. The acceptance must keep the behaviour when the position changes and show the time of a training step. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/RPE01/a001/results/report.md). [Card in the queue](../../01-registry.md#work-fix-rpe).

<a id="hold-nh"></a>
## Q37 · The output projection computes only the needed DPO rows

**Benefit.** Allocations 3 768 492 880 → 3 763 341 608 B (−0.1367%); peak −14.54%.

**Answers.** Both training rows 33/33 → 33/33; the final weights are the same.

**Price.** Time 34 925.9 → 39 406.1 ms (+12.83%); CPU +0.30%.

After the full context, select only the evaluated rows of the projection. Check the scatter of the gradient to the same positions. Qualify the actual DPO duration separately. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/NH01/results/attempt-0001/report.md). [Card in the queue](../../01-registry.md#work-fix-nh).

<a id="hold-rms"></a>
## Q38 · RMSNorm does not allocate an index array for every element

**Benefit.** Allocations 13 642 856 → 12 352 616 B (−9.46%).

**Answers.** Training and exam 1/2 → 1/2 each; the A/B weights matched.

**Price.** Time 78.6 → 91.5 ms (+16.41% on rounded data; raw +16.46%); peak +0.42%, CPU +20%.

Reconcile the broadcast index, forward and backward on the original shape. The allocation gain keeps the ground of the card. For broad application the measurement of training time is open. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/RMS01/a001/results/report.md). [Card in the queue](../../01-registry.md#work-fix-rms).

<a id="hold-br"></a>
## Q39 · BPE chooses a pair by the actually useful merges

**Benefit.** Lambdas: 12 → 9 tokens (−25%); training corpus 24 → 23 (−4.17%).

**Answers.** The text is restored exactly in A and B; the accuracy of the model was not checked.

**Price.** Comment 5 → 9 tokens (+80%); the whole exam panel 20 → 21 (+5%, exactly the threshold).

Distinguish the corpus BPE and the text profiles. Count the lengths of each held-out example, including the comment. The price of +80% on the comment excludes the general mode. The exact +5% over the whole panel does not exceed the threshold. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/BR01/r/0001/report.md). [Card in the queue](../../01-registry.md#work-fix-br).

<a id="hold-ms"></a>
## Q43 · SFT learns from the answer in the assigned mask mode

**Benefit.** D4 margin −0.198821 → −0.195105 (closer to the right direction by 0.003716, but the D4 preference stays wrong; this is not an evaluation of a full free answer). Allocations 1 163 482 488 → 1 162 231 592 B (−0.1075%); two lessons 6 047.2759 → 5 707.6068 ms (−5.62%).

**Answers.** Training answers 33/33 in both arms; exam preferences 3/4 → 3/4.

**Price.** D1 margin 0.02803 → 0.00697 (−75.13%), D2 and D3 worse; the NLL of the first training answer about 0.000156 → 0.000159, of the second 0.000160 → 0.000164. Peak 831 016 960 → 848 408 576 B (+2.09%).

For the selected response-mask, record the identity of the target on restore. Keep the full list of preferences D1–D4. The speed-up of training and the deterioration of the D1 gap belong to different axes. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/MS01/results/attempt-0001/report.md). [Card in the queue](../../01-registry.md#work-fix-ms).

<a id="hold-osr"></a>
## Q57 · Reading the step number does not copy the whole optimizer state

**Benefit.** The median allocations per update 1 879 191 334.4 → 1 878 804 284.8 B (−0.02060%).

**Answers.** 66/66 training tokens are kept; exam and generation were not measured.

**Price.** The median peak 1 280 729 088 → 1 362 112 512 B (+6.35%). CPU +1.65%; the time ranges overlap.

Analyse reading the step number without exporting the moments on the same DPO. Tie the test to the step number, the preservation of the weights and the median peak. For the general mode the measured growth of the peak is an obstacle. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/OPT01/results-01/report.md). [Card in the queue](../../01-registry.md#work-fix-osr).

<a id="hold-bws"></a>
## Q58 · The DPO working array is reused

**Benefit.** The median allocations per update 1 879 189 192.8 → 1 879 024 291.2 B (−0.00878%).

**Answers.** 66/66 training tokens are kept.

**Price.** The median peak 1 378 791 424 → 1 598 201 856 B (+15.91%); a speed-up is not established.

In the limited backward, compare the repeated overwriting of scratch on a row, alias and the former gradients. Before general enabling, the peak regression must be resolved. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/BWS01/results-01/report.md). [Card in the queue](../../01-registry.md#work-fix-bws).

<a id="hold-wk"></a>
## Q59 · A single word and a word pair have different keys

**Benefit.** Time 6.0871 → 4.0095 ms (−34.13%); for one held-out query the confidence 0.271 → 0.462, but the right route is not chosen.

**Answers.** In A and B 0/6 → 3/6; after training 3/6 → 3/6 between the variants (0 p.p.).

**Price.** Allocations 227 648 → 325 280 B (+42.89%); snapshot 9 737 → 10 135 B (+4.09%); heap after +6.73%.

Check the collision between the keys of a single word and of a pair, and the reading of an old snapshot. Test the format label and the migration on a copy of the saved state. For the general format the memory price is open. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/WK01/results/attempt-001/report.ru.md). [Card in the queue](../../01-registry.md#work-fix-wk).

<a id="hold-n60"></a>
## Q60 · The checker does not learn to reject a right answer

**Benefit.** False refusals 1 → 0; training rows 6 → 5.

**Answers.** Overall accuracy 3/4 → 3/4 (75% without change).

**Price.** False acceptances 0 → 1. The relative percentage from zero is not defined; this is a new error, it must not be recorded as 0% of deterioration.

Check exactly the Add of a pair in the translation verifier when chosen coincided with rejected. Keep the independent negative example that started to be wrongly accepted. A general guard is allowed only after this case is protected. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/report.md). [Card in the queue](../../01-registry.md#work-fix-n60).

<a id="hold-va"></a>
## Q61 · The checker extracts the whole requirement from quotes

**Benefit.** Exact learned terms 1/2 → 2/2; false acceptances 2/3 → 0/3 (−66.67 p.p.).

**Answers.** Overall accuracy 6/8 → 6/8 (75% without change).

**Price.** False refusals 0/5 → 2/5 (+40 p.p.); allocations −384 B.

Pin separately an apostrophe inside a term and two real requirements that started to be rejected. Check the decision of the trained verifier on both classes before extending the parser. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/QVA01/results/a01/report.md). [Card in the queue](../../01-registry.md#work-fix-va).

<a id="hold-nku"></a>
## Q62 · The do loop gets the right training label

**Benefit.** False advice to add a loop 3 → 0.

**Answers.** After training 1/4 → 3/4 (+50 p.p.).

**Price.** The loop that is really needed is recognised 1/1 → 0/1 (−100 p.p.).

Check do-while in the training label generator on the target case and on a loop that is really needed. Restoring the control to 1/1 is the condition for the general mode. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/N-KU-01/results-repeat-20261023/report.md). [Card in the queue](../../01-registry.md#work-fix-nku).

<a id="hold-wt"></a>
## Q63 · The Wiki router knows the missing task classes

**Benefit.** Two additional right choices.

**Answers.** After training 2/6 → 4/6 (+33.33 p.p.).

**Price.** The negative control got worse; one refusal; the checkpoint did not pass the production gate.

The acceptance of the extended router includes the actual handover of the query to the trained domain, the return of NotProjectWiki and the reading of an old snapshot. As long as the negative query goes the wrong way, do not replace the former checkpoint. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/WT01/results/report.md). [Card in the queue](../../01-registry.md#work-fix-wt).

<a id="hold-svd"></a>
## R05 · The direction of a relation is kept in the SVD representation

**Benefit.** All three directed relations are distinguished.

**Answers.** 2/5 → 5/5 (+60 p.p.); directed cases 0/3 → 3/3.

**Price.** The retained state 120 000 → 240 000 B (+100%); training allocations 7 577 464 → 7 697 488 B (+1.58%). The time is not qualified because of the warm-up.

The applicability is limited to directed next-token. For this profile show the quality of the directed pairs and the doubling of the retained state. The cosine router did not get a separate proof here. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/SVD01/results/attempt-0001/report.md). [Card in the queue](../../01-registry.md#work-fix-svd).

<a id="hold-mb"></a>
## R09 · The gradient of the mean along the last axis finds its row by direct division

**Benefit.** Allocations 13 642 496 → 12 782 336 B (−6.31%).

**Answers.** The training/exam answers and the A/B state matched.

**Price.** Time 74.021 → 77.774 ms (+5.07%): slightly above the 5% boundary, according to the rounded report.

For the original MB01, restore the same input and reconcile the gradient/fallback. The wall-time difference of +5.07% barely exceeds the threshold and is not rounded down for admission. In a new assigned measurement keep the original values. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/MB01/a001/results/report.md). [Card in the queue](../../01-registry.md#work-fix-mb).

<a id="hold-hnq"></a>
## R14 · The KNN query norm is computed once

**Benefit.** Warm training 100.7398 → 83.0755 ms (−17.53%); CPU 109.375 → 78.125 ms.

**Answers.** New answers in A and B 0/4 → 4/4.

**Price.** The main measurement 3.1809 → 3.9071 ms (+22.83%); allocations +56 B; the nested warm Add is slower.

Check the ordinary index query and the warmed-up training separately on the original order. In both cases keep the identity of the learned answers. The late warm measurement does not justify the general mode. [Source experiment](../../../../../../experiments-v2/RP01-MICRO/HNQ01/results/report.md). [Card in the queue](../../01-registry.md#work-fix-hnq).
