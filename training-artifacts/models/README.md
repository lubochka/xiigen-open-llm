# Repository checkpoints of the models

Here is the canonical place for the real checkpoints of the trained models:

```text
training-artifacts/models/<domain>/<design-pattern>/<model-id>/<version>/checkpoints/<step>/weights.bin
training-artifacts/models/<domain>/<design-pattern>/<model-id>/<version>/checkpoints/<step>/manifest.json
```

The draft files of one launch of the DPO trainer are saved separately from the accepted
models:

```text
training-artifacts/models/<domain>/<design-pattern>/<model-id>/<version>/attempts/<sha256(training-run-id)>/
```

`training-run-id` is kept in the mark of the attempt, and the name of the directory is built from the full
SHA-256 checksum of this string. Such an attempt is not an accepted
version of a model: the loading of an accepted model looks only at checked
finished versions and not at the history of attempts. The mark of the attempt stays a permanent
history of the launch and a protection from a repeated application of the same lesson; it is not
temporary garbage.

`weights.bin` goes through Git LFS by the rule `.gitattributes`; `manifest.json`
stays an ordinary text file. These paths must not be hidden through
`.gitignore`, `.git/info/exclude` or global ignore rules: the history,
an accepted improvement and the manifest must stay visible in the repository.

## The common contract of a continuation

For neural network models the next launch must load the compatible weights and
the full state from the disk from this tree and not begin the training from zero without
an explicit cold start.

## Translation

For Translation the passport of the training DPO set is compared first; after that
separate code opens, checks and publishes the files
of the model. The exact technical points of this path:
`TranslationRepositoryOwnedTrainingRunContextFactory`,
`TranslationDpoTrainEvaluateRunner`, `RepositoryOwnedModelCheckpointLoader` and
`RepositoryOwnedIncrementalTrainingCheckpointPublisher`.

## The orchestration of a programming task

For Orchestration the current command `continue-orchestration-training` for now
works with the state `OrchestrationPlanMachine`: it applies new
repository pairs to the memory of nearest examples and to the weights of the route choice, then
performs the order "write → open → compare → report". A success appears
only if the checkpoint file is written, opened back through
`OrchestrationPlanMachine.LoadCheckpointAsync` and matched the intended state:
the old and the new identifiers of the applied pairs, the K-NN stores, the weights
of the choice of a concrete plan, the lists of accepted training pairs and the saved cycle.

## The boundary of quality

This check is not an independent measurement of the quality of the model and is not
a gradient DPO trainer. A future improvement cycle needs two different
saved versions: a full snapshot before a new pair as the point of a rollback and a full
trial version after the application of the pair as the subject of the evaluation. If a separate
checker confirms an improvement above the error, the new version becomes
the accepted one and stays in the repository. If it became worse, if the result is indistinguishable from
the error or if the writing/the repeated opening broke, the state returns
to the snapshot before the pair without a claim of successful training.
