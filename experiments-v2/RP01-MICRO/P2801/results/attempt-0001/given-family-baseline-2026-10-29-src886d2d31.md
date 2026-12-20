# The control without a trained memory also gives 4 of 4: the exam confirms the benefit of a family mark given in advance and not an independent mastering of morphology

Date of the analysis: 29 October 2026. This is **an analysis of already saved data and of the assigned sets** and not a new experiment: there are zero trainings, accesses to the model and new observations here. The original counters of the experiment were not changed by a single byte; this file is added next to them and narrows the interpretation of one conclusion.

## What is narrowed here and why

The experiment showed: the right-hand arm answers 4 of 4 on the exam, the left-hand one 2 of 4. The field `genuine_generalisation_correct` ("real generalization") counts the right answers of the exam that **had no exact hit into the memory**, and it gives 4 for the right-hand arm. From here a step was made to the conclusion that the memory mastered morphology on its own, since the exam forms were not part of the lessons.

This step is wrong, and the cause is simple: **an absence of a form in the lessons does not mean an absence of the needed answer in the inputs**. The table of families contains in advance all four exam forms together with their reference family, and the encoder supplies this family into the vector. So the answer already lies at the input, and the exam cannot be a proof of an independent derivation of morphology.

## The sources and their fingerprints

| What | Value |
|---|---|
| Assigned sets and the table of families | `src/MorphologySets.cs` |
| Fingerprint (SHA-256 over the text with LF line endings) | `11a7ebf32bc5bd44f0848ff2fe907de6629300e7196128679d62a5fcb01abccd` |
| Saved answers of both arms | `after.json` next to this analysis |
| Pinned snapshot of the repository | `7d0817d4693c713789b25c75798a2971c9add14a` |
| Trainings, accesses to the model, weight updates | 0, 0, 0 |

## The control: an answer without any trained memory

The rule of the control as a whole: **take the surface form, look up its family in the table of families and return this family; if the form is not in the table, refuse.** There are no saved examples, no search for the nearest neighbour and no trained state.

| Panel | Control without a memory | Left-hand arm (the size of the family) | Right-hand arm (belonging to a family) |
|---|---:|---:|---:|
| Independent exam, right ones | **4 of 4** | 2 of 4 | 4 of 4 |
| Controls of the training, right ones | 2 of 2 | 2 of 2 | 2 of 2 |
| Unknown forms, refusals | 2 of 2 | 2 of 2 | 2 of 2 |

The control matches the right-hand arm **on all six rows of the panel and on both refusals**, having been trained on nothing. Therefore the number "4 of 4" on this exam by itself does not distinguish a trained memory from a reading of a mark given out in advance.

## Where the family mark comes from

The table of families is declared in `MorphologySets.FamilyTable` and is copied verbatim from the passport of the experiment; the adapter `MorphologyVectorAdapter` puts it into the ninth and tenth coordinates of the vector. All four exam forms, `walking`, `walked`, `sailing`, `sailed`, are **not** part of the lessons but are present in the table of families with their exam family. This is checked over all the inputs and not by the single sign of an absence of an exact hit into the memory.

## The real difference of the arms

The difference of the arms is **not** "it learned morphology against it did not". There is exactly one difference:

- **the right-hand arm receives the belonging to a family**, a one in the coordinate of its family; on the eight known forms the added channel takes **2 different values**;
- **the left-hand arm receives one number, the size of the family**, divided by 4; both families deliberately contain four forms each, therefore this number equals 1.0 for **all** eight forms and takes **1 different value**.

That is, the left channel physically does not contain information about the belonging, and the comparison measures **the fitness of a supplied feature of belonging against one number of the family size** for this retrieval. This is exactly the admissible conclusion of the experiment.

## What is preserved and what is narrowed

**Preserved** (the positive result of the memory is not cancelled):

- the training really happened: cold 0 of 6 in both arms, after the lessons the controls of the training are 2 of 2 in both;
- the right-hand arm gives 4 of 4 with two different answers, and the outcome does not depend on the rule of resolving a tie;
- the left-hand arm gives exactly 2 of 4: this is precisely the ceiling of a constant answer with one different answer, that is, it is not a distinction;
- the conclusion "a feature of belonging to a family is more useful than one number of the family size for this retrieval" stays true and measured.

**Narrowed**:

- "4 of 4" is a retrieval with the use of a family mark **given in advance** and not an independent morphological ability;
- the field `genuine_generalisation_correct` means only "right and without an exact hit into the memory". The absence of an exact hit does **not** replace a check that the reference is absent in all the inputs. This field must not be presented as an independent morphological ability;
- the heading and the wordings of the report about "unseen forms" are read under a condition: the forms were not seen **in the lessons**, but their family was given out **in the input table**.

## What this analysis does not do

It **does not assign a new learning goal on morphology** and cannot widen it covertly. A statement about an independent mastering of morphology will require separately designed lessons, an exam and a learner for which the reference cannot be read from the input table, or an independent producer of features without access to the reference of the exam. This is a separate work with its own passport and budget.

It also does not deny the benefit of supplied features: a supplied feature is a lawful input, and a measurement of its fitness stays a useful result.

## How to reproduce this

The scripts and the run logs: [the folder of the evidence of the work](../../../../_runners/R29-AUDIT-R45-attempt-0001/). The control is computed by `recheck-P23-P26-P28.py` (the audit script, without changes) and `r5-given-family-baseline.py` (the control over all panels, the origin of the mark and the difference of the channels). Both only read the saved data and check the fingerprint of the source before the count.
