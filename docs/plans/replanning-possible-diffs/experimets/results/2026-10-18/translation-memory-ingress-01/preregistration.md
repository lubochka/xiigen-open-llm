# Delivery of the parts of a lesson: identical training before and after the correction

18 October 2026. Before the execution and before the changes of the product code.

The permission: "IMPLEMENT THIS CHANGE AND CHECK IT ON THE SAME EXAMPLE", "COMPARE WITH WHAT WAS BEFORE THE CHANGE!", "I am interested in the result of the lessons before the change and after". Requested model: gpt-6-astra, reasoning: ultra; the actual model is not attested by the tools.

We compare two new instances of TranslationMachine in two processes: each gets one packet of the same 8 lessons, then the same 24 tasks of P125. Both versions read one byte-identical corpus with 16 correspondences of parts given in advance. The only product variable is the delivery of the optional phrase_mappings through the existing reader, row and builder into ExecutorOutput. The algorithm of the memory, Flow, verifier and the thresholds are not changed.

A call through reflection of the real private ReadTranslationCorpusRowsAsync and BuildTranslationContinueExample, then the real TrainStructuredBatchAsync and GetOrchestratorAsync().RunAsync. This is a check of the converter, of the training and of the consumer; not a launch of the whole CLI with registry/manifest. Before the change of the source the baseline is executed first. After the change the original state is checked for a canonical equality with the baseline (only the time ExportedAtUtc is excluded). There is no repeated training of one machine.

The material of P125: 8 exact, 3 near, 8 new combinations of familiar parts, 5 edge cases. Source, chosen, 16 mappings, SVO and the order are kept. The transport SourceId=pair_id and the rejected envelope are set by the real builder; they are identical between the arms and differ from P125 SourceId=simulation. The origin of the corpus is simulation. The gold and the scorer are copied without a change; the gold is read only by a separate post-output scorer. cc03 remains a strictly not accepted variant, and not automatically a third indisputable semantic error.

We measure right/all, right/answered, coverage, accepted errors, gained/lost IDs, the states and the number of passed mappings, the time of the packet and of the 24 answers, the RAM of the process/of the observed descendants. The order and JIT give no right to declare an acceleration. Neural updates 0. This is a measurement of a concrete translation unit on the given panel.

A separate compatibility control: the real reader/builder materialize the same 8 rows without the optional field, without additional training; the result must coincide between the versions. The fields null and [] are additionally checked by the same converter after the implementation, if they are represented by separate recorded inputs. They are not new lessons.

Git preflight: fetch origin --prune, exit 0; HEAD=51c853cfa6a7a4ff8621fb4264519cc71dccb38d; HEAD...upstream=0/0; origin/main and origin/codex/dpo-implementation are ancestors of HEAD; unmerged paths are absent. The existing two Markdown edits belong to this order and are kept. The check of the processes dotnet/python/node by the paths of the project did not find running experiments. Commit/push are not performed before an independent review.
