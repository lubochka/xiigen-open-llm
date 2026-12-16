# Training artifacts stored by the canonical repository

This directory is the repository-owned home for model checkpoints and other
training outputs that must survive between runs.

Human contract:

- nothing under `training-artifacts/` is ignored by Git;
- real model weights and checkpoint manifests are stored below
  `training-artifacts/models/`;
- a run must load the latest compatible checkpoint from disk and continue it
  when such a checkpoint exists;
- starting from scratch is allowed only when no compatible checkpoint exists
  and the reason is recorded in the manifest;
- runtime files that are not safe to version must live outside
  `training-artifacts/`, not in an ignored subdirectory here.

Current production wiring:

- the programming-task orchestration continuation command writes its continued
  checkpoint only under
  `training-artifacts/models/programming-task-orchestration/ilearning-orchestrator/orchestration-v1/<model-version>/checkpoints/<step>/`
  when repository-owned mode is used;
- before that checkpoint directory is created, the command must reopen the
  matching sealed DPO dataset from
  `training-data/dpo/programming-task-orchestration/ilearning-orchestrator/<version>/`;
- in that mode the trained checkpoint bytes are saved as `weights.bin`, so Git
  and Git LFS can carry the reusable model state together with the branch.

This README exists so a fresh clone visibly contains the canonical artifact
home even before the first real model checkpoint is published.
