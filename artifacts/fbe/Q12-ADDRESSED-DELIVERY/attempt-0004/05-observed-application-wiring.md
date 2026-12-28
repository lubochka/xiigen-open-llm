# Observed values of the run: the application point, one ledger for the output and the confirmation

output path: the trained capability flow, assembled twice by the product factory
output ledger and lesson writer: from the product application point, not from the check's composition
the launch and the flow identity are the same for both outputs

identity of the first output: generated-capability-flow-q12-application#delivery-1
identity of the second output: generated-capability-flow-q12-application#delivery-2
the identities of the two outputs differ: yes
note about the run order: the number in the output identity is taken from a counter shared by the whole
process, so the specific numbers depend on how many outputs there already were in this
process; only their difference matters, not the numbers themselves

refusal of a confirmation with an unknown output: ANSWERED_DELIVERY_UNKNOWN_DELIVERY
refusal of a confirmation of an owner without lessons in the store: ADDRESSED_CORRECTION_LESSON_STORE_UNKNOWN_OWNER

recipient of the first output, answer BEFORE the correction: review
recipient of the first output, answer AFTER the correction: review then sign
recipient of the second output, answer BEFORE the correction: archive
recipient of the second output, answer AFTER the correction: archive

chain receipt, owner: U1
chain receipt, selected version: 1.0.0
chain receipt, published version: 1.0.1
trainings of the corrected candidate in this case: 1
trainings for preparing the recipients in this case: 2

The lesson was applied to the recipient of the FIRST output: yes
The recipient of the second output did not change: yes
The ledger property returns the same object on repeated reading: yes
limit of this comparison: it proves only the stability of the property; the functional
proof that the ledger is the only one is the second corruption probe, where a second instance of the
ledger led to the refusal "the output was not remembered"
