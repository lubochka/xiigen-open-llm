# What the branch mainV3 contains

`mainV3` is the public copy of the development branch `codex/dpo-implementation`.
It was taken from the commit `1af861a3a02dd08d84706a4c43eeeb0438287e5b`
(tree `19b7d72c01870de69a06d49bf92c6918b6c0c005`). The development history is not published:
the branch starts from the public `main` and replaces its content.

## What was prepared before the publication

- No secret tokens, passwords, private keys or real connection strings. The values that look
  like keys are made-up test values: the tests check that the product hides them.
- No private data: exported chats, screenshots of a desktop, local user names, addresses and
  CV files were taken out.
- All comments in the code are in English.
- All skills, guides and documents in this branch are in English.

## What stays in Russian or Hebrew on purpose

- Messages of the programs, test data and recorded results. They are part of the behaviour
  or of the evidence, not documentation.
- Learning examples in `learning-sets`, `training-data` and `43.LearningLocalWikiData`. The
  project trains translation and other text tasks in several languages, so the examples keep
  their languages.
- Sample words inside comments and documents, always in quotes or backticks.
- Names of some files.

## What is not here yet

| What | Files | Size | Why |
|---|---:|---:|---|
| Checkpoints of the experiments | 2,667 | 74.5 GB (31.9 GB of different content) | Too large for this repository. The list with sizes and SHA-256 is in [left-out-checkpoints.tsv](public-branch/left-out-checkpoints.tsv). |
| Raw work evidence: logs and receipts of the development | 79,540 | 4.0 GB | Not published in the first portion, see the table below. The files that a test or a tool names in its code are included. |
| Documents whose translation is not finished | 1,066 | 118.9 MB | Work plans and journals. They are added when they are in English. |
| Work notes and run records in Russian | 709 | 10.9 MB | The same reason. |
| Old versions of sources with Russian comments | 253 | 20.5 MB | Copies and patches kept as evidence. The current sources are here. |
| Packed and binary records | 50 | 273.3 MB | Their content cannot be checked as text. |
| Local tool data and copies of other people's sources | 72 | 0.3 MB | They do not belong to the project. |

The files of the last five rows are listed one by one in
[left-out-files.tsv](public-branch/left-out-files.tsv).

Raw work evidence by folder:

| Folder | Files | Size |
|---|---:|---:|
| `.kiro/xiigen-slices` | 32,636 | 2.6 GB |
| `qa-results` | 27,253 | 616.7 MB |
| `artifacts/extension-runtime-token-quality-learnability` | 8,065 | 96.2 MB |
| `docs/plans/evidence` | 4,546 | 172.0 MB |
| `artifacts/fbe` | 3,072 | 265.1 MB |
| `experiments-v2/_runners` | 901 | 154.6 MB |
| `artifacts/smart-skills-semantic-quality-completion` | 585 | 10.0 MB |
| `experiments-v2/_audits` | 546 | 12.6 MB |
| `artifacts/host-qa` | 207 | 1.1 MB |
| `artifacts/smart-skills-quality-uplift` | 186 | 1.3 MB |
| `artifacts/subagent-packet-quality` | 107 | 0.6 MB |
| `artifacts/translation-full-material-preparation` | 102 | 7.6 MB |
| other folders | 1,334 | 25.2 MB |

## What this means for a build and for the tests

- The solution needs none of the missing files to compile.
- A part of the tests reads recorded results or checkpoints of earlier experiments. A test
  whose file is in the table above does not pass in this copy.
- Weights in this branch are ordinary files. Git LFS is not needed.
