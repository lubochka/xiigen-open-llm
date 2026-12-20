# The integrity of the bytes of the evidence

## What was checked

The work order names a known class of a defect: the commit "local bin files" took off the carriage
returns in a multitude of binary pointers, because of which the files became shorter by 1–9
bytes. I checked whether the experiment being analysed is touched by this.

## The current state of the six files

An exact count of the bytes of a carriage return (0x0D) and of a line feed (0x0A):

| file | size, bytes | carriage returns | line feeds | last two bytes |
| --- | ---: | ---: | ---: | --- |
| after.json | 938 | 0 | 39 | `0a 7d` |
| arms.json | 16440 | 0 | 633 | `0a 7d` |
| before.json | 3637 | 0 | 146 | `0a 7d` |
| metrics.json | 7094 | 0 | 220 | `0a 7d` |
| report.md | 22945 | 0 | 210 | `2e 0a` |
| status.json | 161 | 0 | 6 | `0a 7d` |

There is no sign of a byte order mark (BOM) in any file: all four JSON files
begin with `{`, the report with `# `.

## The conclusions about the integrity

1. **There is no truncation.** All four JSON files are parsed by a parser without errors and
   end with a closing curly bracket; the report ends with a full stop and
   a line feed. There is no break of a file in the middle of a word anywhere.
2. **There are no carriage returns in any file**: all six are in the clean format with
   a line feed. This is a normal state for the text evidence of this
   repository and not a sign of spoiling.
3. **This experiment has no binary pointers.** In the directory of the results there are only
   six text files. No pointers of a large storage (files beginning
   with a line of the kind `version https://git-lfs…`) were found under the directory of the experiment.
   This attempt also has no files of a state of its own (saved weights, snapshots of the memory):
   the state was kept in the memory of the process and exported into JSON.
4. **One file of the six is compared with an independent source of "what it was" and matched
   exactly.** The line of the pointer Q051 refers to the register of the comparison
   `experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/registry-reconciliation.json`
   (recorded on 2 November 2026, the base commit of the core `630b2e797aed…`). For
   the receipt of the experiment the size and two fingerprints are saved in it. My comparison:

   | quantity | in the register (2 November) | mine (10 November) | total |
   | --- | --- | --- | --- |
   | size `status.json`, bytes | 161 | 161 | matched |
   | fingerprint SHA-256 | `4a06836182bc…a3a8bd109` | `4a06836182bc…a3a8bd109` | matched |
   | hash of the object of the repository | `ff1536514fd42b6474fbed42b6a085119563bed3` | `ff1536514fd42b6474fbed42b6a085119563bed3` | matched |

   I recounted the hash of the object myself, by arithmetic over the content of the file
   (`sha1("blob " + длина + нулевой байт + байты)`, that is, the length + a zero byte + the bytes), without a single git command.
   Its match means that the file in the working tree is **byte for byte equal to what
   was published**: no taking off of carriage returns happened to this file,
   and after 2 November no one changed it.

5. **For the other five files there is nothing to compare "it was/it became" with, there is no source.**
   The register of the comparison keeps the fingerprint of the receipt only; neither the report, nor the summary, nor
   the journal of the run saved the sizes and fingerprints of the other files (the card
   directly forbade counting fingerprints for the sake of the report, line 139), and the history of the branch
   is forbidden by this work order. Therefore about `after.json`, `arms.json`,
   `before.json`, `metrics.json` and `report.md` the honest answer is
   **there is no source for the comparison "it was/it became"** and not "there is no defect".
   What can be said with a support in the evidence: if the carriage returns had been taken off,
   the files would have lost one byte per line, 39, 633, 146, 220, 210 and 6
   bytes respectively; this is a large loss and not 1–9 bytes, and it could not
   pass unnoticed by the parser only because the format permits it.
   No signs of such a loss (broken pairs, mixed line endings, "glued"
   lines) were found.
6. I restored nothing. It was not required either: a restoration is forbidden
   by the work order, and no occasion for it was discovered.

## The fingerprints after the work

A repeated comparison of the six files was carried out at the end of the analysis and recorded in
`09-findings.md`. Neither a file of the evidence, nor the file of the card, nor the product code
was changed by this analysis.
