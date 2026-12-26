# Custody of files when a trained capability is published

This document describes the protection that is needed when a local trainer creates the files of a new capability: the policy checkpoint, the tokenizer, the manifest and the service metrics.

## Why this is needed

The trainer first writes files into a temporary area and then publishes them as a ready capability. At this moment a path string alone cannot be trusted: between the check and the removal the path can become a symbolic link, a hardlink alias or a foreign file with the same bytes.

Therefore the publication trusts not the name of the file but its physical identity:

- in Windows, the volume identifier and the FileId from a held handle;
- in Linux x64, the pair device/inode from `fstat` of a held descriptor;
- in both systems, the size, the number of links and the SHA-256 of the content.

If any attribute changes, the operation stops fail-closed: the trainer does not accept the file as its own and does not delete a foreign replacement.

## The contract of the trainer

Before the admission to training the trainer checks that the current platform can keep files in safe custody. The refusal happens before the admission, the training, the registry and the creation of folders. The old public error code is kept for the compatibility of reports and tests, but its meaning is now wider: what is required is not Windows as an OS but safe custody of the file identity on the current platform.

The new low-level POSIX operations are gathered in `18.CapabilityTraining/LogicalCapabilityFileCustody.*.cs`. The product code above this layer does not call `open`, `openat`, `unlinkat` or `renameat2` directly. For the old Windows branch of the domain-classifier state the former Win32 error constants are kept, while the Linux/WSL path of the same logic goes through the common custody helper.

## Windows

The Windows behaviour is kept: the file is opened through a handle with the needed rights, the identity is read from `GetFileInformationByHandle` and `GetFileInformationByHandleEx`, and the removal puts a delete disposition on the checked handle.

This matters for the old tests that prove that a byte-identical substitution is not accepted as one's own file.

## Linux / WSL

Linux x64 uses a separate POSIX branch:

- a leaf file is opened with a ban on following a symbolic link;
- the path to the custody folder is walked by descriptors from the trusted root `/`: every segment is opened through `openat(O_DIRECTORY|O_NOFOLLOW|O_CLOEXEC)`, and absent segments are created only through `mkdirat` relative to the parent fd already held;
- existing ancestors do not count as owned artifacts: root-owned/read-only folders and sticky temp folders such as `/tmp` are permitted as held ancestors, but the final custody folder must belong to the current user and must not be writable for group/other;
- a hardlink with more than one link is not accepted as an owned file;
- a temporary manifest is created exclusively;
- the publication of a manifest uses a held descriptor of the parent folder, an advisory lock and a rename without overwriting an existing name;
- the state of the domain-classifier is moved active → backup → active only after the retained file identity is compared; the Linux rename uses `renameat2(RENAME_NOREPLACE)`, therefore a foreign replacement of the destination is not overwritten;
- a service DPO reservation lock of the form `.dpo_step_000001.lock` is accepted into the transient inventory only for the exact expected step and only after the identity is captured again, `flock`, a check of the size and of the number of links;
- if DPO returns a refusal after the final transient files are created, the rollback additionally picks up only the exact expected reservation-lock names of the current steps; a wildcard `*.lock` and a foreign replacement are not deleted;
- the rollback before `unlinkat` opens the leaf anew through the held parent fd and compares the inode with the held descriptor; after `unlinkat` the retained fd must show the same inode and `LinkCount == 0`, otherwise a hardlink race counts as a cleanup failure;
- file sync and directory sync are performed where the file system supports them.

If the needed Linux primitive is unavailable, the result counts as a narrow fail-closed refusal and not as a green publication. The trainer does not ignore `*.lock` by a mask: a foreign lock, a lookalike with another step or a replacement of the expected lock file between the check and the cleanup are kept and stop the publication.

## What the tests check

`Tests/DefaultLogicalCapabilityTrainerTests.cs` contains new checks:

- a symbolic link is not opened as an owned file;
- a hardlink does not pass the proof of a single file identity;
- the rollback does not delete a foreign file if the path was replaced after the capture;
- a manifest is not published through a symlink ancestor and does not go into a new path if an ancestor was replaced after the descriptor proof;
- a hardlink created right before `unlinkat` turns the cleanup into fail-closed and keeps the alias;
- a manifest is saved through a safe publication and does not overwrite an already existing manifest.
- the trainer's own DPO reservation lock in Linux does not count as foreign inventory, but an unexpected lock and a replacement of the expected lock before the cleanup stay fail-closed.

A separate test in `Tests/TeachingRegistryPersistenceTests.cs` checks the contract of publishing a manifest according to the real capability of the platform: it asks `LogicalCapabilityFileCustody.IsCurrentPlatformSupported`, on Windows and Linux x64 proves a successful publication and reading of the inventory, and on unsupported platforms expects the former stable refusal code before a folder is created.

The full goal of the slice is that the family of tests of the capability trainer passes in WSL without switching protections off and without adjusting the expected results to the old Windows-only branch.
