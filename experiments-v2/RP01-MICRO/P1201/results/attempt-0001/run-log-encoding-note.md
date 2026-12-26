# The log of the run `run.log`: a loss of Russian letters because of the console encoding

## What exactly is spoiled

In the file `results/attempt-0001/run.log` **1041 characters** are written as a literal
question mark `?` instead of a Russian letter. This is not an error of the display: the bytes of
the letters themselves are not in the file, and they cannot be restored from this file.

Only the Cyrillic letters are spoiled. What survived: the time stamps, all numbers, all
Latin words and codes (`T1`, `T2`, `COMPLETED`, `VALID_FOR_NAMED_UNIT`,
`SUPPORTED_FOR_NAMED_METRIC`, `True`), the path and the line number of the product refusal
`C:\Projects\llm_mvp_core\04.TrainingLoop\Trainer.cs:132`, the text of the refusal itself
`Training learning rate must be finite and positive.`, the guillemets `«»`.
The long dash `—` degenerated into the hyphen `-`. There are 18 lines in the log in total, and all 18
are in place.

## Why it came out this way

The host of the experiment wrote the log with the ordinary `Console.WriteLine`, and the launcher captured
this stream with a redirection (`2>&1 | Tee-Object`). On Windows the output of the console
goes through its code page, and it is not UTF-8 here. The child process `dotnet`
re-encoded the lines into the code page of the console even before PowerShell
saw them: there is no Cyrillic in this page, and every such letter was replaced
by `?`, the long dash was substituted by the nearest hyphen, and `«»` survived because
this page has them. Then PowerShell wrote the already spoiled characters into the file
in UTF-8, therefore the file is formally correct UTF-8, but the letters in it are already lost.

The check of the cause: if the restored text of the log is taken and run through
exactly this conversion (a replacement of `—` by `-`, then an encoding into that code
page with a replacement of unrepresentable characters by `?`), the result is **byte for byte the same
file**: 1941 bytes against 1941 bytes, a full match. This both confirms
the cause and proves that the text of the log is known verbatim.

## Not one measurement is affected

The log is a human transcript of the course of the run. It is not a source of
a single number of the experiment: the host of the experiment wrote every number separately into the machine
files of the readings, and all of them are intact, in UTF-8, with LF line ends.

| What was in the line of the log | Where this number is kept intact |
|---|---|
| 16 matched, 5 diverged | `source-snapshot-compare.json`: `same_count`, `differing_count`, the array `files` (17 rows); the correction to the counter is `source-snapshot-compare-correction.md` |
| the numbers of the characters "+"=43, "-"=45 | the shared start `_shared-learned-starts/h64-rms-row/v1/data.material.json`: `answerTokenId` of both training rows |
| the rates of arms A and B by steps | `before.json`: `schedule.arm_a_rates`, `schedule.arm_b_rates`, `schedule.arm_b_first_step_rate` |
| trainable arrays 4 (896 numbers) | `before.json`: `trainable_keys` (4 names), `trainable_coordinates` = 896 |
| the step counter of the optimizer 400 | `before.json`: `donor_optimizer_step`; also `start_hashes.arm_a/arm_b.optimizer_step` |
| right ones among the lessons 1 of 2, among the exam 1 of 2 | `metrics.json`: `panel.retention_before`, `panel.exam_before`; row by row `panel.before` |
| the product refusal, its file and line 132 | `arms.json`: `arm_a.refusal` (`message`, `type`, `method`, `assembly`, `file`, `line`, `from_product_code`) |
| the state is preserved completely: True | `arms.json`: `arm_a.state_comparison` (all fields) and `guards.arm_a_state_fully_preserved` |
| for every step of arm B: the rate, the loss, 896 of 896 changed | `arms.json`: `arm_b.steps[]` (`AppliedRate`, `Loss`, `ChangedCoordinates`, `TotalCoordinates`); `metrics.json`: `training_losses` |
| the total: updates 0 and 4, the execution, the qualification, the hypothesis | `status.json`: `execution_status`, `learning_validity`, `hypothesis_status`, `counters`, `evidence` |

In the log the numbers were printed rounded to six significant digits; the full precision
lies in `arms.json` and `metrics.json`. Thus the loss touched only
the Russian explanations of the numbers and not the numbers themselves.

## What is done and what is NOT done

- `run.log` itself is left as it is: it is an actual artifact of the run, and
  it must not be replaced with a "repaired" one.
- The lost text is not invented. Next to it lies `run-log-readable.md`: it is
  **a redrawing** of the same log from the literals `Program.cs` and the numbers already saved in
  the readings, with a proof of the match; it is marked as a redrawing
  and not as a raw artifact.
- The root cause is corrected for future attempts: the log is now written by the host
  of the experiment itself with its own file writer in UTF-8 without a byte order mark and with the line
  end LF (`Program.cs`, the field `_journal` and the method `Say`), and the encoding of the output of
  the console is set explicitly and before the launch of the child process (`Program.cs`,
  the beginning of `Main`; `Run-Experiment.ps1`, the beginning of the script). The transcript of the console
  is written as a separate auxiliary file `console-transcript.log` and
  is not a source of numbers.
- The experiment was **not relaunched** for the sake of this repair, not one number, panel,
  fingerprint, metric, status and conclusion of the report was changed.
- A reservation: a build of the corrected host of the experiment was not performed in this turn:
  the command `dotnet build` is forbidden by the permissions in the current environment. The edit
  concerns only the writing of the log of the experiment and does not touch a single measurement;
  checking it with a build is left to the next launch.
