# What came out

- **Delivery of the parts of a lesson:** 11/24 → 19/24. The code is already published separately in `2487d2c`; [the translation memory](translation-memory-ingress-01/report.md) received the correspondences of parts that were lost before.
- **Embedding:** 0/24 → 0/24. [The gradient is restored](embedding-sft8-01/report.md), after 8 lessons 38 400 of its weights changed; the accuracy did not grow.
- **Linear bias:** 0/24 → 0/24. [The backward pass of the bias is corrected](linear-bias-sft8-01/report.md); in C50 the bias is switched off, therefore the live launch checks the absence of a deterioration.
- **DPO:** 0/24 → 0/24. [The corrected derivative of the fractional mask](dpo-mask-live8-01/report.md) really changed the LoRA updates; no correct translations were added.

For the three neural corrections **5 new successful training launches, 40 updates of the optimizer and 120 answers** were executed. The control of the bias is reused, there is no sixth launch. One [independent review](independent-neural-eight-lesson-review/review.md) checked all three corrections: there are no blocking remarks, the user's criterion of the absence of a deterioration is fulfilled. The result of the memory 19/24 and the neural 0/24 belong to different mechanisms.
