# Experiment KNN-DOMAIN-PRINCIPLES-01: domain functions mend the reading of an already learned memory in three profiles of five and break nothing

26 October 2026. The card
[KNN-DOMAIN-PRINCIPLES-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/KNN-DOMAIN-PRINCIPLES-01.md)
and [the set](../../../../docs/plans/replanning-possible-diffs/experimets/cards/KNN-DOMAIN-PRINCIPLES-01-fixtures.md)
were written before the run and did not change after the run.

## What was checked

The trainable model gets an additional constructor: besides the already trained
state it accepts an array of domain functions. Each function assesses
the suitability of a **learned candidate** on the basis of the syntactic predecessors, of
the semantic tense, of the parent task. The answer is still taken from
the trained memory; a function does not write an answer and does not add a candidate, it only
changes the order of the ones already found.

Five profiles: C#, English, Russian, Hebrew, orchestration. For each profile there are four
original lessons (S0), four new ones (S1) and eight exam prompts.
Twenty one arms: an empty array, each function alone and all together.

## The mandatory qualification is passed

| Profile | An empty memory does not answer | S0 remembers its four lessons | New lessons before S1 | After S1 | A new answer is acquired |
|---|---:|---:|---:|---:|---|
| CS | 4/4 | 4/4 | 2/4 | 4/4 | yes |
| EN | 4/4 | 4/4 | 4/4 | 4/4 | no, it already answered |
| RU | 4/4 | 4/4 | 2/4 | 4/4 | yes |
| HE | 4/4 | **3/4** | 3/4 | 3/4 | no |
| OR | 4/4 | 4/4 | 2/4 | 4/4 | yes |

In all twenty cases an empty memory returns the absence of an answer with the code
`NO_LEARNED_EXAMPLES`. The native training on an empty list in all five profiles
refused with the code `TRAINING_EXAMPLES_REQUIRED`: I did not invent a successful call on an empty one
but checked and recorded it.

**The qualification of Hebrew is not fulfilled completely, and I do not hide this.** The profile HE
reproduces three of its four lessons. What is not reproduced is exactly the past
tense: to `אתמול דני` the memory answers with the habitual form `כותב.` instead of `כתב.`,
and makes the same mistake on the new lesson `אתמול אורי`. The cause is visible: this
row differs from `כל יום דני` by one word, and the common text of the task is the same in both,
therefore neither the vector nor the lexical match separates them. For HE the conclusion about
an acquisition of the new dose is therefore not claimed.

## The wrapper of the experiment against the real module

The logic of choosing a candidate is copied from project 18 line by line. So that the copy would not
pass itself off as the real module, the live native Unit answered the same forty
prompts of the state S0 via its standard path.

**40 of 40 matched.** The copy behaves as the real module does, so all
the measured differences between the arms are created by the array of functions and not by the copying.

## The restoration from the disk

The states are saved entirely: the weights of the encoder, the tokenizer, the graph of the index,
the examples, the passport of the functions. The arm with all the functions answered the same forty
prompts after a complete reload from the disk.

**40 of 40 matched.** The graph of the index is loaded and not rebuilt from
the vectors: the levels were chosen at random, a rebuilding could have changed the candidates.

## The main panel: what the array of functions gave

| Profile | Arm | On the old memory S0 | After the new dose S1 | Effect against an empty array |
|---|---|---:|---:|---:|
| CS | A empty | 4/8 | 6/8 | — |
| CS | B1 path of the ancestors | 4/8 | 6/8 | +0 |
| CS | B2 predecessors | 4/8 | 6/8 | +0 |
| CS | B12 both | 4/8 | 6/8 | +0 |
| EN | A empty | 8/8 | 8/8 | — |
| EN | B1 tense | 8/8 | 8/8 | +0 |
| EN | B2 construction | 8/8 | 8/8 | +0 |
| EN | B3 frequency | 8/8 | 8/8 | +0 |
| EN | B123 all three | 8/8 | 8/8 | +0 |
| RU | A empty | 5/8 | 5/8 | — |
| RU | **B1 tense** | **8/8** | **8/8** | **+3** |
| RU | B2 frequency | 5/8 | 5/8 | +0 |
| RU | B12 both | 8/8 | 8/8 | +3 |
| HE | A empty | 6/8 | 6/8 | — |
| HE | **B1 tense** | **8/8** | **8/8** | **+2** |
| HE | B2 frequency | 6/8 | 6/8 | +0 |
| HE | B12 both | 8/8 | 8/8 | +2 |
| OR | A empty | 4/8 | 5/8 | — |
| OR | B1 parent goal | 4/8 | 5/8 | +0 |
| OR | **B2 order of the substages** | **8/8** | **8/8** | **+3** |
| OR | B12 both | 8/8 | 8/8 | +3 |

The corrected rows and the broken ones:

| Profile | Corrected | Broken |
|---|---|---|
| CS | none | none |
| EN | none | none |
| RU | E02, E07, E08 | **none** |
| HE | E02, E08 | **none** |
| OR | E02, E05, E06 | **none** |

**Not one broken row in any profile.** The control rows E05–E08,
which the card assigned as a strict condition of the transfer, did not get worse anywhere, and in
three profiles they improved: RU from 2/4 to 4/4, HE from 3/4 to 4/4, OR from 2/4 to 4/4.

## This is a benefit of reading the memory and not a faster training

| Profile | A0 | A1 | Best B0 | Best B1 | Training shift of A | Interaction |
|---|---:|---:|---:|---:|---:|---:|
| CS | 4/8 | 6/8 | 4/8 | 6/8 | +2 | 0 |
| EN | 8/8 | 8/8 | 8/8 | 8/8 | 0 | 0 |
| RU | 5/8 | 5/8 | 8/8 | 8/8 | 0 | 0 |
| HE | 6/8 | 6/8 | 8/8 | 8/8 | 0 | 0 |
| OR | 4/8 | 5/8 | 8/8 | 8/8 | +1 | −1 |

The whole effect of the functions is present already on the old memory S0 and does not grow from the new
dose of lessons. So the functions mend **the reading of what is already learned** and do not
speed up the mastering of the new. The interaction of −1 in orchestration is explained simply:
the arm without functions gained one row from the new dose, and the arm with functions already
stood at the ceiling of 8/8 and had nothing to gain.

## Why in C# the functions are always applicable and give nothing

This is the most substantive negative result of the run, and it is explained
exactly and not by an assumption.

Both functions of C# are applicable in all 192 assessments. The arm without functions makes mistakes on
two rows, E07 and E08: these are the traps assigned by the card: the frequent
templates "an asynchronous method → await" and "an iterator → yield" must not become
the answer regardless of the contract.

The card derives a hard boundary from the formula: the addition to one candidate lies within
±0.20, so the difference of two additions is not more than 0.40, and an initial gap
strictly larger than 0.40 cannot be overturned by this setting. I checked the gaps directly
in the raw files: on E07 the gap is 0.3957, on E08 0.3925. **Both are below the limit, that is,
the formula could have overturned them.** What did not overturn them is not the mathematics but the functions themselves.

The cause is visible in the recorded grounds. On E07 the path of the ancestors of the prompt is
`Block > LocalFunctionStatement > GlobalStatement`, and exactly the same path belongs to
the wrong candidate S03 (`async Task F() {`). The function is honestly applicable,
honestly gives +1.0, and raises the wrong answer from 0.9473 to 1.0973.
The syntactic environment of the prompt and of the wrong candidate is really
the same: what distinguishes them is only the semantic contract "the waiting is already over,
now one has to finish". The card deliberately left this contract to the native
text search and explicitly forbade the functions to read the answer.

The classification of the mistake as the card demands: this is not "the needed candidate is not in
the memory" (candidates with the answer `return` are in the memory) and not "the candidate is excluded
by the index". It is the case "**the function preferred a wrong candidate**", because
the feature assigned to it does not tell them apart on these two rows.

For comparison, in the three profiles that worked the gaps were tiny: in Russian
0.0023–0.0035, in Hebrew exactly 0.0000, in orchestration 0.0029–0.0083. There the native
search in fact did not distinguish the candidates at all, and the function decided.

## The applicability of the functions: honestly, without passing a zero off as a success

| Function | Applicable |
|---|---:|
| cs.ast-path/v1 | 192/192 (100%) |
| cs.predecessors/v1 | 192/192 (100%) |
| or.parent-goal/v1 | 192/192 (100%) |
| or.predecessor-stage/v1 | 192/192 (100%) |
| en/ru/he.prefix-frequency/v1 | 96/192 each (50%) |
| en/ru/he.time-frame/v1 | 48/192 each (25%) |
| en.construction/v1 | 48/192 (25%) |

Inapplicability is a zero with the note `Applicable=false` and not a success of the check.
The frequency function is applicable in half of the assessments, but it did not change
a single answer in any profile: its contribution always turned out to be weaker than what the native
search had already decided.

## Checks of the contract of the constructor

On all five profiles, without new accesses to the model:

- an empty array is accepted and gives the previous ranking;
- a rearrangement of the array is accepted and does not change the answer;
- a repeated identifier is rejected: `DUPLICATE_PRINCIPLE_ID`;
- another profile is rejected: `FOREIGN_PRINCIPLE_PROFILE`;
- an unknown version is rejected: `UNKNOWN_PRINCIPLE_VERSION`;
- a negative weight is rejected: `INVALID_PRINCIPLE_WEIGHT`.

All four refusals happen before any answer and before any training.

## What is firm and what is not

Firm:

1. The additional constructor works: the previous call and an empty array give
   the previous result, which matches the real module on 40 answers of 40.
2. The assigned functions improve the reading of an already learned memory in three profiles of
   five: Russian +3, Hebrew +2, orchestration +3 of eight rows.
3. Not one new semantic mistake, including the strict control rows.
4. The state together with the functions is completely restored from the disk: 40 of 40.

Not firm and not directly proved:

1. **This is not an assessment of the command of languages.** There are eight rows per profile, the suffix
   is chosen from four known ones. The rephrasings are close to the training ones.
2. **The effect is not proved for C# and English.** In English the arm without functions
   already answers 8/8, there is nothing to improve; in C# the functions are applicable, but on the traps
   they point the wrong way.
3. **The synergy is not measured.** In a single arm a function gets the whole
   additional weight, in a joint one it is divided, therefore the comparison "together
   against one" does not prove synergy: the card declared this in advance.
4. **The qualification of Hebrew is incomplete** (3 lessons of 4), therefore its +2 is
   a mending of the reading against the background of a memory that does not reproduce its own
   past lesson.
5. The frequency function and the function of the parent goal did not once show a benefit;
   their zero result is not passed off as a confirmation.

## The expense

| Indicator | Assigned by the card | Actually |
|---|---:|---:|
| Logical answers | up to 496 | **496** |
| Different lessons of the memory | 40 | 40 |
| Arms | 21 | 21 |
| Total time | up to 35 minutes | **8 seconds** |
| Peak of the working set of the process | — | 73 809 920 bytes |

The build and the run fitted into 27 seconds from the entry to the recording of the result. This measurement is
clean: during the run no other heavy work was running on the machine.

## What is next

As the second experiment the card assigns the choice of the trained model and of the array of functions according to
the domain of the prompt. The data of its router are already given in the set, and the states
of this run are saved and fit for a repeated reading. The card forbids starting it without
a separate permission.

The questions that this run raised and did not close itself:

1. **Why the memory of Hebrew does not hold the past tense.** The function mends the reading, but
   the writing remains weak; this is a separate task about the features and not about the ranking.
2. **Whether C# needs another function.** The assigned one distinguishes the branches but does not distinguish
   "the waiting is already over". The feature that distinguishes this is not set in the card.
3. **The frequency function had no effect anywhere.** Either its weight in the common budget is small,
   or a suffix of up to three words carries no distinguishing signal on this set.
