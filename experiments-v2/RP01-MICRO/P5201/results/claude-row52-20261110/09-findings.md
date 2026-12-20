# The outcome for the parent architect: the analysis of the fifty-second row of the queue of experiments (identifier Q052)

The experiment "what is created from a correct translation pair" (card P52, the active experiment P52-PRIMARY-01, the subcase "rule tags from the rejected variant against verified tags of the correct side"). The role: a checker of a saved experiment; the binding verdict is the parent's. I launched nothing and edited nothing outside my own directory.

## A short conclusion

The measurement is honest and internally consistent: 238 numbers are recounted from the raw rows and the log of the run, not one wrong one is found; the exit code 9 is not a failure but the firing of the own guards of the program ("nobody reads the address with the tag", "the substitution of the tags does not change the answers"). The hypothesis is confirmed on the axis of the address of the lesson (0 of 2 → 2 of 2 in the first attempt; 1 of 4 → 3 of 4 in the second) and is not confirmed on the axis of the text of the translation (4 of 4 in both arms of both attempts), and the blindness of the axis of the answer is explained by the construction of the product: the exact text memory answers before the address is read. The transfer for the row has already stood in the product since 01.11.2026 (commit 1c6eb412af3). The main gap is a documentary one: there is a second attempt (09.11, code 0) about which neither the index row, nor the card, nor the register of the reconciliation knows.

## What holds firmly

1. A fact of the first attempt: on the code snapshot 703e3c5dd3a the product wrote a lesson at an address with the opposite label of the tense (0 correct of 2), the corrected source gives 2 of 2 with the rest of the package equal byte for byte (the control of the fidelity of the copy), the permutation of the labels returns 0 of 2 and does not touch the answers.
   Evidence: `attempt-0001/metrics.json` sections `address`, `copy_fidelity`, `mutation_sensitivity`; recounted (file `02-numeric-recheck.md`).
2. All the numbers of both attempts agree between the carriers: 233 of 238 comparisons matched to the last digit; the 5 divergences are errors of my checking assumptions, analysed in separate lines.
3. The second carrier of the first attempt exists and is tracked by git: the launch logs (`run-stdout.log`, `run-exitcode.txt` = 9, an empty `run-stderr.log`, `head.txt` with the code snapshot).
4. The receipt matches the register of the reconciliation in size (850), SHA-256 (`4c793e60…`) and the fingerprint of the object (`311a861b…`, counted by arithmetic); the evidence of both attempts did not change after publication (exactly one commit in the history of each file).
5. All 11 references to the code of the first attempt are correct on the snapshot of the run; all 5 references of the second attempt are correct on the live code.
6. The transfer stands in the product: the live builder (lines 112–138) takes the tag only from the verified side; the call `BuildRuleTags(pair.Rejected)` is not in the file.

## Defects

Weight: high means that it changes the conclusion or misleads the reader about the status; medium means that the claim is wider than the evidence or a reference is not reproducible; low means wording, completeness, convenience of checking.

### (a) Defects of the report and of the summary by the executor of the experiment

| No. | Weight | Attempt | Defect | Evidence |
|---|---|---|---|---|
| A1 | medium | first | The references "file:line" are given without a code snapshot; the snapshot is only in `_runners/.../head.txt`. On the branch tip 10 of 11 references do not match (the code was changed on 01.11, 02.11, 09.11) | `03-code-reference-check.md`, the table |
| A2 | medium | first | "The raw state before and after: before.json, after.json, arms.json" is in fact only SHA-256 and counters; there are no bytes of the state and no restoration by a fresh process; the criterion of the card P52-CHECKPOINT-BYTES is not fulfilled | the keys of an arm with the word State: only `StateSha256Before/After`, `StateChanged` |
| A3 | low | first | The heading "An independent exam" for a panel of training rows and their variants with a full stop; there is a reservation, but in another section ("does not prove", item 3) | `before.json` `exam_panel` = `train_pairs.a_side` ± "." |
| A4 | medium | second | The arm "before the correction" is not the historical path of the product: the extracted tags pass through the present canonicalization and reconciliation. The finding "two correct grammatical facts disappeared" is attributed to the source of the tag, whereas in the old product (the evidence of the first attempt) these facts remained in the address next to the contradicting tag. The limit is not named | `attempt-0001/after.json` `address_labels.a[0].StoredSignature` against `attempt-0002/arms.json` the arm "before", row 1; `src/RejectedAnnotationAddressArms.cs` lines 150–155 |
| A5 | low | second | The omission of the permutation of the tags and of the control of the fidelity of the copy is not named; the "negative control" of the second attempt is the determinism of the address, a neutral pair, an empty body, not a permutation | the tests, lines 735–788; the word stems «подмен/перестанов» (substitution/permutation) are not there |
| A6 | low | second | "Build: 0 errors; discovery: the experiment is visible; run: 2 of 2 passed, return code 0" is declared without a saved artefact of the run `dotnet test` (TRX/console); `raw/run-train.stdout.txt` is written by the test itself | `ls attempt-0002/raw` -> one file; I did not launch the run |
| A7 | low | first | The receipt `status.json` has no field about the status of the hypothesis, although the report declares "SUPPORTED_FOR_NAMED_METRIC" on the axis of the address; the index inherited only "exit_code=9; no contrast": the heading of the row reads as a failure | the fields of `status.json`; the index row 252 |
| A8 | low | first | One place of the tokenizer is called now "lines 167–171", now "169–171" (both hit the place on the snapshot) | the report, the sections "The main observation" and "a candidate for a change" |

### (b) Defects of the setup: of the card, the work order, the index (not the fault of the executor of the experiment)

| No. | Weight | Defect | Evidence |
|---|---|---|---|
| B1 | high (documentary) | The index row 252 and the card do not mention the second attempt (09.11, code 0, the hypothesis is confirmed by the address above the limit of a constant answer); the phrase of the row "All attempts/digests: reconciliation 116" has been wrong since 09.11: the register contains one receipt | `grep -c P5201 registry` -> 1; `grep attempt-0002` on the card -> empty |
| B2 | medium | In the block of the active experiment of the card there lives "Status: DESIGNED_NOT_RUN. Host: SHALL_IMPLEMENT" and "it was not launched now", while the block of the acceptance of 30.10 above says "P5201 is done": two live carriers of the status without the mark "historical" | the card, lines 58 and 112 |
| B3 | medium | The setup of the exam: the panel = training rows + variants with a full stop → generalisation is unmeasurable by design; the axis of the answer is blind to the factor by the construction of the product (the exact memory answers before the address), which could be seen from the code before the run; the card admitted NO_CONTRAST but assigned the comparison by the answers as the main one and gave no held-out rows | the card, line 121 (EXAM) and 125; live `ExecutorUnit.Execute` lines 391–399 |
| B4 | low | The semantics of the exit code (0: the guards are silent, 9: they fired, 8: a failure) is recorded neither in the card nor in the index row; "exit_code=9" stands as a bare number | `Program.cs` lines 715, 742, 891 |
| B5 | low | The criteria P52-CHECKPOINT-BYTES and P52-SINGLE-USE-ENTRY were added on 30.10 after the run (they are retroactive); the card says "the paid receipt is preserved" but does not say whether the attempt is accepted by them (by the bytes of the state it is not accepted) | the card, lines 56–108 |
| B6 | low | The budget line "2 native Tokenize readbacks per arm=4; 16 readings in all" is ambiguous; the second attempt had to explain 8 readings as an excess | the card, line 123; `attempt-0002/report.md` "Budget" |

The count: 14 defects in all: high 1, medium 5, low 8; by type: the report 8 (medium 3, low 5), the setup 6 (high 1, medium 2, low 3).

## What is proven and what is not proven (briefly; in full in `05-claim-boundaries.md`)

Proven: the source of the rule tag entirely determines the tense label in the address of a lesson; the old source gave the opposite label; the base tokenizer did not distinguish the tenses of these rows; the full address with the tag is unreachable by a request; all the trained answers come from the exact memory, which is blind to the address; code 9 is the guards and not a failure.

Not proven: an improvement of the translation; the harmlessness of the factor; the harm of the collision of translations in one cell of the neighbours; the saving/restoration of the state with the disk; the identity of the arm "before" of the second attempt with the historical product; the reachability of the address on the live code.

Not measured: generalisation (there are no held-out rows); other directions/families; the neighbour memory without the exact memory in front of it; the cost of the factor; an independent check.

## The proposal on the transfer (in full in `06-transfer-candidate.md`)

The ground of the owner is fulfilled by item (b): an obvious logical error in the saving of correct answers (a lesson was put at an address with the opposite tense). The transfer is ALREADY in the product: commit 1c6eb412af3 of 01.11.2026 plus the reconciliation of the tags 0213a843012 of 09.11; the live code is read. For this row there is nothing more to transfer. The candidates of the second attempt (the tags in the key of the exact memory), the defect of the tokenizer (the past tense by a guess) and the reachability of the address are proposals for separate new rows; they have no measured ground by the rule of the owner.

## The direct answer to question 11

**The row requires an edit of the documents.** A repeated experiment is not needed: both measurements agree, the transfer is in the product, the second attempt has already given the reason for the absence of contrast. The edit is needed in three places: (1) the index row: add the receipt of the second attempt (`attempt-0002/status.json`, code 0, "confirmed on the axis of the address, no contrast by the answers because of the way the reading is built") and explain code 9; (2) the card: mark the block "DESIGNED_NOT_RUN / SHALL_IMPLEMENT" as history and record the second attempt; (3) the next reconciliation of the fingerprints: include the receipt of the second attempt. The row must not be accepted as it is because of the wrong phrase "All attempts/digests: reconciliation 116".

## The proposed verdict (for the personal decision of the parent)

RESULT_RECORDED for the row is kept and is confirmed by two attempts that agree; the status of the hypothesis is "confirmed by the named indicator (the address of the lesson), not confirmed by the text of the translation, the blindness of the axis of the answer is explained by the construction"; the transfer for the row is CLOSED (in the product since 01.11); an edit of the index, the card and the next reconciliation is required; the new candidates are separate rows of the queue, not a repeat of this one.

## My own errors in the course of the work

1. The first printout of the register row fell on the encoding of the console (cp1252); I repeated it with UTF-8.
2. The large recount script embedded into a shell command was not parsed by the shell (quotation marks); I moved the script into a file outside the project (`C:\Users\usr01\AppData\Local\Temp\claude\b44bbae46294784a\8793fc8d-1332-4588-8161-7473318bae55\scratchpad\recheck_p5201.py`) and launched it from the file.
3. The first launch from the file with the switch `-I` fell on the encoding again (the switch ignores the environment variable); I repeated it with `-X utf8`.
4. When searching for the test class I took the first match `grep -rl`: it turned out to be a built library, and I printed the history of a file that was not the right one; I corrected this by naming the source file `.cs`.
5. Two of my checking assumptions were wrong (the number of cells of the neighbour memory against the number of records: 4 times; a tie in the choice of the constant answer: 1 time); they are recorded as my errors and not as defects of the report.
6. In the file of the state before the work I used `git hash-object` without writing: this is a reading, but the work order asked for arithmetic; I added the arithmetic separately (`04-byte-integrity.md`), the result is the same.
7. The limit of 10 minutes of active work is exceeded: I began around 07:31 and finished around 07:53 local time (about 22 minutes).

## The limits of the analysis

- I launched nothing: neither the experiment, nor a build, nor tests; the reachability of the address on the live code and the result of the tests of the transfer are not checked.
- I read the card in full by its headings and selectively by lines 1–145, 403–411, 488–503 and by grep on keywords; lines 145–402 and 455–595 are not read line by line.
- The register of the reconciliation is checked only by the row of this receipt; the common totals of the register were not checked.
- During the work the branch tip moved from `2f710d2b445` to `ab36be271f0` by one commit of somebody else (a shift log, only `SESSION-HANDOVER-2026-11-03.md` is touched); not one of the 21 files fingerprinted in `00-pre-work-state.md` changed: rechecked with `git diff --name-only` and with a repeated `sha256sum`. I launched no git write commands.
- In parallel somebody else's untracked directory `artifacts/fbe/FIX-R21/review-0001/` appeared (files 07:32–07:45): it is not mine, I neither read nor touched it.
