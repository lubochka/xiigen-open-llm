# My defects in this work and the rules that follow from them

Date: 12 November 2026. Work: a single parse for the feature and the label of a lesson
(work identifier FIX-KHC).

## Defect 1. The filter was built from the name of the FILE, not from the name of the class

**What happened.** I composed the run filter like this:
`FullyQualifiedName=LlmFromScratch.Tests.ExperimentsV2Tests.<case>`, taking the class
name from the file name `Tests/ExperimentsV2Tests.cs`. The class inside this file
is named differently: `E13E14Tests`. Therefore the filter did not select seven of the eleven existing
checks, and the run silently executed only four.

**What proves it.** Discovery listed all twelve full names, and seven of
them stand under `LlmFromScratch.Tests.E13E14Tests.*`. The result file of the same
run showed "Passed: 4", not 12.

**The class of the error, word for word:** the name of a file is not the name of its classes; a filter
is built along the chain file → class → cases, and every link is read, not
guessed.

**A rule, not a case.** TWO correspondences must be reconciled, not one:
1. discovery against the declared number: by listing the full names;
2. **the run against discovery**: the number of executed cases must equal
   the number of selected names.
My first correspondence held (twelve names were listed), while the second
was broken (five were executed), and it is precisely the second that I did not check. Five does not equal
twelve, and coverage is proved by listing both correspondences.

## Defect 2. Two declarations of expectation did not come true, both named by me

**The first.** "All twelve are green on unchanged code": what was obtained is four
green, one red, seven not run.
**The second.** The repeated run with the corrected filter did not reach the checks:
the build failed on my own errors in the text of the check: a ternary operator inside
string interpolation without parentheses and a real line break that got inside a
string literal.

A declaration exists to catch divergences, so both divergences are
recorded as divergences, not as "expected difficulties".

## Defect 3. A write to a file that the session harness tracks did not take effect

**What happened.** Edits to this check file made by an external script
were not reflected on disk: a repeated read showed the former text, although the
script reported a successful write. What helped was an edit with the standard editing
tool.

**Rule.** The writer's success message is not proof of a write.
The proof is a repeated read of the same file after the write. That is how I
checked, so the defect did not go into the run unnoticed, but it cost two rounds.

## What does NOT follow from this

Nothing about the product follows from my defects. The red new check on
unchanged code is caused by a compilation refusal on a lawful exam row,
and this is a separate finding that is proved by the refusal text from the product itself,
not by reading the source code and not by my errors in the text of the check.
