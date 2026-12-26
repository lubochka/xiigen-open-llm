# KH-EXT-01: the candidate: an admission based on suitable pairs before the memory is cleared

In `12.SemanticCompiler/SemanticCompilerFacade.cs`, in `TrainMethodKnn` (lines 179–190), replace the admission `allMethods.Count>=4` with a count of the suitable pairs with the same predicate as inside `MethodKnnPredictor.Train`: neighbouring methods of one `FileId` with consecutive `IndexInFile`. Call `Train` only with four or more such pairs; otherwise do not touch the memory, which `Train` clears as its first operation.

The justification: on a set of four different files the original admission erased the memory and lost 4 of 4 of its own right answers, the admission based on pairs kept 4 of 4; the original admission did not get any new knowledge in the process: its `Train` gave zero pairs.

Deteriorations: a set with one to three suitable pairs will be rejected too, a real loss of knowledge; the check is more expensive by 0.358 ms. One run per arm. The product did not change.
