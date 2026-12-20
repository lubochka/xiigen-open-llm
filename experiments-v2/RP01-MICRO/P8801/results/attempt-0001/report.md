# Experiment 88: a trained receiver of packets degenerates into a constant answer when the input is substituted

The passport `P88-PRIMARY-01`, the subcase `P88.1`, the check profile `D08`,
the sequence of actions of a unit and a flow. The card:
`docs/plans/replanning-possible-diffs/experimets/cards/P88-unit-context-consumption.md`.
The host of the experiment: `experiments-v2/RP01-MICRO/P8801`, the attempt `attempt-0001`.
The outcome: `COMPLETED`, the training `VALID_FOR_NAMED_UNIT`, the hypothesis
`SUPPORTED_FOR_NAMED_METRIC`.

## What was checked, in human language

The flow of work passes to a trained unit an inter-phase context, a set of decisions
taken at the previous step. The question of the experiment is one: **does the trained
receiver see the actual input, or is a set pinned in the code put in for it.**

The defect lies in the product code, in two places, and both are transferred into the experiment
by a literal copy:

- `35.ExperimentsV2/LogicalFlow/T34TransitionDomainSplitterUnit.cs`, lines
  68–71: the method of the assembly of the packets gets the context and throws it out by the line
  `_ = phaseContext;`, after which it returns a pinned set of packets;
- `35.ExperimentsV2/LogicalFlow/T34LogicalFlowAdapter.cs`, lines 34–35:
  the adapter of the flow does not read the input of the request and assembles the pinned
  evidence anew by the call `new T34PhaseTransitionProof().BuildEvidence()`.

The only switch of the experiment is one field of the binding bridge
(`src/ContextKnnUnitBridge.cs`): arm **A** throws out the actual input and
puts in a pinned context for the receiver (the same form of the defect); arm **B**
passes to the receiver the decisions actually taken. Everything else is one and the same
trained memory, one and the same downstream guard, one and the same panel.

A lesson is written into the memory of the nearest neighbours (the vocabulary of pieces of words
`01.Tokenizer:BpeTokenizer` plus the index of neighbours `06.VectorSearch:HnswIndex`);
it is read by the same trained block at each showing of a task. The unit has no
neural weights: its memory is trained.

## What it was checked on

Four lessons: two about a dynamic topology with a different area of action, two
about a static one. The right answer of each is exactly one packet whose source
is present in the actual input.

A panel of six showings, the same for both arms: two examinations (new
tasks where only the decision is stated, without an area of action) and four controls
(the same four lessons again).

The training is one run before both arms, 4 lessons in the memory. The budget: the training 1 / 1;
calls of the trainable receiver 12 / 12; guard attempts 2 / 4; reference
calls of the historical splitter 3 / 3. Four guard attempts instead of two,
because the control requires an equal refusal in both arms; not one of them
reaches the trained receiver and adds no model calls.

## What came out

**The threshold of degeneration is 0.500.** The best knowingly silly strategy ("always
answer with the dynamic source") gives three hits of six on the panel and one
of two on the examination. This threshold stands next to each number of the accuracy, otherwise
the number means nothing.

| Indicator, unit and area | Arm A | Arm B | Change and meaning |
|---|---:|---:|---|
| Share of hits into the right source, a panel of 6 showings (the threshold 0.500) | **0.500** | **1.000** | +0.500. A is exactly at the threshold: this is exactly a degeneration into a constant answer |
| The same, the examination of 2 showings (the threshold 0.500) | **0.500** | **1.000** | +0.500. The effect is there on new tasks too, not only on repetitions |
| Share of showings where all the sources of the answer are confirmed by the actual input | 0.500 | 1.000 | +0.500 |
| Unconfirmed sources, pieces | 3 | 0 | −3 |
| Claims "covered" taken off by the guard, pieces | 3 | 0 | −3. In A the guard replaced a false success with a lawful refusal three times |
| Average confidence of the receiver | 0.6300 | 0.6349 | +0.0049. Both are below the threshold 0.70: the unit raises a warning; this is not an accuracy |
| Time of the arm, milliseconds | 35.29 | 1.17 | −34.12 for B, but A went first: the reason is not established |
| Memory allocated over the arm, bytes | 83 400 | 76 368 | −7 032 for B; the reason is not established either |
| Lessons in the trained memory | 4 | 4 | One and the same memory for both arms |
| Updates of neural weights | not applicable | not applicable | The memory of the unit is trained, not weights |

The cost of the training transition, common for both arms: by the inventory of the trained model
123.417 milliseconds and 348 944 bytes; by an external stopwatch 427.204 milliseconds
and 350 920 bytes; the whole run 838.379 milliseconds.

Row by row (the raw data are `arms.json`):

- **Arm A.** The field "the input that the receiver saw" is in all six showings
  one and the same: `decision:dynamic_runtime_topology, scope:one`. The answer in all
  six is the dynamic source. On the three static tasks this source is not in
  the actual input; the guard took off the claim "covered" and gave out "there is no
  evidence", an explicit refusal instead of a false success.
- **Arm B.** The input that the receiver saw equals the actual decisions in each showing;
  the answer in each showing is a source from the input. The status after
  the guard is "covered" in all six.
- **The control of the equality of the arms.** On the task `d1`, where the substituted context
  matches the actual one, both arms gave one source, one status and one
  confidence 0.6300. This proves that exactly one factor differs.
- **The guards.** All four attempts are rejected **before** the call of the trained receiver,
  in the same way in both arms, with named codes of the refusal
  (`CONTEXT_DECISIONS_REQUIRED`, `CONTEXT_CARRY_FORWARD_REQUIRED`); the field
  "rejected before the receiver" is yes in all four.
- **The historical splitter**, three reference calls over the product code, without
  a training: 5, 3 and 1 decision at the input; in all three cases the confidence is
  **0.92** and the first source is **always the dynamic one**, even when the only
  decision at the input was the opposite, static one. This is a direct confirmation
  of the defect on the product code and not on a copy. The confidence 0.92 is a constant pinned in
  the code and not a measured accuracy.

## What was predicted before the run

A substitution of the input degenerates the trained answer into a constant one, therefore arm A must
land **exactly on the threshold of degeneration 0.500**, and the three misses must be caught
by the guard as "there is no evidence" and not given out as a success; arm B must give
1.000. It came true completely, including the equality of A to the threshold and the number of claims taken off.

## What this does not prove

- This is **a prototype of one packet** and not the whole taxonomy of the splitter: the trained
  receiver answers with one packet, the product splitter with ten. The experiment does not
  declare the historical splitter trainable and did not check its other nine
  packets.
- A panel of six showings and two classes is small; a local effect is recognised
  as a local one, there was no series of repeated runs.
- 0.500 in arm A is **not** "half a skill" but a degeneration: the answer is one and the
  same, matches are given only by the tasks that by chance matched the substituted
  context.
- The parsing of a text request was not checked: the input in all the showings is already parsed into
  a record of the context; nothing is proved about an understanding of a text.
- The difference of the time and of the memory allocated between the arms is **not** established causally:
  arm A went first, there was no control of the order of the start.
- No transfer into the product was performed; the product tests were not started.
- A build through `dotnet build` is closed by the rights of the session; the run is performed
  by the entry point `Run-Experiment.ps1` assigned by the card itself, the exit code 0.
- **The origin of the copy.** The copy is taken from the present bytes of the working tree and not from
  the published head. Two files of the trained block,
  `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` and
  `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs`, carry
  unpublished substantive edits of another session of 07:14 of the same day
  (22 and 31 lines added). The fingerprints of all the sources read are pinned
  before the first call of the receiver in `preflight.json`. So a reproduction by
  the published head will give other bytes of the input.

## The candidate of a transfer into the product (a decision of the owner; the product code is not changed by this file)

1. `35.ExperimentsV2/LogicalFlow/T34TransitionDomainSplitterUnit.cs`, lines
   68–71: to remove `_ = phaseContext;` and to build the packets from the decisions of the input
   actually taken.
2. `35.ExperimentsV2/LogicalFlow/T34LogicalFlowAdapter.cs`, lines 34–35:
   to read the input of the request and to pass it to the unit instead of a repeated assembly of
   the pinned evidence.
3. To add the downstream guard from `src/ContextKnnUnitBridge.cs`
   (`ApplyDownstreamGuard`): a packet whose source is absent from the actual
   input does not remain "covered" but gets "there is no evidence" with the names of
   the absent sources. In the experiment this guard prevented a false
   success three times.
4. Not to call the constant of the confidence 0.92 in the splitter an accuracy either in the code
   or in the reports.

## The personal check of the architect

The numbers are accepted not by the packet of the executor but by the raw files of the results:
`metrics.json` (the shares 0.5 against 1.0 at the threshold 0.500; 12 calls of 12
planned; 1 run of the training; 4 lessons), `status.json` (the outcome and
the validity of the training), `arms.json` (six showings of each arm with the field
"the input that the receiver saw"; the equality of the arms on the task `d1`; four
guard refusals before the receiver; three reference calls of the product splitter with
a constant confidence of 0.92 and an always dynamic first source).
The number of packets of the historical splitter is checked separately, by the field
`packet_count` of the same file: with five, three and one decision at the input the output
equals **ten packets** in all three cases. At first I did not find this field and
recorded the assertion as not checked: this was an error of my search over the fields and
not an error of the measurement.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
