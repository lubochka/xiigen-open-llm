# A correction to the counter of divergences in `source-snapshot-compare.json`

**What is corrected:** only one number in the summary, the counter of divergences. The row-by-row
data of the comparison themselves, the weights, the training, the panel and any results of the experiment were not
changed and not relaunched.

**What it was:** the file `source-snapshot-compare.json` and the summary carried over from it into
`source-hashes.json` report `differing_count = 5` with `compared_count = 17` and
`same_count = 16`. These numbers contradict each other.

**Why it came out so:** in the launcher the counter was computed by the expression
`($rows | Where-Object { -not $_.same_as_snapshot }).Count`. When the filter
leaves exactly one row, PowerShell returns not an array of one row but
the dictionary of this row itself, and its `.Count` gives the number of the FIELDS of the dictionary, and there are exactly
five of them: `path`, `current_sha256`, `current_git_blob`, `snapshot_git_blob`,
`same_as_snapshot`.

**How it really is:** exactly **one** file of seventeen diverges:
`00.TensorCore/Core/TensorOps.cs`
(in the working tree `1cc7846516a…`, in the snapshot of the design `0f1118185c2…`).
This is visible directly in the array `files` of the same file: exactly one row has
`same_as_snapshot: false`. The other sixteen match the snapshot of the design
`6e58d068db4de36b82afff49fd8a8f98eba8eb9c`.

**What is done:** the original files of the attempt are deliberately NOT rewritten, so that the raw
evidence stays as the run recorded it. The launcher
`Run-Experiment.ps1` is corrected (`@(...)` around the filter), so that a future run
will record the right counter. A new run of the experiment was not performed for the sake of this correction.

**The analysis of the divergence itself** is in the Russian report `report.md`, the section "The limit of
the conclusion and the candidate for a change".
