# The resource measurement of the choice of the next character: the previous rule against the present one

## What is measured and why

The sampler of the character is the piece of the product that chooses, by the numeric preferences of the model,
which character exactly will be the next one. Earlier it applied only one limit: if the
number of candidates was set, the limit by the sum of the probabilities was silently not applied. Now
both limits work in a row: first only the best candidates remain, then the sum of
the probabilities is computed over them. The new order does more work: a sorting,
a renormalisation and an accumulation of the sum were added. The previous report of the eighth experiment stated that the change
of the sampler "does not give and cannot give" an influence on the speed and the memory; the audit called this
ungrounded and gave the resource axis the mark "not measured". Here this mark is removed:
the expense is measured directly.

The comparison is honest by construction: both rules work on the same saved numbers
from the eighth experiment, receive one and the same sequence of random values, have
an identical strict boundary of the accumulated probability and are called in an identical way.
The only difference between the arms is the order of the cut-offs.

## The main conclusion

- Row T1 (training and retention):
  time: the difference is proved, the present rule is more expensive than the previous one; the median of the previous rule is 94250 ns, of the present one 251850 ns, the difference 124630 ns (132.2 per cent), the noise floor 107770 ns.
  memory: the difference is proved, the present rule is more expensive than the previous one; the median of the previous rule is 10120 bytes, of the present one 25936 bytes, the difference 15803 bytes (156.2 per cent), the noise floor 57.2 bytes.
- Row T2 (training and retention):
  time: the difference is proved, the present rule is more expensive than the previous one; the median of the previous rule is 19600 ns, of the present one 38200 ns, the difference 20040 ns (102.2 per cent), the noise floor 12786 ns.
  memory: the difference is proved, the present rule is more expensive than the previous one; the median of the previous rule is 10120 bytes, of the present one 25872 bytes, the difference 15752 bytes (155.7 per cent), the noise floor 0.0 bytes.
- Row E1 (examination):
  time: the difference is proved, the present rule is more expensive than the previous one; the median of the previous rule is 22150 ns, of the present one 47850 ns, the difference 23300 ns (105.2 per cent), the noise floor 16814 ns.
  memory: the difference is proved, the present rule is more expensive than the previous one; the median of the previous rule is 10120 bytes, of the present one 25872 bytes, the difference 15752 bytes (155.7 per cent), the noise floor 0.0 bytes.
- Row E2 (examination):
  time: the difference is proved, the present rule is more expensive than the previous one; the median of the previous rule is 20600 ns, of the present one 44300 ns, the difference 22160 ns (107.6 per cent), the noise floor 15191 ns.
  memory: the difference is proved, the present rule is more expensive than the previous one; the median of the previous rule is 10120 bytes, of the present one 25872 bytes, the difference 15752 bytes (155.7 per cent), the noise floor 0.0 bytes.

## Table: the time of one call, nanoseconds

| Row | Arm | Median | Interquartile range | Noise floor of the difference | Conclusion |
|---|---|---|---|---|---|
| T1 | the previous rule | 94250 | 6650 | 107770 | the difference is proved: the present rule is more expensive than the previous one |
| T1 | the present rule | 251850 | 19525 | 107770 | the difference is proved: the present rule is more expensive than the previous one |
| T2 | the previous rule | 19600 | 1700 | 12786 | the difference is proved: the present rule is more expensive than the previous one |
| T2 | the present rule | 38200 | 3525 | 12786 | the difference is proved: the present rule is more expensive than the previous one |
| E1 | the previous rule | 22150 | 3400 | 16814 | the difference is proved: the present rule is more expensive than the previous one |
| E1 | the present rule | 47850 | 2100 | 16814 | the difference is proved: the present rule is more expensive than the previous one |
| E2 | the previous rule | 20600 | 3625 | 15191 | the difference is proved: the present rule is more expensive than the previous one |
| E2 | the present rule | 44300 | 6725 | 15191 | the difference is proved: the present rule is more expensive than the previous one |

## Table: the allocated memory of one call, bytes

| Row | Arm | Median | Interquartile range | Noise floor of the difference | Conclusion |
|---|---|---|---|---|---|
| T1 | the previous rule | 10120 | 0 | 57.2 | the difference is proved: the present rule is more expensive than the previous one |
| T1 | the present rule | 25936 | 0 | 57.2 | the difference is proved: the present rule is more expensive than the previous one |
| T2 | the previous rule | 10120 | 0 | 0.0 | the difference is proved: the present rule is more expensive than the previous one |
| T2 | the present rule | 25872 | 0 | 0.0 | the difference is proved: the present rule is more expensive than the previous one |
| E1 | the previous rule | 10120 | 0 | 0.0 | the difference is proved: the present rule is more expensive than the previous one |
| E1 | the present rule | 25872 | 0 | 0.0 | the difference is proved: the present rule is more expensive than the previous one |
| E2 | the previous rule | 10120 | 0 | 0.0 | the difference is proved: the present rule is more expensive than the previous one |
| E2 | the present rule | 25872 | 0 | 0.0 | the difference is proved: the present rule is more expensive than the previous one |

## The dose of the measurement and the discipline

- The plan set: one hundred warm-up calls and one thousand measured ones for each arm and each of the four
  rows of the experiment, that is, eight hundred warm-up calls and eight thousand measured ones, 8800 in all.
- Performed: warm-up calls 800, measured calls 8000, 8800 in all.
- Deviation from the dose of the plan: none: the dose of the plan is performed completely.
- The measured calls are divided into 5 repetitions of 200 calls:
  the policy of the noise of the measurements of the project requires this many repetitions.
- The order of the arms alternated, so that a slow drift in time is not attributed to one arm:
  - repetition 1: first the arm of the previous rule, then the arm of the present rule;
  - repetition 2: first the arm of the present rule, then the arm of the previous rule;
  - repetition 3: first the arm of the previous rule, then the arm of the present rule;
  - repetition 4: first the arm of the present rule, then the arm of the previous rule;
  - repetition 5: first the arm of the previous rule, then the arm of the present rule;
- The settings are as in the experiment: temperature 1, candidates 2, the sum of the probabilities 0.6, seed 20261027.
- The first random value of this seed matched the one recorded in the eighth experiment: yes.
- The warm-up took 0.222 of a second, the measurement 0.523 of a second with a limit of 120 seconds.
- The checksum of the chosen characters is 649940: nonzero, so the runtime did not
  throw out the measured calls as useless.
- There is one run; there were no repetitions "until a beautiful result".

## How the noise of the measurement is taken into account

The policy of the noise of the measurements of the project lies in the file of the measuring noise of the service of continuous
training, and its checks are in the set of checks of the noise policy. The policy says this: take
5 repetitions, compute the sample standard deviation over them, multiply it by
2, and consider a difference proved only if the difference is strictly greater than the obtained
noise floor. An equality to the noise floor does not prove a difference.

Exactly this formula is applied here, but to paired differences: in each repetition the median
of the present rule minus the median of the previous one is taken, and the noise floor is computed by the spread of these five
differences. A paired comparison removes a common drift of the machine: if in some repetition
both arms slowed down at once, their difference does not change.

An honest reservation about the formula. In the policy the noise floor is the larger of two numbers: the multiplier times
the deviation and a separate addition for the share of right answers. The second addition describes
the unavoidable spread of a binary outcome "guessed or not" on a sample of rows. Nanoseconds and bytes
have no binary outcome, therefore this addition is not applicable to them and equals zero in the main instrument.
This is said directly and not hidden.

As a second, deliberately coarser instrument the product class of the policy itself is called: for each
repetition the dimensionless share of the present rule in the sum of the pair is computed, from the five shares
a real passport of the error is built, and the deviation of the share from a half is classified by the product
code. This instrument is deliberately blunter: because of the binary addition it confirms a difference from approximately
1.3 times and higher. It serves only as a re-check and cannot raise the conclusion of the main
instrument. Its answers for each row lie in the machine receipt.

The words of the product policy are written for quality scores, where more means better. Here
more means "more expensive" and not "better": the direction is translated by hand and labelled
in the receipt.

## The total indicators of the run

- The processor time of the measuring stage: 578 milliseconds.
- Of them roughly 109 milliseconds for the previous rule, 438 milliseconds for the present one. This is a guide value and not a measurement:
  the operating system updates the counter of the processor time with a large step, therefore the exact
  comparison of the arms is made by the time of one call.
- The peak of the working set of the process: 40992768 bytes (39.1 megabytes). This is the whole process of the measurement together with
  the runtime and the reading of the file, and not one call of the choice of a character.

## The environment of the run

- The configuration of the build: Release.
- The runtime: .NET 9.0.18.
- The system: Microsoft Windows 10.0.26300, architecture X64.
- Logical cores: 8; server garbage collector: False; the latency mode of the collector: Interactive.
- High-resolution timer: True, the step of the timer 100 nanoseconds.
- The priority of the thread and the binding to cores were not changed: the measurement went with the ordinary settings of the process.
- An outside load on the machine was not checked and is unknown: this measurement did not control how busy the machine was with other tasks.

## What this measurement does NOT prove

- this is a measurement of time and memory; it does NOT prove the quality of the output, the correctness of the answers and the benefit of the transfer;
- only the choice of the next character itself on ready numbers is measured; the pass of the model, the building of the numbers and the work of the generator of text are not included here;
- the result refers to a vocabulary of 256 candidates, a number of candidates of 2 and a sum of the probabilities of 0.6; with another size of the vocabulary and other settings the numbers will be different;
- the result refers to this machine, this runtime and this configuration of the build; how busy the machine was with other tasks was not controlled;
- the peak of the working set and the processor time refer to the whole process of the measurement and not to one call;
- a match or a difference of the chosen characters is not assessed as quality here: this is only a sign that both arms really worked;
- the measurement does not say whether the new order of the cut-offs should be switched on: the admission of the transfer is decided separately by the rules of priority;

## Where the numbers lie

- The full machine record with all the medians, ranges, paired differences and answers
  of the product policy: the file of the record of the measurement `receipt.json` in this same directory.
- The short conclusion that replaces the previous mark "not measured" on the resource axis:
  the file `resource-axis-conclusion.md` in this same directory.
- The log of the measuring host itself: the file `host.log`; the log of the build and of the run:
  the files `build.log` and `run.log`, the launcher writes them.
- The source of the numbers: the saved readings of the eighth experiment, 4 rows of 256 values each.

## A correction appended after the run

The whole text above was created by the measuring host. This section is appended by hand from the data of the same record,
without a new run and without a rewriting of the lines above.

The training and retention row number one was measured first (in the experiment it is designated T1), and it got
a process that was not warmed up yet: its medians by the repetitions fall almost fivefold, from 106200 to 20300
nanoseconds for the previous rule and from 266850 to 56700 for the present one, while those of the other three rows
hold evenly. Therefore the absolute medians of the first row (94250 and 251850 nanoseconds) and the 132.2 per cent
computed from it refer to a process that was not warmed up and not to a property of this row.

This does not change the direction of the conclusion: the present rule is more expensive than the previous one in all four rows, in all
twenty repetitions and by both instruments of accounting for the noise. A stable cautious estimate by the time is
approximately twice as expensive, within 1.9 to 2.7 times over the rows. The conclusion by the memory is not touched
by the warm-up: plus 15752 bytes per call, approximately 2.56 times more.

The details and the tables by the repetitions are in the file `warmup-trend-correction.md` in this same directory.
