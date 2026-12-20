# The answer boundary and decoding: which new remarks belong to RP01

Date: 2026-10-16. READ_ONLY_RESEARCH. Core `259c61769c3c`, planning `959e3eb11c95`. A reading of the sources; no repeated generations, numeric proxies or native checks.

## The confirmed boundary of the training

In the present exact DPO the tokens of the answer itself are trained, but not a separate symbol "the answer is finished". [DpoExactPairMaterial.cs](../../../11.DPO/Models/DpoExactPairMaterial.cs), lines 30–46 and 64–78, joins the separately encoded prompt and response. `Tokens :171–176` does not add one more target; `Mask :178–181` limits the mask by the length of the original answer.

In [CodeDocumentationStudentGeneration.cs](../../../14.ContinuousLearning/Training/CodeDocumentationStudentGeneration.cs), lines 61–74, `GenerateDetailed` is called with `verifiedEosToken: null`. This is a conscious agreement with the present manifests in which a real EOS is not declared. [TextGenerator.cs](../../../09.Inference/TextGenerator.cs), lines 213–249, in such a mode finishes the answer by the token budget. Consequently, this DPO stage by itself does not train a special stop signal.

This is an additional facet of the already known EOS topic, **not a new independent cause** that should be added to the number of the other errors. There are no grounds to return the old last BPE merge ID as EOS: an ordinary vocabulary token does not become the boundary of an answer from such a renaming.

## What this does not explain automatically

Theoretically a useful short answer could be spoiled by a continuation until the limit. But the saved C# and ENRU answers analysed in [14](14-data-quality-and-evaluation-alignment.md) did not give a confirmation of such a useful ability. A zero full score by itself proves neither "there was a right prefix" nor "the stop is insignificant".

A cheap **future** design first assesses the already saved full texts by semantic points set in advance and separates a wrong beginning from a harmful continuation. If a new experiment is required, the stop rule is set before looking at the gold and does not use the right answer as a hint. An addition of a trainable EOS requires a separate contract tokenizer/checkpoint; it is not a replacement of the training of meaning and grammar.

## TopK/TopP: a real property of the code, but another branch

[Sampler.cs](../../../09.Inference/Sampler.cs), lines 20–38: at `temperature<=0` argmax is chosen at once. At a positive temperature `topK>0` chooses TopK, and TopP is in `else if`. So the two limits are not combined now. This discrepancy with the expectation of a joint filter requires first establishing the promised contract of the consumer, and not automatically declaring any such API wrong.

In `TopKFilter :42–55` all values not below the k-th threshold are kept, therefore equal logits may leave more than k candidates. This is a source property without a conducted sampling experiment.

[The current configuration of the ordinary C# generation](../../../config/code-documentation/generation-v1.json) sets temperature=0, topK=0, topP=1. The read RP01 exam also used the greedy mode. These conditional sampling questions therefore **do not explain its present negative result**. They remain a separate question for future generation modes and other consumers.

## Skipping an unknown token: the protection of the present path

[BpeTokenizer.Decode](../../../01.Tokenizer/BpeTokenizer.cs), lines 87–91, replaces an unknown ID by an empty set of bytes. In a general call this is able to hide a mismatch of the vocabulary. But `GenerateDetailed` first validates the canonical tokenizer (`TextGenerator :173–190`), and then each obtained ID (`:230–231`). One must not transfer the risk of the non-detailed path to the present checked RP01 consumer without a fact of bypassing these protections.

This does not prove the quality of the decoded language. An allowed vocabulary ID, a correct mask and the absence of an exception are engineering properties; the meaning of the answer is measured separately.

## How the materials of the helpers are taken into account

Compared primarily are the claims DS26-01/02/03 from `26-INDEPENDENT-STOP-TARGET-AND-SAMPLER-2026-10-16.md` and the decoder branch N23-C from `23-INDEPENDENT-AUDIT-SHAPE-DECODER-AND-LEARNING-2026-10-16.md`. Their numeric shadow/proxy and the proposed 256-token launches were not executed. The shape-mismatch cosine is another section, it is not yet checked by this document. The confirmed absence of a stop target is kept as a question of the current contract; the sampler and unknown IDs are separated as conditional risks of other modes.
