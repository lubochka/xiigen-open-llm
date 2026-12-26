# Continuation: what has already been corrected after the six-week audit

**Slice:** core `98c4239e4a0c6f333ad326bfbab478326d0c7202`, planning `54881728696ffb087ac1f0d9b910229124190906`. The history window stays **5 October to 16 November 2026**. This is a continuation of the previous stages; their accepted results are kept.

## The first result of this pass

The two nearest repairs of Q11 have already been done by other product commits. They must not be assigned to the executor again. The closing documents of the former six-week audit are also published: core [9c0df6c6de16](https://github.com/lubochka/llm_mvp_core/commit/9c0df6c6de162958adc9fa6c81a3c934893346ea), planning [54881728696f](https://github.com/lubochka/xiigen-planning/commit/54881728696ffb087ac1f0d9b910229124190906).

| Transfer | What was established from the current source | Saved execution | What not to assign any more |
|---|---|---|---|
| Protection of the server metadata | `FindServerOwnedMetadataKey` rejects an incoming server key before the recipient is called; the flow's own server values are written after the task metadata | `attempt-0004/tests/metadata-ownership-final.trx`: 9 executed, 9 passed, 0 failures | Adding the protection again or changing the order of writing |
| The recipient's own metrics/evidence | `BuildFlowResult` copies the recipient's metrics, writes the container fields on top, passes its `EvidenceIds` | `attempt-0005/tests/recipient-metrics.trx`: 8 executed, 8 passed, 0 failures | Restoring the response fields again or creating a new envelope |
| Publication of the former nine documents | M3 is present in the history of both branches | The remote refs and the commit sequence were read | Re-creating M3 from the pasted journal as lost work |

Code: [LearnedPromptDomainDispatchFlow.cs at the checked slice](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/15.OrchestratorModel/Logical/LearnedPromptDomainDispatchFlow.cs). Addresses of the sections: incoming check 366–379, transfer of the task/server metadata 397–420, result metrics 511–545, evidence 570–577.

Product commits: [f9444f5ccc15](https://github.com/lubochka/llm_mvp_core/commit/f9444f5ccc155245ab21b1cefe513eaa94064c0d) and [98c4239e4a0c](https://github.com/lubochka/llm_mvp_core/commit/98c4239e4a0c6f333ad326bfbab478326d0c7202). The accepted variant of the entry returns a named refusal on the caller's server key; this is a more explicit contract than the silent exclusion proposed earlier. Changing it again to another acceptable implementation is not required.

**The limit of the result:** this is a restoration of the delivery contract. By itself it does not connect Wiki training, HTTP, the common three-topic memory or the correction of the translator. The numbers 9/9 and 8/8 were read from the saved TRX; in this audit they were not run again and are not a measurement of training quality.

## What is checked next

The former plan still holds the source-marker reader of Q60, the current training admission of Wiki, the common composition/restore and the addressed Q12/Q20/P120/P123. The new pass looks for concrete neighbouring gaps: whether the next training changes the state that the ordinary request then reads; whether restoring keeps the needed features and parameters; whether or not the next training batch brings back the old error.

For each confirmed finding the existing path writer → state → reader, the minimal edit and one short distinguishing read will be stated. Accepted experiments are not proven anew. A proposed input must not be passed off as an observed runtime result.

## The limits of coverage and preservation

The previous history inventory includes 1 251 unique commits. From `2227b2c99215` to this slice the GitHub comparison shows 7 additional commits: 4 documentary stages, 2 product corrections, 1 merge. These numbers describe history; they are not equal to the number of trained capabilities.

This file is the first intermediate result of the new pass. The next stages will add to the findings and the current cards. Product code has not been changed by this session for now. New training/native runs: **0**. The available environment does not contain `dotnet`; the source and the saved results allow checking the wiring and honestly limiting the acceptance.
