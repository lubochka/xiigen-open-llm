# E-SFT-MOMENT-CONTINUITY: the candidate: do not begin the next lesson with a clean optimizer

Export the portable state of AdamW before the session is closed and import it without fail when the next one is opened, at the product boundary of the incremental training (`14.ContinuousLearning`, the creation `IncrementalTrainingSession`), comparing the step number. If the import is refused, stop with an error and do not silently continue on a clean optimizer. The primitives `ExportPortableState`, `FromBytes`, `TryImportPortableState` need no edit.

The justification: the reset makes the NLL of both training rows twice as bad (0.000156 → 0.000312), turns D1 over (+0.020 → −0.042), the sum of the margins −40.4%; the transfer preserves both rows, all four margins grow, the sum +8.5%.

The price: 426 788 bytes and 1.40 ms per boundary.

Not proved: another training rate, lessons that do not compete, a transfer between topologies. The details and the raw data are in `report.md` next to it.
