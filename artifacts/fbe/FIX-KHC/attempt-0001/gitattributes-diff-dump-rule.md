# The attribute rule for saved diff dumps: what was done and what proves it

Date: 12 November 2026. Task: three evidence files of a parallel session lie outside the
repository, because the pre-commit whitespace gate gives a nonzero code on them:
in a saved diff dump an empty context line lawfully looks like a line
with one space. Cutting the spaces is forbidden: it would be a forgery of someone else's evidence;
leaving the evidence outside the repository is forbidden too.

Paths: `artifacts/fbe/CODEX-NOV12-RECHECK/attempt-0001/logs/source-drift-targeted.diff`,
`source-post-test.diff`, `source-pre-build.diff`.

## 1. State BEFORE the edit

Instrument: `git diff --no-index --check /dev/null <path>`.

| File | exit code | "trailing whitespace" remarks |
|---|---:|---:|
| `source-drift-targeted.diff` | 3 | 13 |
| `source-post-test.diff` | 3 | 74 |
| `source-pre-build.diff` | 3 | 74 |

The code is nonzero, that is, there really is something to repair. The form of the remark is visible
word for word: `…source-pre-build.diff:7: trailing whitespace.` and below it the line `+ `,
that is, an added line of one space: precisely an empty context line
inside the saved dump.

Attributes of these paths before the edit: `whitespace: unspecified`, `text: unspecified`,
`diff: unspecified`.

## 2. What was added in the FIRST version: REFUTED, read together with sections 7 and 10

**Attention: this whole section describes the first version of the rule, which did not**
**work.** It is kept whole, not cleaned out, because the analysis of the error rests on it;
the current rule and its proof are in sections 7 and 10.

The first version, **cancelled**:

```
/artifacts/fbe/**/*.diff -text diff whitespace=cr-at-eol
```

Two statements of this section are **wrong**, and both are named directly below:

1. "This is an already established pattern… the form was taken one to one": a **false**
   **equivalence**. The pattern from which the form was taken is not an exception from the whitespace
   check (see section 8 and the corrected explanation in the attributes file
   itself).
2. "The attribute value replaces the set of rules for this path entirely": **wrong**
   **according to the documented behaviour and refuted by a measurement**: the value
   ADDS TO the default set. Therefore `cr-at-eol` silenced nothing, and the gate over
   the index gave 163 remarks on the three dumps.

The original text of the first version, kept as it is for the analysis of the error:

> **This is not an invention but a pattern, already established in this file, for machine**
> **evidence.** Next to it, marked in the same way, are result files of checks and readings
> of experiments, for example `/artifacts/fbe/**/*.trx -text diff whitespace=cr-at-eol` and
> `/artifacts/fbe/**/*.json -text diff whitespace=cr-at-eol`. The form of the line was taken
> from them one to one; only the extension was changed.
>
> **What the rule does.** For diff dumps under `artifacts/fbe` it treats
> as a whitespace error **only** a carriage return at the end of a line: the attribute value
> replaces the set of rules for this path entirely, and `cr-at-eol` includes neither
> `blank-at-eol` nor `blank-at-eof`.
>
> **What the rule does NOT do.** It does not switch off the whitespace check for sources. It does not
> make the files binary: line-by-line comparison is kept by the `diff` key.

**Current rule** (section 7, proved by observation in section 10):

```
/artifacts/fbe/**/*.diff -text diff whitespace=-blank-at-eol,-blank-at-eof
```

It switches off **two kinds of the three** of the default set; the third,
`space-before-tab`, a space before a tab, **stays switched on**, and this is
confirmed by a control: the gate caught a file under this same rule with a "space before
tab" line.

## 3. State after the FIRST version: CANCELLED, the current value is in sections 7 and 10

**Attention: the table below shows the value of the cancelled first version, not**
**the current one.** The section is kept whole, not cleaned out, because the analysis
of the error rests on it. The current attribute value of all three dumps is
`-blank-at-eol,-blank-at-eof`; it is given in section 7 and proved by observation
of the real gate in section 10.

Attributes of all three paths (instrument `git check-attr whitespace text diff -- <path>`):

| File | whitespace | text | diff |
|---|---|---|---|
| `source-drift-targeted.diff` | `cr-at-eol` | unset | set |
| `source-post-test.diff` | `cr-at-eol` | unset | set |
| `source-pre-build.diff` | `cr-at-eol` | unset | set |

## 4. What I could not prove by observation IN THE FIRST VERSION: CONCLUSION CANCELLED by section 10

**Attention: this whole section refers to the cancelled first version and to its**
**instrument.** Its conclusion, "the silence of the gate cannot be checked, because staging into the
index is forbidden", is **cancelled**: in section 10 the real gate over the index was run
**by reading** (the dumps were staged by the coordinator, not by me), and route B is proved by observation.
The section is kept whole: it analyses a false control on a result file, and
this analysis stays right and useful.

**Instrument `git diff --no-index --check` after the edit gave the very same numbers: code 3**
**and 13/74/74 remarks.** I did not hide this behind the wording "the rule was
added" and found out the cause.

The cause: **mode `--no-index` does not read path attributes.** The proof is direct:
the path attribute is set (`cr-at-eol`, see section 3), while the number of remarks of the same
instrument did not change by a single one.

Separately I note a trap that I almost fell into myself: at first I took as a
control example an already marked result file of checks; the instrument gave
zero remarks on it, and this looked like proof that the attributes are read.
I checked the content: **that file has zero lines with a trailing space**, that is,
the silence of the instrument was explained by the content, not by the attribute. As a control it is
unfit, and I do not use it.

No spelling of `core.whitespace` gives silence either: I checked
`cr-at-eol`, `-blank-at-eol`, `-trailing-space`, `-blank-at-eol,-blank-at-eof` and
`-blank-at-eol,-space-before-tab,-blank-at-eof`: all five give the same 74
remarks. This agrees with the conclusion: in this mode the path rules are not applied.

**The pre-commit gate, which does read attributes, works over the index, and staging**
**into the index is a write to Git, which is entirely forbidden to me.** Therefore I cannot check the silence of the gate
and **do not pass it off as an observation**. What is proved by observation:
the remarks are exactly `trailing whitespace` on lines of one space, and
the path attribute now declares for them the set of rules `cr-at-eol`, which does not include
`blank-at-eol`. What remains a conclusion and not an observation: that the gate over
the index will go silent on these paths. The coordinator can check this when staging into the
index: for the coordinator the gate runs before a commit anyway.

## 5. Nothing extra is touched

**The bytes of the dumps are not touched**: this is the main check, because what changes is the
check, not the evidence. The fingerprints before and after the edit matched:

| File | `sha256sum` before and after |
|---|---|
| `source-drift-targeted.diff` | `98e25fb13158a4cf12fc7ca10cc5474913e3c91a8e29fa16ee287aafc7c19fb3` |
| `source-post-test.diff` | `ac375b29802a8ad441ecb80d81ffa4c79c0b40835dcb59c0c94598f1501ace02` |
| `source-pre-build.diff` | `86616d4c073a8c582b6a6e3a60bd22d214675549564988e78504060f85d9ec2a` |

**The scope of the rule is checked by counting:** under `/artifacts/fbe/**/*.diff` fall 6
tracked files and 3 untracked ones (those same three dumps). The rule touches no other
extensions: a sample check `git check-attr`:
`12.SemanticCompiler/Prediction/FileActionKnn.cs`,
`Tests/FileActionPreparationLearningTests.cs`, `AGENTS.md`,
`artifacts/fbe/FIX-KHC/attempt-0001/derived-values.md`, `.gitattributes`: all have
`whitespace: unspecified`, that is, the rule did not touch them.

**The gate over the whole working tree against the index:** 0 remarks before the edit and 0
after. I note honestly: this is a weak link, not a strong one: the three dumps are not
tracked, so they do not get into such a comparison at all, and "zero against
zero" says nothing about them. What serves as proof that nothing extra was touched is the
sample check of the attributes and the count of the paths that fall under the rule, not this
comparison.

## 6. Format of the attributes file: the line count of the FIRST VERSION, the current one is in section 11

**Attention: the line count below was taken on the first version and has changed since then**
(the explanation block was extended twice). The current count is in section 11, taken
with an instrument at a named moment. The numbers about carriage returns and trailing spaces
are right both then and now.

Lines: 1258 (first version); carriage returns: 0; lines with a trailing space: 0. The
`.gitattributes` itself is marked inside itself as text with a single-character line feed, and
this marking has not changed.

## 7. Correction: the former attribute value was powerless, refuted by a run of the gate over the index

The former value `whitespace=cr-at-eol` did **not** silence the gate. This was established not
by me: the coordinator staged the three dumps into the index and ran the real gate
`git diff --cached --check` with the default configuration: exit code 2,
163 remarks: thirteen on the targeted drift dump and seventy-five on each of the other
two, of two kinds: "trailing whitespace" and "new blank line at EOF"
(on the last lines 1158 and 1139). A live control in the same launch: the gate caught a file with
one line with a trailing space outside the pattern, that is, the gate is not
blind, and the rule was powerless. In the process `git check-attr` showed exactly
`cr-at-eol`, that is, the attribute was read.

**The cause, documented.** The attribute value `whitespace` **adds to**
the default set of checks and does not replace it: the string value is given in
the same format as the setting `core.whitespace`, where by default
`blank-at-eol`, `space-before-tab` and `blank-at-eof` are switched on, and switching off is written
with a minus before the name. Therefore `cr-at-eol` only ADDED the carriage return
check, while the checks of the trailing space and of the empty line at the end of the file stayed
switched on.

### The chosen value and the link of each switch-off to an observed remark

```
/artifacts/fbe/**/*.diff -text diff whitespace=-blank-at-eol,-blank-at-eof
```

| Kind switched off | Which observed remark it silences |
|---|---|
| `-blank-at-eol` | "trailing whitespace": 161 remarks of 163: dump lines that consist of one space, that is, empty context lines |
| `-blank-at-eof` | "new blank line at EOF": 2 remarks, on the last lines 1158 and 1139 of two dumps |

Nothing else is switched off.

### What the value does NOT switch off, listed

- `space-before-tab`: stays switched on (it is part of the default set);
- `indent-with-non-tab`: stays in its default state (off), and
  the rule does not change it;
- `tab-in-indent`: the same;
- `cr-at-eol`: **deliberately not added**: in a verbatim diff dump a carriage
  return can be lawful content of the checked file, and switching on this
  check would bring back the same blocking, only on a different byte. This is a conscious
  deviation from the form of the neighbouring lines, and it is named here directly;
- the whitespace check for sources and for any other extensions: not affected;
- the files do not become binary: line-by-line comparison is kept by the `diff` key.

### Reading the attributes back

Three dumps, instrument `git check-attr whitespace -- <path>`: all three have
`-blank-at-eol,-blank-at-eof`.

Five paths outside the pattern: `12.SemanticCompiler/Prediction/FileActionKnn.cs`,
`Tests/FileActionPreparationLearningTests.cs`, `AGENTS.md`, `.gitattributes`,
`artifacts/fbe/FIX-KHC/attempt-0001/derived-values.md`: all have `unspecified`.

### The already tracked dumps did not become modified

Six tracked files under the pattern:
`FIX-BRIDGE/attempt-0005/my-comment-edits-only.diff`,
`FIX-BRIDGE/attempt-0005/test-comment-edits.diff`,
`FIX-BRIDGE/attempt-0006/my-comment-edits-only.diff`,
`FIX-IDX/attempt-0003/product-slice.diff`,
`FIX-IDX/attempt-0003/test-file.diff`,
`FIX-RET/attempt-0001/resources/foreign-file-change-00-execution-index.diff`.
`git status --porcelain=v1` over these six paths: **empty**.

### The bytes of the three dumps did not change; the instrument is named directly

The instrument is **`sha256sum`** (SHA-256 of the file bytes), not a Git object fingerprint:
`98e25fb13158a4cf12fc7ca10cc5474913e3c91a8e29fa16ee287aafc7c19fb3`,
`ac375b29802a8ad441ecb80d81ffa4c79c0b40835dcb59c0c94598f1501ace02`,
`86616d4c073a8c582b6a6e3a60bd22d214675549564988e78504060f85d9ec2a`: the same as
before both edits of the rule.

### Format of the attributes file: the line count of the INTERMEDIATE state, the current one is in section 11

**Attention: 1266 is the line count at the moment of the second version**, before the
explanation block was extended with a contrast of two neighbouring patterns. The current
count is in section 11. Carriage returns 0, lines with a trailing space 0: right
both then and now.

## 8. A finding about the pattern for result files and readings of experiments

**Lines of the form `/artifacts/fbe/**/*.trx -text diff whitespace=cr-at-eol` and the same kind of line**
**for readings of experiments are NOT an exception from the whitespace check, and they must not be repeated**
**as an exception.** They do not silence it: the value adds to the default
set, that is, it adds the carriage return check, leaving the trailing space
and the empty line at the end of the file switched on. The silence of the gate on those files
is explained by their content (they have no lines of spaces only), not by the rule.

I did not touch these lines: they are in their place (1092 and 1141), and for their own files
they do no harm. But the next worker, copying them "as a pattern" as an
exception, will get exactly the same powerless edit. I got it, and so did the coordinator,
who ordered the edit following the pattern: a false control on a result file, where
zero remarks were explained by the content, deceived us both.

Additionally: two already tracked dumps under the evidence directory contain two
lines of spaces only each and at the same time lie in the history. So they were published without
this gate, and their presence in the history does not confirm the rule.

## 9. The limit of my claim

**The decisive run of the gate over the index is made by the coordinator, not by me**, because
staging into the index is a write to Git, which is entirely forbidden to me. My claim is
limited to **the resolution of the attribute**: observation proves which value stands
on the three dumps and which paths it does not touch; that the gate will go silent on them is
a consequence of the documented behaviour of the setting, not my observation.

## 10. Route B is proved by OBSERVATION of the real gate, and no write to Git was needed for this

The limit from section 9 is lifted, and lifted honestly: the dumps were already in the index;
**they were staged by the coordinator, not by me**. Therefore the real gate could be run
**by reading**: `git diff --cached --check` compares the index with the head and writes
nothing. I did no staging into the index.

### Instrument and result

The state of the index for the three dumps **at the moment of the reading: 12 November 2026, this launch of the instrument**:
`A` for all three (added to the index).

Later the coordinator cleared the index to publish another slice with a separate commit, so
a repeated run of the same instrument today would give zero for a different reason: it has nothing to compare, since
the subject of the check is no longer in the index; and such a zero is not proof of route B.
This is the same trap that is analysed in section 4 on the result file: there the zero was explained by the content,
here it would be explained by the absence of the subject. The measurements below are right for their moment of reading and need no
redoing; they can be reproduced only by putting the same three paths back into the index. The current state (the dumps
are not tracked, the attributes file has a change only in the working tree) is named here according to
the coordinator's message, not measured by me: Git was entirely forbidden in this edit.

Instrument: `git diff --cached --check -- <three paths>`, default configuration.

| What was measured | Value |
|---|---:|
| exit code | **0** |
| "trailing whitespace" remarks | **0** |
| "new blank line at EOF" remarks | **0** |
| total output lines | **0** |

That is, **route B works: the gate is silent on the three dumps**, with line-by-line
comparison switched on and without turning the dump into a binary file.

### A live control in the same launch: the gate is not blind

In the same call of the instrument over the whole index the exit code was 2 and exactly two
remarks were found, both on the coordinator's control surface
`.ws-gate-control.txt:1: trailing whitespace.` and
`.ws-gate-control.txt:2: new blank line at EOF.`

This is stronger than a simple "it is silent": one and the same instrument in one launch **is silent on**
**the paths under the rule and catches a path outside the rule**, and it catches exactly the two kinds of
remarks that my value switches off. The attribute of the control surface is
`whitespace: unspecified`, that is, the rule did not touch it.

By the moment of the next check the control surface had already been removed both from the index and from
the tree, and the gate over the whole index gives 0 remarks: that is, the coordinator removed it in
the same turn, as promised.

### Justification of the choice of route

**B is chosen.** The arguments, in order of weight:

1. **It is proved by observation** of the real gate over the index, not derived from
   documentation: exit code 0 with a live control that catches the same two kinds.
2. **Negative forms in the attribute value really are parsed**: this is
   exactly what the run proved: the value `-blank-at-eol,-blank-at-eof`
   removed exactly these two checks from the default set. The documented
   behaviour ("the value is given in the format of the setting `core.whitespace`, where"
   "switching off is written with a minus before the name, and the default set includes"
   "`blank-at-eol`, `space-before-tab`, `blank-at-eof`") was confirmed
   by a measurement.
3. **The evidence dump stays readable by line-by-line comparison**: the `diff` key
   is kept. Route A (`-text -diff`) makes the file binary for comparison, and
   then it is impossible to see what exactly changed in the saved diff.
4. **Exactly two kinds are switched off**, both observed; `space-before-tab` stays
   switched on, and the carriage return check is deliberately not added.

**Route A remains a working fallback.** Its proof is the behaviour of the logs
of runs and observations: for them the rule `-text -diff`, `git check-attr` gives
`diff: unset`, the whitespace gate does not examine a file with line-by-line comparison switched off
at all, and therefore the carriage returns in 39 raw logs are harmless under the
already existing rule. This also closes my earlier open question: the bytes of the
raw captures stay as they are; normalization is not needed and would be a corruption of the evidence.
But since B is measured and works, there is no need to fall back to A.

## 11. The CURRENT state: the only place from which to take the current values

Taken with an instrument now, not taken from memory or from earlier sections. Moment
of the reading: 12 November 2026, 20:45.

| Quantity | Value | Instrument |
|---|---|---|
| rule line | `/artifacts/fbe/**/*.diff -text diff whitespace=-blank-at-eol,-blank-at-eof` | `grep -n` over the attributes file |
| line number of the rule | 1283 | `grep -n` |
| attribute of the three dumps | `-blank-at-eol,-blank-at-eof` | `git check-attr whitespace -- <path>` |
| lines in the attributes file | **1283** | `wc -l` |
| carriage returns in the attributes file | 0 | `od -An -tx1 -v … \| grep -c '^0d$'` |
| lines with a trailing space | 0 | `grep -c '[[:blank:]]$'` |

**The former line counts in sections 6 and 7 are marked with their version and are not**
**current.** The former attribute values in sections 2, 3 and 4 are marked as cancelled
with an indication of where the current one lies. This was done because one and the same kind
of superseded material was marked in one place and not marked in two others, and
a reader stumbles precisely on the unmarked ones.

**Why the number was taken with an instrument before writing.** In the previous round I wrote down
the "before the transfer" fingerprints with the head instrument and got the "after" values, because
the head had managed to move. The rule from that case: before writing a machine
value, take it with an instrument, not from memory or from an earlier section.

## 12. An observation of the checker that was not stated directly in this evidence

**The rule touches not only the three new dumps: six already tracked dumps under the**
**evidence directory also get the new attribute value.** This is within the declared
scope of the rule (pattern `/artifacts/fbe/**/*.diff`), and I did not hide it (the count
of the paths that fall under the rule is given in section 5), but it was not said directly, and
the reader must know.

Listed:

- `artifacts/fbe/FIX-BRIDGE/attempt-0005/my-comment-edits-only.diff`
- `artifacts/fbe/FIX-BRIDGE/attempt-0005/test-comment-edits.diff`
- `artifacts/fbe/FIX-BRIDGE/attempt-0006/my-comment-edits-only.diff`
- `artifacts/fbe/FIX-IDX/attempt-0003/product-slice.diff`
- `artifacts/fbe/FIX-IDX/attempt-0003/test-file.diff`
- `artifacts/fbe/FIX-RET/attempt-0001/resources/foreign-file-change-00-execution-index.diff`

There is one consequence for them, and it is harmless: at a future staging into the index the whitespace gate
will not pick on their lines of spaces only, and such lines
exist in three of the six. Their content does not change: the status check over these six
paths is empty, that is, they did not become modified.

## 13. My error in this same edit, named at once

I first wrote sections 11 and 12 through a substitution with unescaped
backquotes, and the shell executed them as commands: the rule pattern and the
listing of the six paths disappeared, and instead of the status check its whole
output got into the text. I caught it by rereading the file right after the write, cut out the damaged section
and rewrote it with a safe substitution.

The class of the error is the same as with the fingerprints and the slices in the previous round: **a value**
**that got into the evidence through a different instrument than the declared one.** The rule for myself is the same:
after writing evidence, reread it with my own eyes instead of trusting the message about the success
of the write.
