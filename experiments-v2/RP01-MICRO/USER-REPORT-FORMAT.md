# The format of a report on an experiment for the user: obligatory for all the experiments of RP01-MICRO

The requirement of Luba of 21.10.2026: "Write down exactly such a format into the report on the tests for the user". A sample of the filling is `WT01/results/report-for-user.md`. The file is called `report-for-user.md` and lies in the directory of the results of the experiment next to the technical `report.md`. The technical report by the frame of the card is not cancelled: these are two different files for two different readers.

The rules of the presentation: first the human name and the sense, the internal number only in parentheses after it; abbreviations are to be expanded at the first use; machine labels (COMPLETED, VALID_FOR_NAMED_UNIT) are admissible only after a human explanation; each number with a unit and an area; the deteriorations always next to the gain.

## The sections, in this order

1. **The heading:** `# Опыт «<человеческое название>» (карточка <ID>) <выполнен / не выполнен> — <итог одной фразой>` (# The experiment "<human name>" (card <ID>) <is performed / is not performed> — <the outcome in one phrase>).
2. **What this was.** What was checked, what the reason is at the level of the code, how arm A and arm B differ, what the one factor is and what is left the same.
3. **The divergences worth knowing** (if there are any). Numbering, outdated pointers, conflicts in the documents, honestly and briefly. If there are no divergences, the section is not to be written.
4. **The result.** One table: indicator, arm A, arm B. The rows: the quality, the old positive control, the negative control, separate subject groups, the number of updates of the model.
5. **The gain** in one line and **The deteriorations next to it** in one line. Resource numbers with a reservation about the resolution of the measuring instrument and the noise of one start.
6. **The three statuses separately:** the execution, the validity of the training, the hypothesis, each with a human explanation before the machine label.
7. **What is written to the disk.** The directory of the results, the list of the files, the information about the start (handle, the time of the issue, how many waitings there were), whether the temporary files are deleted.
8. **What the experiment did not prove.** The limits of the conclusion; open regressions are to be called open questions and not noise.
9. **About Git.** Whether I committed or not and why; the state of the files and the branch.
10. **The next one.** The next assigned experiment by its human name (the number in parentheses) and what it waits for.
