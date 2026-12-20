# Experiment 90: the choice of a trained performer by a catalogue: exact labels and an honest refusal when there are no labels

The passport `P90-PRIMARY-01`, the subcase `P90.1`, the check profile `D07`, the choice
of the intention and of the route. The host of the experiment: `experiments-v2/RP01-MICRO/P9001`, the attempt
`attempt-0001`. The subject matter of the training: the orchestration of tasks on code in C#.
The outcome: completed, the exit code zero, one start without repetitions. The training
is valid for the named units. The hypothesis is confirmed for the named measure.
No independent check was performed; this is a self-check, and it is called exactly so.

## What the mechanism is and what was changed

The product chooses which trained specialist will answer a request by a catalogue of
three records: the name of the class, its labels, a description. What was compared is **only
the ways of the choice**; the catalogue, the trained units, the lessons, the panel and the order of the requests in
all the arms are the same.

- **Arm A: exact labels.** A literal copy of the product
  (`35.ExperimentsV2/Experiments/E47ModelHubSearcher.cs`, lines 61–70): the request
  is cut by spaces, for each record the number of matching labels is counted, the top
  record is taken if its score is greater than zero.
- **Arm B: only a search by the descriptions.** A literal copy of the second path of the product
  (in the same place, lines 81–83) together with copies of the scorer of closeness
  (`35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs`, lines 11–61),
  of the normaliser (`12.SemanticCompiler/Compression/SemanticNormalizer.cs`,
  lines 14–28) and of the selection of service words with a truncation of the endings
  (`12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs`, lines
  116–137).
- **Arm C: the correction.** The only change of the experimental copy,
  the rule is taken literally from a subcase of the same card: the only winner by
  exact labels is kept; only in the absence of a match or at a tie
  the search by the descriptions is switched on, and its top result is accepted only at
  a non-zero score and a strict superiority over the second; otherwise an honest refusal.

**The training is performed and is a real one.** Three product units of the memory of the nearest
neighbours from the assembly `21.AgentInfrastructure` are trained by six lessons, two for
each of the classes "explain", "implement", "test". The settings are from the passport: a vector of 64
dimensions, one nearest neighbour, the threshold of the confidence zero, a vocabulary of pieces of words of
320 units only by the training rows, the index of neighbours m8 / efConstruction 64
/ efSearch 32. The trainable unit is called **by a reference to the product project**,
not by a copy: the copy refers only to the way of the choice being checked. There are zero neural
updates of a weight: this unit trains a discrete memory, and this is recorded
separately and not passed off as an update of weights.

**The origin of the copy.** The bytes of the working tree, not the published head. The inventory
of sources `source-manifest.json` is recorded **before the first build and before the first
measurement**: sixteen files with a fingerprint, a size and a state relative to
the head. A repeated check after the run gave **zero divergences of sixteen**.
Two files of the trainable unit differ from the head by unpublished work of another
session (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` +22/−6 and
`IKnnAnswerSnapshot.cs` +31/−6); for an answer of the type "string" both versions give one and
the same policy of ownership, therefore the divergence does not influence the measured behaviour.

## What was predicted BEFORE the run

The prediction is recorded in `prediction.json` before the build and before the first measurement.
The main thing in it: the deletion of the label carries away from the request the only word that distinguished
the intention, therefore the panel without labels contains **collisions**: two requests
become literally the same with different right answers; arm A will give 6 of 6 with
the label and 0 of 6 without the label with six refusals; arm B 6 of 6 and 3 of 6 with zero
refusals and three confidently wrong ones, right exactly on the second, the third and the sixth
requests; arm C 6 of 6 and 2 of 6 with two refusals, and the refusals are exactly on
the second and the fourth requests.

**Everything came true, including the addresses of the concrete requests and the scores to the fourth digit.**
This is more essential than the numbers themselves: the prediction was counted by the live code that was read
and not by a memory of it.

## What came out

| Indicator | A (labels) | B (descriptions) | C (the correction) | Threshold of a constant strategy |
|---|---:|---:|---:|---:|
| Right choice with the label, of 6 | 6 | 6 | 6 | **2** |
| Right choice without the label, of 6 | **0** | **3** | **2** | **2** |
| Right choice, the whole panel, of 12 | 6 | 9 | 8 | **4** |
| Final answer of the unit chosen, of 12 | 6 | 9 | 8 | 4 |
| Honest refusals without the label | 6 | 0 | 2 | — |
| Confidently wrong ones without the label | 0 | 3 | 2 | — |
| Calls of a trained unit | 6 | 12 | 10 | — |

The limit of any deterministic choice: without the label **4 of 6**, the whole panel **10 of
12**. Not one arm exceeded it. There is no degeneration into a constant answer: with the label
all three arms chose all three different classes; without the label arm B chose three
different classes, arm C two classes and a refusal, arm A only a refusal (this is not
a diversity but a complete absence of an answer, and it is recorded so).

The differences, from `comparison.json`: the search by the descriptions against the exact labels gives **plus three**
right answers on the whole panel, and exactly **plus three confidently wrong ones** where
there were six honest refusals before. The correction against the exact labels gives plus two
right ones. The correction against the search by the descriptions gives **minus one** right one, **minus
one** confidently wrong one and **plus two** honest refusals.

**Why it came out so, by steps.** With the label each request contains exactly one label
of the catalogue, the score of the top record equals one, of the second zero: both ways hit
six times of six, and on this half of the panel there is nothing to compare. Without the label the score
of all the records equals zero, and the condition of the product "the score is greater than zero" honestly refuses.
The search by the descriptions on the request about a check for a null reference gives the score **0.9672**
to the description "implement" against **0.8899** to the description "test", and gives out one and the
same answer to two requests with different right answers. On another request two scores
are equal **exactly** (0.1374 against 0.1374), and the choice is decided by the order of the records
of the catalogue: both times "explain" is chosen, which by chance is right for one request and
wrong for the other. It is exactly these two ties that the correction turns into an honest refusal.

**The proof of a real training.** Before the training the trained unit did not
exist: the product training on an empty set refused with the code
`TRAINING_EXAMPLES_REQUIRED`, and twelve observations of the panel are recorded as
"there is no trained unit", without a retrieval. After the training an ordinary consumer
gets an answer from the memory with a statement of the training row retrieved and of the confidence:
six direct checks 6 of 6, and **different** training rows are retrieved with
**different** confidences: 0.3086, 0.8000, 0.8333, 0.8000, 0.5443, 0.6455. This is
a retrieval by closeness and not a constant answer. The training took 214.5 ms and 298 856
bytes.

**A separate honest limit of the specialists, named by the executor himself.** The threshold
of degeneration for the direct checks equals **one hundred per cent**: each specialist is trained
on one class, therefore his own share of right answers does not distinguish a training from
a constant answer. Three cross checks confirmed this directly: the specialist
"explain" answers "explain" to the request "implement", "implement" to the request
"test" answers "implement", "test" to the request "explain" answers
"test": three of three. So the distinction of the classes is ensured entirely by
the router and not by the trained specialist. To declare by these six answers that
the model learned to distinguish intentions would be a direct exaggeration.

**The negative controls.** An empty request and a request off the subject: all three arms
refused, six refusals of six.

**The resources.** The peak of the working set of the process 42.7 MB, the processor time 1015.6 ms.
By arms: A 14.52 ms and 57 648 bytes, B 46.86 ms and 104 208 bytes, C 1.83 ms and
111 624 bytes. **The time proves nothing here:** the arms went in a fixed
order, and by the third everything is warmed up, therefore the "fastest" arm does more
work than all the others. The allocations of memory are more meaningful but are mixed with the number of calls of the unit
(6, 12, 10). There was no control of the order and of the warm-up, no causality is established.

**The budget.** Six lessons; requests of the router 42 (36 by the panel plus 6
negative controls); calls of the unit 37; direct checks 6; cold
observations 12; a probe of an empty training 1. **Beyond the card, and listed
separately and not included silently:** the third arm added 14 requests of the router
and 3 cross checks. Inside the two arms of the card itself there are 18 calls of the unit of
the 24 allowed. The third arm is added by a direct order of the owner "make
the correction and measure again", and its rule is taken literally from a subcase of the same
card and not invented.

## What this does NOT prove

- **It is not proved that the search by the descriptions is better than the exact labels.** It gives plus three
  right answers and at the same time three confidently wrong ones where there were honest
  refusals. Which price is admissible is a product decision and not a conclusion of the measurement.
- **It is not proved that the correction is better than either of the two.** It loses one right
  answer against the search by the descriptions. Exactly one thing is proved: it does not spoil the condition with
  the label and turns two indistinguishable ties into a refusal instead of guessing.
- **Nothing is proved about the product catalogue of ten records.** What was measured is
  a catalogue of three records assembled from the training rows, as the passport assigned.
- **It is not proved that the specialists distinguish intentions**: the cross checks
  show the reverse.
- **A generalisation to new wordings is not proved.** The panel without labels is obtained
  by a mechanical deletion of the word-label and not by live paraphrases; two requests
  of six literally match after the deletion with different right answers: this is
  a limit of the data themselves and not a property of the algorithm.
- **No speed-up or economy of any arm is proved.**
- **The reloadability of the trained state is not proved.** The product unit
  has no unloading and no loading; an observed trained table is recorded and not
  a checkpoint that can be raised anew.
- **No neural layers are measured**: the unit is not a neural network; "not
  measured" is recorded with a reason and not a zero.
- **No independent check by another executor was performed.**

## A contradiction found in the card (the correction of the card is a separate assignment)

Two places of the card set incompatible data for one and the same primary
experiment. The primary passport assigns a catalogue from the training rows of the set R-CODE, where
there are exactly three classes: "explain", "implement", "test". The check profile D07
sets an input and a reference from another source, the record `security-auth-v2`, which in
the catalogue from the training rows **does not exist**: this is a name from the historical
register of the product of ten records. The reference of D07 cannot be presented to the catalogue
assigned by the primary passport.

The contradiction is resolved in favour of the primary passport: the card itself says that
the old descriptions refer to the former state, and its primary row directly
names the set R-CODE as the source of the data. The case of D07 without a label is unfit for this
experiment, and the author of the card should correct this.

A second observation for the author: on the half of the panel with the label both assigned ways
give 6 of 6, that is, the comparison of the ways of the choice on this half is an empty one.
The subcase becomes meaningful only on the half without labels.

## The personal check of the architect

The numbers are accepted by the raw files and not by the packet of the executor: `comparison.json`
(the thresholds of a constant strategy 2 of 6, 2 of 6 and 4 of 12; the limits of a deterministic
choice 6 of 6, 4 of 6 and 10 of 12; the differences of the arms +3 right and +3 confidently wrong
for B against A, −1 right, −1 confidently wrong and +2 refusals for C against B; two
groups of literally matching requests; the calls of the unit 6, 12, 10);
`prediction.json` (exists, is recorded before the run, contains the predicted thresholds and
the behaviour of all three arms); `status.json` (the outcome is completed, the training is valid
for the named unit, the hypothesis is confirmed for the named measure, the policy
of the line feeds).

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.

## A correction of 1 November 2026: an inaccuracy in the body of the commit of this experiment

An independent audit of the execution recounted the arms by the raw files and found an inaccuracy
**in the body of the commit** `76c1276584e` with which this experiment was published. It
is written there that the correction "replaces two confidently wrong answers with two refusals".
This is wrong.

The right version: the transition from the arm of the search by the descriptions to the arm of the correction replaced
**one right and one wrong** answer with refusals. This is directly recorded in the raw
data, in `comparison.json`: the change of the number of right answers on the whole panel is minus
one, the change of the number of confidently wrong ones minus one, two refusals added.
The table of this report was right from the very beginning: it shows 9 of 12 for the arm
of the search by the descriptions and 8 of 12 for the arm of the correction, that is, a loss of one right
answer.

The error is mine, and it is not a slip of the pen: the named numbers lay in the very fields of the raw
data that I read at the acceptance. I read "minus one right one" and all the same
wrote "two wrong ones" in the body of the commit. The history must not be rewritten, therefore
the correction is recorded here and in the body of the next commit.

In the same place the audit made the accounting of the additional expense more exact: with a planned panel of 24 accesses
to the router 42 were actually performed, that is, **18** additional ones: of them 14
refer to the third arm and 4 to the negative controls of the first two. The report
named "plus 14 accesses and plus 3 cross checks": the number for the third
arm is right, but the full additional expense was not named.

And a separate incompleteness of the evidence named by the audit: the raw data of this experiment
lack three required fields: the identifier of the unit actually chosen,
the fingerprint of the input received by the addressee, and the identity of the trained state of the vocabulary
of pieces of words. The presence of the chosen label and of the text of the answer does not make up for these fields.
A repetition of a paid experiment for the sake of a new layout is not assigned; the requirement is transferred
into the card for the subsequent work.
