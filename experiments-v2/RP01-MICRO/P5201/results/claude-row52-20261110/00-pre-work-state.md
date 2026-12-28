# The state before the work: the analysis of the fifty-second row of the queue of experiments (the identifier Q052)

The date of the analysis: 2026-11-10. The role: the checker of a saved experiment (a sub-agent). I start nothing, I edit nothing outside my own directory.

## The head of the branch and the workspace

- The working directory: `C:\Projects\llm_mvp_core`
- The branch: `codex/dpo-implementation`
- The head of the branch (`git rev-parse HEAD`): `2f710d2b445a79ffc7d51dcd22c1b8956a852496`
- `git status --porcelain` before the beginning: empty (the tree is clean)
- `git worktree list`: exactly one entry, `C:/Projects/llm_mvp_core 2f710d2b445 [codex/dpo-implementation]`

The proof: the commands `git rev-parse HEAD`, `git rev-parse --abbrev-ref HEAD`, `git status --porcelain`, `git worktree list` -> the values above.

## The fingerprints of the files that will be read (before the reading)

The format: path | bytes | lines (`wc -l`) | SHA-256 | identifier of the git object (`git hash-object` without writing) | whether git tracks it.

| File | Bytes | Lines | SHA-256 | blob | in git |
|---|---|---|---|---|---|
| docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md | 1175119 | 946 | cd695c60500637fd3ca87fffb631a0e6d150468ed45176eb4bd0a1e95ef94204 | bda81cb4a91f8178f1210598298347ffdb6a0520 | yes |
| docs/plans/replanning-possible-diffs/experimets/cards/P52-semantic-annotation.md | 141860 | 595 | 59a1bc6e020d97fe37f6447022f1626fc9a45984c9d68eacaa4493a534105f42 | e88bc595c46f79c54bd6fc1d36e9de497e8652c7 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0001/after.json | 4087 | 95 | cffda89d0cbae76e30db612e8b57f7343d40cbf88a635576e857eff21006173c | 0d8f6540db5ae9f7804bec4fc3665e9323fc53d2 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0001/arms.json | 111872 | 1241 | f3c2b736f1a455c91c0326bd4505683ec434f91ff06bf720659e5be0bd81f502 | 77ca1953b1338aecb808d389bcc9ef85ecdc10b8 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0001/before.json | 8938 | 256 | ee1817a6d199611306fe7b679d77191bfea53e1e9265e53460932a3cd953e5b3 | 4366a8a4d04662795db7ec53c6e8835d5203b657 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0001/metrics.json | 14705 | 389 | 5b493d86eebf49a432b7c92d0a68a62ea416ad1c5d0ddf03605a7649d473f428 | c00494d7c78047d2ef6ed476d1f145cf44eb3ecf | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0001/report.md | 29911 | 179 | c63328b4f92e177862bf2a152d2c40b0f7c5475cb8aa9e243e0c6da7f53c6259 | 6f47352ea170fdb850ece2fcbfbfd13daf96d500 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0001/status.json | 850 | 13 | 4c793e60f48bedca70c4665b6d2267f6123e99ea428a4966b09946c10b386846 | 311a861bafd27212380d5122f2ef8525db803497 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0002/after.json | 405 | 13 | 60ddd0afea49f6ff40f15b273e49d2f89e093489d58195a8366d6338d4a31487 | ac5f90d3f28c15112b6ba345f44ca2313a693859 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0002/arms.json | 5011 | 132 | 81fe45386511899888fc1ecf69012bfd115dfa68aab296f18ffc0dde822e2cb3 | 798a367c901b97e2ab1d0f05c56e2b8548d81007 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0002/before.json | 2294 | 57 | 35b34f52766c1f0023b496e322e92c3b47457e83b79104e8cd0b69f77442f053 | b7f3ba7556fdf51080597e49ae52e82fc4b72752 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0002/metrics.json | 1095 | 25 | 7d1f81e49abbc523f1cb4d50d2cdd4751203a11ffbaf0da39b630e0ced1d2889 | 362f5b0f38cd4747003f37235918a4cf42bc67e4 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0002/report.md | 16945 | 154 | 1fe296d868396d969a0f7058be94d52ca1c9d40a33cd8d15eee58a29b5220228 | e125928caf988fc3d9eceac904993372ec5d287c | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0002/status.json | 502 | 11 | 3f34c204c5bc1453e6ac9981f618624f48b1727cd581d6c3b365cf575a654c85 | c828349b189cf9dc4cca0c805b15ad972f3647b9 | yes |
| experiments-v2/RP01-MICRO/P5201/results/attempt-0002/raw/run-train.stdout.txt | 2601 | 14 | 6275aa6cca960e880137a69e13fff9154aeb7b91f0d5921fcf06b556448a2104 | eac0ad4baa2d1770816747adc3eb3759b8b02b0e | yes |
| experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/registry-reconciliation.json | 50579 | 1119 | 1611672256da309c2bf4ef58cb5e704e2d521aaf6526cf0f73784cb33cb0d31d | 82221a8c2b6f59b26341e7a98f8101aa57919925 | yes |
| experiments-v2/RP01-MICRO/P5201/src/RejectedAnnotationAddressArms.cs | 16187 | 238 | 4841586b64116fe87bf3fbc7415374d7c84d480569b26a78b28096395142200e | 9b450ae67bac8e2b94409cf52b6c4d66d7564501 | yes |
| experiments-v2/RP01-MICRO/P5201/Program.cs | 72680 | 1391 | 2b3559b51aff520c96ef5e7fa5b3c6c1b4cf5563238923adeac6b7e347dad16a | b18b8944f2879ea140207705d8bb1e2c708ffdc1 | yes |
| experiments-v2/RP01-MICRO/P5201/Run-Experiment.ps1 | 19429 | 280 | 861a5b0ede227347beeadba42a212ffada851e783a61327739c19e06c2621002 | f1bf71a82ccedda9054a6102254aecd7fb70635c | yes |
| experiments-v2/RP01-MICRO/P5201/Experiment.csproj | 2447 | 41 | 8567b175173382139cb82a45084f7f17989fe954f6718ca80cf19206b945044d | 20c77a37b537240c330ea6e43cec95661d3f6471 | yes |
| experiments-v2/RP01-MICRO/P5201/execution.claim | 336 | 6 | 669ca29a8ffb2f1e62bc72688d508c829811ee7d50f383f6f50d0a26c8030a7c | 288974f133225841be5588dbe630844401899f04 | yes |

The proof: the loop `stat -c %s`, `wc -l`, `sha256sum`, `git hash-object` (without `-w`, writes nothing), `git ls-files --error-unmatch` for each path -> the table above.

The files of the product (the live code) that will be read during the check of the references (question 7) are listed and fingerprinted in the file `03-code-reference-check.md`, because their list is known only after the reading of the report.

## A count of the lines of the card (at the parent's request)

- Method 1: `wc -l` counts the line feed characters -> 595.
- Method 2: `awk 'END{print NR}'` counts the records -> 595.
- The last byte of the file: `0a` (a line feed), so the last line is completed and both measures match.
- Lines with a carriage return (`\r`, CRLF endings): 595 of 595: the file is entirely in Windows endings.

The conclusion: my count matches the count of the parent: 595 lines with a final line feed.
The proof: `wc -l`, `awk END NR`, `tail -c 1 | xxd -p`, `grep -c $'\r'` -> 595 / 595 / 0a / 595.
