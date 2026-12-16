# Repository-owned DPO creation leases

This hidden directory is still part of the repository contract. It must not be
ignored by Git.

The files created here are stable one-byte lock files. They do not contain DPO
rows and do not contain model weights. They only make two processes agree that
one teacher call creates a missing DPO dataset while other processes wait and
then reopen the sealed dataset from `training-data/dpo/`.

The lock file remains after unlock on purpose. On Linux, deleting it can split
waiters and newcomers across different inodes. After a fresh Git clone, runtime
code safely narrows ordinary clone permissions only for the exact lease chain
and exact lock file; it does not chmod the whole `training-artifacts` tree.

An existing lock must already contain the expected one-byte marker. An empty or
otherwise damaged lock is not repaired in place and is not treated as a new
reservation, because that would hide repository corruption and could ask the
teacher to build DPO rows again.
