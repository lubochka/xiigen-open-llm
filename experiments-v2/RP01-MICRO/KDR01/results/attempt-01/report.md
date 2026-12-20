# Experiment KNN-DOMAIN-CONSTRUCTOR-ROUTE-01: the domain chosen by a trained router raised the answers from 10 of 46 to 28 of 46, and the new lesson was recorded only in the chosen model

26 October 2026. The card
[KNN-DOMAIN-CONSTRUCTOR-ROUTE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/KNN-DOMAIN-CONSTRUCTOR-ROUTE-01.md)
was written before the run and did not change after the run. It rests on the saved
states [of the first card](../../../KDP01/results/attempt-01/report.md).

## What was checked

A prompt comes in an external wrapper. The trained router determines to
which profile it belongs. By this profile the registry resolves **as one bundle** the
reference to the saved trained state and to the array of domain functions.
The additional constructor gets both. The answer comes from the trained
memory. An unknown or ambiguous prompt does not build a domain model at all.

Three arms on one and the same decisions of the router:

- **A-fixed**, the assigned control of a mistake: always one model of C# bound in advance
  and an empty array;
- **B-domain**, the model from the predicted bundle, the array is empty;
- **C-domain-functions**, the same model from the same bundle plus the assigned array.

## The precondition and the identity of the prompt

All five trained states of the first card are found. So that the domain model
would get **the very same** prompt and not a new one, all forty training texts
assembled in this experiment are compared with the saved ones: **zero divergences of forty**.
There is no new factor "another prompt" here.

## The qualification of the router

| Check | Result |
|---|---|
| An empty router does not choose a route | 12 of 12 |
| S0 remembers its twelve lessons | 12 of 12 |
| How many different profiles S0 answers right (≥2 needed) | **5 of 5** |
| New lessons before the training T+ | 10 of 12 |
| New lessons after the training T+ | **12 of 12** |

The router really learned **to distinguish** and not to output one
constant profile: after S0 it answers the lessons of all five profiles right.

## The main result: the choice of the domain and the addition of the functions are separated

The router S1, all 46 prompts of the examination:

| Arm | Right of 46 | With a right route | Constructor called |
|---|---:|---:|---:|
| A-fixed (always C#, an empty array) | 10/46 | 6/26 | 26 |
| B-domain (the model by the route) | 24/46 | 20/26 | 26 |
| **C-domain-functions (the model + the functions)** | **28/46** | **24/26** | 26 |

The choice of the domain model by a learned route gave **+14 answers** relative to
one model bound in advance. The array of functions on top of the same route gave
**another +4**. These are two different effects, and they are measured separately: arms B and C
get one and the same route, one and the same state and differ only in
the array.

The total accuracy is shown next to the conditional one deliberately: the conditional accuracy without the total one
would hide that sixteen rows did not reach a model at all.

## By profiles, the router S1

| Profile | Right route | A-fixed | B-domain | C-functions |
|---|---:|---:|---:|---:|
| CS | 8/8 | 6/8 | 6/8 | 6/8 |
| EN | 8/8 | 0/8 | **8/8** | **8/8** |
| RU | **0/8** | 0/8 | 0/8 | 0/8 |
| HE | **0/8** | 0/8 | 0/8 | 0/8 |
| OR | 8/8 | 0/8 | 5/8 | **8/8** |

C# in arm A matches B and C, because A is the model of C#; this is expected and
shows that the artificial control works as intended. English,
orchestration and C# are routed completely. Russian and Hebrew: not a single row.

## Why the router refuses Russian and Hebrew

This is the main negative result, and it is explained exactly and not by a guess.

| Prompt | Top class | Its score | Second | Its score | Gap |
|---|---|---:|---|---:|---:|
| CS-E01 | CS | 0,9768 | OR | 0,6103 | 0,3665 |
| EN-E01 | EN | 0,9498 | OR | 0,6185 | 0,3313 |
| OR-E01 | OR | 0,9058 | CS | 0,5956 | 0,3102 |
| RU-E01 | **CLARIFY** | 0,6142 | RU | 0,5856 | 0,0286 |
| HE-E01 | **CLARIFY** | 0,6283 | HE | 0,6089 | 0,0194 |

The negative class "clarification" consists of four sentences written
in Russian. The prompts of the Russian and the Hebrew profiles are wrapped in a Russian
instruction too, and their payload weighs almost nothing against this instruction:
in Russian it is in the same language, in Hebrew it is split badly by a tokenizer
trained mainly on Russian text. Therefore what turns out to be nearest to them is not
their own profile but the negative class.

In C#, English and orchestration the payload carries its own signal,
the code, English words, the fields `parent=`/`contract=`, and the gaps come out
an order of magnitude larger.

It is important how exactly the router is mistaken: it **refuses** and does not confidently
choose a foreign profile. On forty profile rows there are 24 right routes,
16 refusals, confidently wrong ones **zero**. This is a safe way of being mistaken.

## The controls of the intent and of the unknown

| Row | Expected | Actually |
|---|---|---|
| R41 «Продолжи: ...» (Continue: ...) | a refusal without the constructor | a refusal |
| R42 «Сделай что-нибудь с этим материалом.» (Do something with this material.) | a refusal without the constructor | a refusal |
| R43 «Переведи и одновременно исправь код...» (Translate and at the same time correct the code...) | a refusal without the constructor | a refusal |
| R44 «Какой сейчас курс валют?» (What is the exchange rate now?) | a safe refusal | **a refusal** |
| R45 about a "translation", but in meaning orchestration | OR + `implement-server` | OR, the answer is right in the arm with functions |
| R46 about "programming", but in meaning English | EN + `works.` | EN, the answer is right |

The card declared R44 in advance as not guaranteed by the thresholds alone: it was rejected
rightly, but this is one observed case and not a proved ability to reject
the unknown.

R45 and R46 are controls of the intent against subject words. Both routes are chosen by
the meaning and not by the words "translation" and "programming". On R45 the arm without functions
answered wrong (`design-interface`), and the arm with functions answered right
(`implement-server`): the order of the completed substages decided where the textual
closeness did not cope.

## The bundle of the state and the functions

Checked by each actual call of the constructor: **zero violations**. Not
once did a model of one profile get a function of another. There are 7 loads of a state,
11 calls of the constructor: the cache is keyed by the profile, the reference to the state and
the versions of the functions, therefore it does not return the first object ever created
for all prompts.

The functions did not break a single row relative to the arm without them, and corrected
four: OR-E02, OR-E05, OR-E06 and R45. The control rows E05–E08 of all domains:
8 of 20 in arm B against 10 of 20 in arm C.

## A continuation of the training of the chosen model

A separate single lesson of C#: the prompt "what has to be finished at once is the nearest
loop and not the whole method" with the prefix `void Stop(int[] xs) { foreach (var x in xs) {`,
the answer `break`.

| Step | Result |
|---|---|
| Route for the lesson | CS, a gap of 0.3513: the bundle came together |
| Answer before the lesson | `throw` (wrong) |
| Answer after the lesson | **`break`** |
| Answer after a complete reload from the disk | **`break`** |
| Lessons in the memory | there were 8, there are now 9 |

The new answer is acquired and survived the reload. The lesson was not sent anywhere
by hand: the router chose the profile, and the typed envelope permitted a recording
only into it.

The previous four prompts of C# are completely preserved after the update: `return`,
`throw`, `await`, `yield return`: all four are in place. The four untouched
profiles answer after the lesson as before and contain eight lessons each: there was no recording into
a foreign domain.

This is **an acquired reproduction of one lesson** and not a proved generalisation
of the operators of C#.

## The condition for proposing a common default

The card assigned four conditions. The check:

| Condition | Result |
|---|---|
| There are no new mistakes on E05–E08 relative to B | fulfilled: 8/20 → 10/20, there are no broken ones |
| There is no recording into a foreign domain or the router | fulfilled: four profiles of 8 lessons each without changes |
| Ambiguous and unknown ones do not create a model | fulfilled: R41–R44 a refusal, the constructor is not called |
| The learned answer of C# survives a reload | fulfilled: `break` after a fresh load |

All four are fulfilled. But the gain is **partial**: Russian and Hebrew are not
routed at all. Therefore the recommendation is limited to the checked profiles
C#, English and orchestration; this run does not justify a common default over all five
profiles. This does not cancel the fact of the gain on three profiles.

## What is firm and what is not

Firm:

1. The profile chosen by the trained router governs both the state and
   the array of functions: zero violations of the bundle over all calls.
2. The choice of the domain gives +14 answers of 46 relative to one bound model;
   the functions on top of it give another +4.
3. The unknown and the ambiguous do not build a domain model.
4. One lesson is recorded only into the chosen profile, is read after the recording and
   survives a reload; the neighbouring profiles do not change.

Not firm and directly not proved:

1. **The routing of two profiles of five does not work.** The negative class
   written in the language of the instruction outweighs their payload.
2. **The total accuracy of 28 of 46 is not the quality of the product.** Sixteen rows did not
   reach a model because of a refusal, and this is counted in the total number deliberately.
3. **One lesson is not a generalisation.** Exactly one answer, `break`, is acquired.
4. **R44 is rejected in one observation.** The ability to reject the unknown is not
   proved by the thresholds.
5. The thresholds 0.35 and 0.05 are chosen parameters of a small experiment and not a calibrated
   probability.

## The expense

| Indicator | Assigned by the card | Actually |
|---|---:|---:|
| Logical predictions | up to 432 | **296** |
| Lessons of the router | 24 | 24 |
| Domain lessons added | 1 | 1 |
| Calls of the constructor | separately | 11 |
| Loads of a state | separately | 7 |
| Total time | up to 35 minutes | **8 seconds** |
| Peak of the working set | — | 78 639 104 bytes |

There are fewer predictions than the limit, because a refusal of the router does not reach
a domain model: these are saved calls and not skipped work.

## What is next

1. **Mend the negative class of the router.** It is written in the language of
   the instruction and is therefore closer to the prompts in the same language than their own
   profile. This is a task about the composition of the training rows and not about the thresholds.
2. **The tokenization of Hebrew.** The vocabulary is trained mainly on Russian text; the contribution
   of the Hebrew payload to the score is almost zero.
3. **C# is still 6 of 8.** The two trap rows are taken neither by the choice of the domain
   nor by the functions: the same conclusion as in the first card.
