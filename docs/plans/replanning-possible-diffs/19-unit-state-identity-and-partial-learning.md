# The identity of a Unit and an unfinished training batch

16 October 2026. READ_ONLY_RESEARCH. The read sources are core `0eccbdc3c4efb90adf1d699806cbfa9f5610998d`. The additions of the helpers are planning `9ef3402ffdbd`. Code, dataset, runtime and checkpoints were not changed; the scenarios below were not run.

Inputs: [helper on KNN state/confidence](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/22-INDEPENDENT-KNN-STATE-IDENTITY-AND-CONFIDENCE-2026-10-16.md>), [helper on case/atomicity](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-NEW-UNIT-CASE-IDENTITY-AND-NONATOMIC-TRAINING-2026-10-16.md>). The proposals of these files do not change the current phase and do not set new labels of the origin of the data: the user's `simulation` is used.

## ST-01. The manifest of the generic kNN describes the structure, but not the full learned state

[KnnLogicalUnit.cs](../../../21.AgentInfrastructure/Logical/KnnLogicalUnit.cs):23–35,160–178 contains UnitId/role/domain, the number of examples, the dimension, k, confidence floor, time/allocations and the names of the ingredients. It has no hashes of the tokenizer merges, the values of the indexed vectors and the output map. Two different sets with identical metadata do not have to mean one learned function.

This is an insufficiency **of this manifest for a proof of identity**, and not an already found error of a concrete restore. An external owner can save additional artifacts; its contract must not be replaced by an assumption from one DTO. The separate RP01 full checkpoint has stricter readback checks: [12](12-student-update-to-generation-path.md).

A future small control: with identical logical metadata compare the actual tokenizer/vector/label identities and answers. A change of the state hash with the same manifest shows the boundary of the origin, but not by itself a deterioration of quality. For the restoration checkable state artifacts are needed, and not only a repeated number of rows.

## ST-02. A full input string does not mean a case-sensitive address of the memory

[TranslationTrainedUnits.cs](../../../27.TranslationDomain/TranslationTrainedUnits.cs):85–100,124–147 keeps `_signatureCorrections` in a `OrdinalIgnoreCase` dictionary. `Normalize` compresses whitespace; training writes by the normalized raw text, inference searches by it. The language has no separate field in the key. Two different corrected labels on texts that differ only by case will replace each other.

The causal condition: the domain oracle must really require different corrections. For case-insensitive prose the normalization can be useful. For case-sensitive identifiers and separate language distinctions it can erase the meaning. The example “May/may” without the full context is not a sufficient gold; it is safer to choose an unambiguous subject distinction in advance. The current common builder often substitutes its own source label: then the experiment will check a self-label instead of a correction, see [13](13-domain-context-and-dpo-subunits.md).

A future control: two inputs differing by case with independent correct labels, then the order A→B and B→A. Compare the saved keys, the chosen correction and the answer. The only changed factor is the rule of identity; the language, the Unit and the law are fixed. If the oracle does not distinguish the meanings, the collision does not count as a quality error.

## ST-03. A structured batch can change a part of the memory before an exception

[TranslationMachine.cs](../../../27.TranslationDomain/TranslationMachine.cs):89–145 checks the presence of the batch and the rows, then directly calls each `trainer.TrainOnExample`. There is no common preflight of all JSON or rollback in the shown method. The identity of a finished example is added right after its trainer; the common version/history/hasStructuredTraining are updated after the whole loop.

Therefore the helper scenario “a valid A, then an unparsable B” has a concrete boundary: the memory of A and its identity can already be recorded, but the history of the finished batch is still absent. One should not write that all identities necessarily disappeared: the source shows a record one by one.

**A narrower condition inside one example.** `SemanticTokenizerUnit.TrainOnExample:130–140` first parses chosen, then records `_patternCorrections`, and only after that parses `InputJson`. With a valid chosen and a malformed input an exception can arise **after** the change of the pattern map, but before the signature map and before the addition of the machine identity. This is the direct order of operations, not a performed fault injection.

`ExecutorUnit.TrainOnExample:409–418`, on the contrary, parses input and chosen before the first changes of exact/kNN. An error of exactly these JSON does not create the same partial state of one Executor example. The already finished previous examples of the batch remain a separate question. One Unit must not be generalized to all implementations.

`ExportCheckpoint:260–302` takes the live maps and the current history. `ImportCheckpoint:308–337` has a separate preliminary validation of the structure. Therefore the found possibility of a partial **training batch** does not automatically mean a fault of import or of the transactional DPO owner of RP01. The actual outer caller can have its own rollback; it still has to be traced for the considered run.

**A future small contrast.** On a separate temporary Unit runtime one valid example and one deliberately damaged only in the test object. Separately a failure before the first write and after the first write; a snapshot of memory/history/identities before/after, one subject request. This must not be done on an accepted checkpoint. The choice of the minimal repair (preflight, staged state or an explicit partial receipt) depends on the actual caller/recovery contract. Now no patch is made and the frequency of such errors in historical runs is unknown.

## ST-04. The confidence of the transformer kNN is a transformation of the score, not a measured probability of correctness

[LlmIngredientLogicalUnits.cs](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs):191–208 returns the chosen answer with `Round(Clamp(.50 + fusedScore*.49, 0, .99), 2)` and an empty list of warnings. With ordinary finite non-negative components of fusion this gives at least .50 for any non-empty pool. No check of the subject law takes part in this method itself. The handling of NaN/faulty numerical input is not considered in this conclusion.

The conclusion is limited to the method: this is not a calibrated `P(correct)`. An external arbiter can lawfully reject the answer; its trace and threshold have to be found before speaking about a wrong answer passing to the user. The additional UNKNOWN bonus is analyzed in [15](15-memory-growth-fusion-and-bpe.md).

A future control: an unchanged memory and a small panel in-domain/out-of-domain prepared in advance, correctness and confidence separately, then selective risk with identical coverage. Refusing a larger number of requests must not be passed off as the acquisition of a new ability. This branch is still not tied to the direct RP01 `TextGenerator` as the cause of its result.

## The next search

The three types of memory require different checks: the identity of the learned function, the atomicity of the acceptance of a lesson and the authority of the answer. The search for the actual caller, historical partial failures and positive source-bound results continues; listing the conditions does not close the causal check.
