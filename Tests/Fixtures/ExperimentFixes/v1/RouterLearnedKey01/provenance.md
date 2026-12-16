# Where the learned memory of this fixture came from

## What lies here

The file `trained-profiles.json` is the **learned memory of the route recognizer**:
two profiles of units of work that the trainer of routes built from two training
examples. The profile `code` answers for programming, the profile `docs` for
documentation. Each has a recorded role, topic, learned identifying words,
a permitted kind of input, a lower bound of confidence and a reference to the source of the lesson.

This is **saved evidence of an experiment already carried out and not a new training**.
The checks that read this file do not launch training a single time:
they take the ready memory from disk and give it to the recognizer.

## Which experiment learned it

The experiment "the same spelling of the names of languages and technologies when recording and when searching"
(the identifying name of the experiment is `KR01`, it is also the reference to the source of the lesson inside the
profiles themselves: `KN-ROUTER-LEARNED-KEY-01`). The saved results of the experiment lie in the
repository and are tracked by the version control system:

- `experiments-v2/RP01-MICRO/KR01/results/A.json`: the arm without the two spelling replacements
  in the reader;
- `experiments-v2/RP01-MICRO/KR01/results/B.json`: the arm with the two replacements;
- `experiments-v2/RP01-MICRO/KR01/B/Program.cs`: the host of the experiment that trained
  these profiles (one call of training, two training rows).

The field `profiles` in both result files is this very memory.

## What exactly was compared before copying

The comparison was performed once, before the file was created, and its result is:

| What was compared | Result |
|---|---|
| The field `profiles` in the arm without the replacements and in the arm with the replacements | match in full |
| The content of this file and the field `profiles` of the arm without the replacements | match in full |
| The content of this file and the field `profiles` of the arm with the replacements | match in full |
| The compressed record of this file without spaces, in UTF-8 | 426 bytes |
| The field "size of the memory in bytes" in both arms of the experiment | 426 bytes in each |

Why both numbers agree although the file on disk takes 600 bytes: the experiment recorded the
size of a **compressed** record without indents and line breaks, while here the memory is stored
with indents so that a person can read it. The meaning of the memory is at that the same character for
character, and the compressed record of this file gives exactly the same 426 bytes that the experiment recorded.

## Why the memory is copied and not taken straight from the files of the experiment

The result files of the experiment are sealed evidence of a whole run: they hold the
memory, the readings of both arms, and the expense of time and memory. The acceptance check
needs only the memory itself, therefore it takes a separate copy of exactly this
field. The files of the experiment do not change at that and stay read-only.

## What this file does NOT prove

- It does not prove the quality of training: this is the memory of two training rows and not a
  measured training run with metrics.
- It does not make the base evaluator a full trained routing. The base evaluator
  looks for learned words by an **occurrence of a substring**, and this is its limit and not a
  semantic understanding.
- It contains no tokens, no passwords, no keys and no personal data.

## The format of the file

UTF-8 encoding without a byte order mark, the line break is a single line
feed, there are no trailing spaces.
