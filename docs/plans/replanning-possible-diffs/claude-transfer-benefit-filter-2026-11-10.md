# Benefit filter by the owner's rule: which transfer goes next (10 November 2026)

Author: the parent architect (Claude Opus 5). Method: reading the transfer registry
`fixes-based-on-experiments/01-registry.md`: the work rows and their sections of
measured benefit. Nothing was launched.

**What this note is and what it is not.** This is a classification of already
measured numbers by the owner's rule, so that the next work order for a transfer
is chosen not by eye. This is **not an admission to transfer**, **not an acceptance** and **not**
**a claim that the mechanism works**. The admission for each row remains with its
own section of the registry, and the acceptance with the personal check of the architect against
the primary sources.

## The owner's rule by which I classify

The first priority is one of two grounds:

1. a significant improvement in some indicator **without a significant**
   **deterioration in others**, where processor time is excluded: even a large
   increase of time is not counted as a hindrance;
2. the correction of an obvious logical error of diagnostics, saving or
   restoring right answers.

"Significant" means more than five percent.

The second priority is a small gain (more than zero and not more than five percent)
without significant deteriorations, especially in accuracy, training time, memory,
disk, speed of restoration and speed of writing.

## What was read

Six work rows of the registry, from the twenty-third to the twenty-eighth, and their
sections of measured benefit. This is not a census of the whole registry: a full census of the
open rows remains separate work.

Raw counters over the registry rows that carry a work identifier: twenty rows
say "finish the addressed acceptance", twenty-three say "skip", sixteen
carry my note of personal acceptance. A reservation about these numbers: the work identifier
occurs in the file one hundred twenty-four times, because the registry keeps more than
one table for the same work items, therefore these are counters over rows with an
identifier, not the number of different work items.

## Classification table

| Row | What it corrects | Measured gain | Measured deteriorations | Verdict of the filter | What hinders right now |
|---|---|---|---|---|---|
| 24. A mandatory word is checked as a whole (`FIX-P56`) | A part of a word was taken for the required whole term, and a foreign answer was output | Main panel 3 of 4 → 4 of 4 (+33.33 %); edge 2 of 4 → 4 of 4 (+100 %); false acceptance 1 → 0 | None. Training memory 41 808 → 39 416 bytes, that is, 5.72 % LESS; controls and coverage 4 of 4 without change | **First priority on BOTH grounds** | Ordinary reachability is not proven: the real signature differs from the copy. This is exactly the assigned remainder of the row |
| 28. The search uses the statistics of its own trained corpus (`EVID-P115-ACCEPTANCE`) | The corpus statistics were recomputed for each candidate instead of an immutable snapshot with a version check | Warm stem extractions 156 → 4 (−97.44 %); allocated memory 159 344 → 28 336 bytes (−82.22 %) | Accuracy did not change: 2 of 4 → 2 of 4. The retained memory of the snapshot itself is not measured by arm; the time on four queries is not qualified | **First priority on the first ground** (a large gain in memory with unchanged accuracy) | The assigned remainder is not yet closed: keep the distinction of an empty and a missing output before computing the fingerprint, and check the authenticity of the ordinary trained unit |
| 25. The full key also checks the proximity of the source (`FIX-P62`) | An answer was output on an irrelevant partial match | Component 1 of 3 → 3 of 3 (+200 %); foreign answers 2 → 0; correct refusal on the unknown 0 → 1 | The resources of the arms are NOT measured separately; the time difference is mixed with the warm-up | **First priority on the second ground** (an obvious logical error of the right answers); a numerical gate cannot be claimed | Two of three ordinary branches bypass the checked memory; the resource boundary must be measured in the assigned area |
| 23. The choice of learned phrases covers the whole source text (`FIX-P54-PHRASE-COVERAGE`) | A long first phrase ate a word, and the mandatory word was lost | Panel 3 of 4 → 4 of 4 (+33.33 %); coverage of the main query 2 of 3 → 3 of 3 words | Allocated memory 19 336 → 33 872 bytes (+75.18 %): **for the rejected prototype**; for the installed planner the expense is not measured at all | A general transfer is **not admitted** by the registry; only the named qualification is admitted | In work right now: the expense of the installed planner is being measured and the restoration is being closed |
| 26. A verified contrast reaches training (`FIX-P65`) | A confirmed contrast pair did not pass admission into memory | Ordinary consumer 2 of 3 → 3 of 3 (+50 %); there are no lost right rows | The number of entries doubled: pairs 3 → 6, exact entries 1 → 2 (+100 %); bytes and retained memory are NOT measured, and the registry directly says that this price must not be declared as not exceeding five percent | **Does not pass the filter** without a measurement of the price | This is not a correction of a reading error but a change of the admission policy, therefore the second ground does not apply. First measure the price |
| 27. The transition address contains the current action (`R34-CA`) | A cache address without the current action made different states collide | Control 8 of 12 → 12 of 12 (+50 %); destructive collisions 4 → 0 | The number of unique addresses 4 → 8 (+100 %): the price of state; bytes and stable time are not qualified | The second ground is applicable (destructive collisions), but the price is significant and not qualified | The transfer is proven for a narrow experimental cache, not for any product dispatcher |

## The order that follows from this

After the twenty-third row is closed and accepted, the next work order
for a transfer is **the twenty-fourth row** ("a mandatory word is checked as a whole"): this is
the only one of those read that has both a significant
gain in accuracy, and the absence of measured deteriorations, and the correction of an obvious
logical reading error, and on top of that a reduction of the training memory expense.

Then **the twenty-eighth** (a large measured gain in memory with
unchanged accuracy), then **the twenty-fifth** (an obvious logical error of the
right answers, but the resource boundary must be measured).

The twenty-sixth and the twenty-seventh do not go into a work order before their price is measured.

## What this note does not prove

Not a single training, not a single run, not a single build. The numbers in the table are the
numbers that are already written in the transfer registry; I did not re-measure them and
did not recount them independently. The correctness of the mechanisms themselves, their reachability from the
ordinary product path and the greenness of any checks are not claimed by this
note. The classification may change if a measurement of the price for the
twenty-sixth or the twenty-seventh row shows otherwise.

## Addition of the same day: seven more rows were read (from the twenty-ninth to the thirty-fifth)

| Row | What it corrects | Measured gain | Measured deteriorations | Verdict of the filter |
|---|---|---|---|---|
| 29. The query dimension matches the trained index (`R31-QD`) | A query of another dimension got into the trained search and silently received the first answer | Correct refusal on an illegal query 0 of 1 → 1 of 1; the legal training 8 of 8 and exam 4 of 4 without change | Not a single one. The state size of 11 008 bytes does not change | **First priority on the second ground**; there are no measured deteriorations at all |
| 30. An answer of the memory does not remain a foreign mutable reference (`R31-OO`) | An outer change of the input data after training spoiled already learned answers | After the outer change 9 of 12 against 12 of 12 (+33.33 %); training 7 of 8 → 8 of 8, exam 2 of 4 → 4 of 4 | Observed time 1.9115 → 2.1502 ms (+12.49 %); memory is the same: 101 128 bytes for both | First priority on the second ground (an error of saving right answers) with a named price in time |
| 31. A full retraining re-encodes all lessons (`R31-RF`) | An incomplete recount after a change of the vocabulary lost two old answers | Old training 6 of 8 → 8 of 8 (+33.33 %); all rows 11 of 13 → 13 of 13 (+18.18 %) | Allocation in the re-encoding window +39 184 bytes (+145.43 %); time +19.90 % | The price is significant and named; it does not go into a work order before its qualification |
| 32. An empty query does not receive the label of the first lesson (`R32-DQ`) | A contentless query received the first label, which depended on the order of writing | Direct and reverse order 3 of 4 → 4 of 4 (+33.33 %) each; three legal controls are preserved | Its own resource price is NOT established (not measured, rather than worsened) | First priority on the second ground; the price must be measured in the assigned area |
| 33. The formula memory explicitly refuses on a miss (`R32-EX`) | A memory of known pairs with an explicit refusal on an unknown formula | Cold memory 0 of 10; after training 8 of 8 known and 2 correct refusals; a constant answer gives 2 of 8 | Generalization to new formulas is not checked; the price of a separate transfer is not measured | Not a candidate now: there is no independent comparative check of the new refusal |
| 34. Votes are divided by the neighbours actually found (`P35`) | The majority threshold was compared with the requested number of neighbours, although fewer were found, and one real learned vote was lost | 2 of 3 → 3 of 3 (+50 %); the case of one neighbour is acquired, none lost; training bytes are the same | Allocation on reading 6 128 → 9 584 bytes (+56.40 %): the registry itself says that this violates the unconditional admission by five percent | The price is significant and named; it does not go into a work order before its qualification |
| 35. An unfit row does not leave half a training (`FIX-P53-BATCH-JSON`) | A damaged batch managed to partially write a lesson | Illegally added entries 5 → 0, lessons 1 → 0; preservation of the previous state | Allocation on a legal batch 481 264 → 535 136 bytes (+11.19 %) | **Already accepted**: the registry says "skip, keep the accepted part" and names the commit. This is exactly the transfer that I confirmed at the acceptance of the fifty-third row of the experiment queue |

**A reconciliation of two carriers, made along the way.** The transfer registry for the thirty-fifth
row already recorded that the transfer is accepted, and named the commit. The index of the queue
of experiments for the fifty-third row was silent about this: exactly this is what I added
with my note. After the edit both carriers say one and the same thing; there is no longer a divergence
between them on this transfer.

## The order after thirteen rows read

First, those where there is a gain and **not a single measured deterioration**:
the twenty-fourth (a mandatory word as a whole; the training memory even fell by
5.72 %) and the twenty-ninth (the query dimension; the state size does not change).

Then the twenty-eighth: a large measured gain in memory (−82.22 %) with
unchanged accuracy.

Then those where the owner's ground exists, while the price is either small or not measured:
the thirtieth (time +12.49 %), the thirty-second (the price is not established),
the twenty-fifth (resources not measured).

Do not go into a work order before the price is measured or qualified: the twenty-third (in work
right now), the twenty-sixth, the twenty-seventh, the thirty-first, the
thirty-fourth. Not a candidate now: the thirty-third. Already accepted: the thirty-fifth.

The other open rows of the registry are not classified by this note.

## Second addition of the same day: rows from the thirty-sixth to the thirty-eighth

| Row | Status in the registry | What it corrects | Measured gain | Measured deteriorations | Verdict of the filter |
|---|---|---|---|---|---|
| 36. The translation keeps the negation of the source (`FIX-P55-SOURCE-POLARITY`) | skip, keep the accepted part | A saved pair with the opposite sign of the source passed as suitable | Ordinary path 3 of 4 → 4 of 4 (+33.33 %); component 1 of 4 → 4 of 4 (+300 %); training controls 3 of 3 preserved | Resources were taken for the whole process, not by arm | Not a candidate now: the registry keeps the row closed, a repeat only on a new regression |
| 37. Stopping by convergence is reachable for both trainers (`RF10`) | finish the addressed acceptance | Two different diseases of observation were mixed: a too short horizon and an unreachable strict threshold | Accuracy was NOT measured at all for this work | No measured deteriorations | The owner's ground exists for **diagnostics**: with a budget of fewer than three intervals a triggering is never possible, and with a threshold of zero the condition "the difference is less than zero" is unreachable. There is no price. The value is the correctness of diagnostics, not the accuracy of the product |
| 38. Distinguish a scientific zero from an unfit measurement (`124-S02`) | finish the addressed acceptance | The process could end with a success code regardless of the negative control; the original attempt made fifty-one reads with a limit of fifty | Accuracy does not change: training 8 of 8 and exam 4 of 4 are the same in both arms; a repair of the measurer does not add right answers | No measured deteriorations | The owner's ground exists for **diagnostics**. The historical fifty-one of fifty remains unaccepted, and it must not be turned into fifty by a recount |

**What this adds to the order.** The thirty-seventh and the thirty-eighth rows are
cheap candidates on the owner's second ground: obvious logical errors of
diagnostics, without a single measured deterioration. They do not add accuracy
to the product and this must be said directly, but they make honest the very measure by which
we measure everything else, therefore their place is right after the twenty-fourth and the
twenty-ninth.

In total sixteen rows of the transfer registry are read and classified: from
the twenty-third to the thirty-eighth. The other open rows are not
classified.

## Third addition of the same day: I CORRECT MY DENOMINATOR and classify eleven more rows

### First my error, because it changes the picture

Above I wrote about "the open rows of the registry", relying on the count of rows carrying the
instruction "finish the addressed acceptance". **This denominator is wrong, and I**
**withdraw it.** A recount by the registry itself:

- different work rows in the registry: **48**;
- the instructions in the action column form **not two families, but at least six**:
  "do the named remainder": 33 hits, "suspended": 17, "skip": 15,
  "finish the addressed acceptance": 12, "do only the narrow slice": 2,
  "do the named repair": 2, plus the single ones "fix the loss of the distinction of answers",
  "keep the accepted and skip", "reconcile the saved",
  "bring the named binding to completion", "do the assigned repair of the file" and
  "waits for the decision of the owner".

The sum of hits is greater than forty-eight because the registry keeps more than one table
for the same work items, and my count went over rows with a work identifier, not over
different work items. **The largest active family is "do the named remainder" (33),**
**not the one that I counted (12).** So the remainder of the classification
is larger than I wrote before, not smaller. I say this directly, because an
understated remainder is more dangerous than an honestly large one.

### Eleven rows classified in addition now

All eleven carry the instruction "finish the addressed acceptance" and were not analysed
earlier in this note.

| Row | What it corrects | Measured gain | Measured deteriorations | Verdict of the filter |
|---|---|---|---|---|
| 16. The wiki trainer prepares the features once per training (`FIX-WC`) | The features of a lesson were prepared anew at each access | Allocations 1 321 440 → 150 656 bytes (**−88.60 %**); time 23.22 → 10.54 ms (−54.62 %); answers in both arms 0 of 4 → 4 of 4 | **Not a single one.** State 59 834 → 59 834 bytes, answers and confidences matched | **First priority, the largest clean gain of all those read** |
| 11. A missing merge does not copy the whole fragment (`FIX-BPE`) | In the absence of a merge the whole fragment was copied | Allocations: documentation 3 904 664 → 1 126 744 bytes (**−71.14 %**); second direction 2 892 824 → 893 656 (**−69.11 %**); the text is restored exactly 4 of 4 in both profiles | None. The same parser state was learned | **First priority.** Reservation: the numerical ground is taken from a saved summary of former experiments, not from a fresh run: the class of evidence is weaker |
| 4. The hierarchical lesson contains the right last target (`FIX-HCL`) | The last target of the hierarchical lesson was wrong | Accuracy 10 of 16 → 16 of 16 (+37.5 percentage points); with the reading permuted 4 of 16 → 16 of 16 (+75 percentage points) | **None.** In both arms the state is 448 bytes, training allocations 4 552, reading 39 408: the tables match to the byte | **First priority on both grounds; the strongest form of evidence: the resource numbers are identical** |
| 3. Names of languages and technologies are the same at writing and at search (`FIX-KR`) | Writing and reading used different names, and what was learned was not found | Accuracy 2 of 4 → 4 of 4 (50 % → 100 %); refusals to find what was learned 2 → 0 | **None.** State 426 → 426 bytes | **First priority on both grounds** |
| 2. The chosen route is given its own learned plan (`FIX-IM`) | The chosen route was given back the text of ANOTHER route | Accuracy 2 of 3 → 3 of 3 (+33.33 percentage points); positive queries 1 of 2 → 2 of 2 | **None.** The negative control is preserved, state 3 801 → 3 801 bytes | **First priority on both grounds** |
| 7. Causal attention does not compute the forbidden half (`FIX-CS`) | The forbidden half of the attention matrix was computed | Score cells 7 056 → 3 696 (**−47.62 %**); time 110.36 → 85.30 ms (−22.71 %) | **None.** Allocations of 13 642 776 bytes and processor time of 93.75 ms are the same; the state matched; accuracy 2 of 4 → 2 of 4 without change | **First priority on the first ground** (a gain in work done with identical memory) |
| 10. The permutation of the attention axes is done directly (`FIX-ATS`) | The permutation went through an extra copy | Allocations 13 640 016 → 12 457 296 bytes (**−8.67 %**) | **None.** Logits and weights matched, four identical updates, the optimizer state is the same | **First priority on the first ground** |
| 6. The logits of the fixed reference model are computed once (`FIX-LC`) | The logits of the reference model were recomputed at each access | Allocations 7 331 104 632 → 6 010 567 464 bytes (**−18.01 %**, that is 1.3 gigabytes) | None measured. Losses, preferences and reads are equal; the held-out exam and free generation were NOT measured | **First priority on the first ground** |
| 8. The reduction over the last axis is done directly (`FIX-RRD`) | The reduction did not go over the last axis | Allocations 13 640 016 → 12 984 816 bytes (−4.80 %); time 156.51 → 105.92 ms (−32.32 %) | None. The state is the same, four updates, identical weights | **Second priority**: the memory gain is less than five percent, that is, small by your scale; the time gain is large |
| 19. The snapshot of the router does not issue a permission to itself (`124-S03`) | A saved admission flag could permit a launch with an unfit score | There is no training comparison: an admission is not the accuracy of an answer | The frequency of such snapshots and the resource price are NOT measured | **The ground for diagnostics exists, there is no measured price.** The former checks with a constantly good admission did not catch this error |
| 20. Both loads check the threshold before changing the state (`124-S06`) | One entry rejected a score of 0.1, while the import accepted it with fit references | There is no accuracy comparison: 0.1 and 0.75 are admission values | Performance is not measured | **The ground of saving and restoring right answers exists.** The registry honestly says that this is a reachable divergence of the contract, not an established historical case |

### The final order over all twenty-seven classified rows

**First: there is a gain, there is not a single measured deterioration** (in decreasing
strength of evidence): the sixteenth (memory −88.60 %, the state identical), the fourth
(accuracy +37.5 and +75 percentage points, all three resource numbers identical), the eleventh
(memory −71 % and −69 %), the third (accuracy 50 → 100 %), the second (the foreign answer
corrected), the seventh (work −47.62 % with identical memory), the
twenty-fourth (accuracy +33 and +100 %, the training memory even falls), the twenty-ninth
(a correct refusal appeared, the state size does not change), the tenth (memory
−8.67 %), the sixth (memory −18.01 %).

**Second: a small gain without deteriorations:** the eighth (memory −4.80 %).

**Third: a ground in diagnostics or in saving answers, no price measured:**
the thirty-seventh, the thirty-eighth, the nineteenth, the twentieth, the thirty-second,
the twenty-fifth.

**Do not go into a work order until the price is qualified:** the twenty-third (in work
right now), the twenty-sixth (doubling of entries), the thirty-first (memory
+145.43 % in the re-encoding window), the thirty-fourth (reading +56.40 %).

**Not candidates now:** the thirty-third (no independent comparison),
the twenty-seventh and the thirty-sixth (the registry keeps them closed), the thirty-fifth
(already accepted).

**An amendment to the former text of this note:** the twenty-eighth row I earlier
called a candidate of the queue. Its instruction is "fix the loss of the distinction of answers",
that is, a separate family, not "finish the addressed acceptance". In substance it is
active work, but putting it into the acceptance queue is wrong.

### What remains unclassified

The largest family is "do the named remainder", 33 hits. This one I did not
classify at all. This is the real remainder of the debt, and it is larger than I
wrote in the first part of this note.

---

## The architect's decision of the same day: which denominator governs the admission by memory expense

I promised to make this decision openly, so that it does not pass unnoticed. I decide it
myself: this is an architectural choice, not a product, legal or budget one, and
a standing requirement orders not to hand such questions to the owner.

### The question

The installed phrase composition planner is measured for memory expense for the first time, and
the measurement has **three different denominators**:

| Denominator | Number | What it compares |
|---|---|---|
| Isolated comparison of the two assemblers | 9 248 against 1 344 bytes, **plus 588.1 %** | the planner against the former assembler on one and the same set of reads |
| Dense input | 4 656 against 224 bytes, **plus 1 978.57 %** | the same on an artificially dense string |
| Share of the whole product read | 239 488 bytes for six rows, the share of the planner **about 3.3 %** | how much the planner adds to the real product path |

The owner's threshold is five percent. The first two numbers exceed the threshold many times over,
the third is below the threshold. On the choice of the denominator it depends whether the transfer is admitted or
rejected.

### The decision

**The third denominator governs: the share of the whole product read.** The transfer is
admitted by the owner's filter as "a small deterioration, below the threshold", and this is
recorded exactly so, not as "there are no deteriorations".

### Why exactly it, and not the first two

The first and the second numbers compare the planner with **the former assembler, which cannot**
**do what is required**: it takes only one-word correspondences. A ratio to a
less capable base measures not a deterioration of the product, but **the price of a new capability**.
If such a ratio is taken as a measure of deterioration, then any new
capability automatically becomes a regression, and the owner's filter stops
distinguishing "it got worse" and "something appeared that did not exist".

The owner's filter lists memory next to accuracy, training time, disk
and speed of restoration: these are parameters of **the product in the form in which the owner meets**
**them**, not indicators of a micro-comparison of one helper. Therefore
the real product path serves as the denominator.

The decisive additional fact: the transfer **already stands in the product** (commit of 1 November),
and it stands there **in a different form** than in the prototype of the experiment: dynamic
programming with one best path per point instead of enumeration. The prototype paid
with memory for storing all finished variants and was admitted by its own author to be more expensive
by about three quarters; the installed form does not do this by construction.
So it is the installed form that is qualified, and it is cheaper than the prototype.

### Rejected paths and why

1. **Accept the isolated ratio (588 %) and reject the transfer.** Rejected:
   a comparison with an incapable base, see above. In addition, the registry in its decision column
   directly admits this transfer.
2. **Accept the dense ratio (1 978 %) and reject the transfer.** Rejected for
   the same reason, plus the dense input is an artificial worst case, which the
   product path does not create.
3. **Declare the parameter inapplicable and keep silent.** Rejected directly: this
   hides the measured price, and a hidden price is more dangerous than a named one.

### What this decision does NOT claim, and the conditions for refuting it

The share of 3.3 percent is declared in the evidence as **a lower estimate**: the numerator does not include the
nine-word call of the planner, which the product does not make, and this
shortfall pulls the share up, not down. Only 1.7 percentage points separate it from the threshold.
Therefore the admission holds **without a margin**, and I name three
conditions under any of which it is cancelled and the row returns to the queue:

1. a measurement of the product read on a realistic mix of rows gives a share of
   **five percent or higher**;
2. the nine-word path of the planner turns out to be reachable from the product;
3. a change of the version of the runtime shifts the bytes (the expense depends on the implementation
   of collections and strings, and the threshold in the checks is set with a twofold margin exactly
   for this reason).

None of the three is observed now. The first is not measured: this is the honest boundary of the
decision, not a proven margin.

---

## Fourth addition: I WITHDRAW ALL MY FORMER NUMBERS and give the real map of the transfer queue

### First the error, and it was of one breed twice in a row

In the third addition I "corrected" my denominator and named new numbers: 48
work rows, at least six families of instructions, 33 hits for the largest one.
**These numbers are wrong too, and I withdraw them.** The cause is not arithmetic, but the
measurer: I searched in lowercase letters for a phrase that is written in the registry in
CAPITALS. The search gave zero, I took zero for absence and recounted from a
retelling instead of the verbatim line.

This is **the third time during the shift** that an unverified measurer gave me a false zero:
first a search by lines did not find a phrase broken over two lines; then a dot
in the pattern counted a byte instead of a Cyrillic letter; now the letter case. I have the rule
recorded, but I followed it only after a failure. Therefore below each number
is taken by a verbatim search and re-checked on a known answer.

### The real structure of the transfer registry

The registry contains **130 rows with data** and **121 different stable work**
**names**. The instructions in the action column form **seven** active families, and
not six and not two:

| Instruction in the action column | Rows | Accepted personally | Remains |
|---|---|---|---|
| «ДЕЛАТЬ НАЗВАННЫЙ ОСТАТОК» (DO THE NAMED REMAINDER) | 35 | 12 | **23** |
| «ЗАКОНЧИТЬ АДРЕСНУЮ ПРИЁМКУ» (FINISH THE ADDRESSED ACCEPTANCE) | 20 | 0 | **20** |
| «ПРОПУСТИТЬ: ПРИНЯТУЮ ЧАСТЬ СОХРАНИТЬ» (SKIP: KEEP THE ACCEPTED PART) | 20 | 0 | 20 (NOT needed to execute) |
| «СВЕРИТЬ СОХРАНЁННОЕ» (RECONCILE THE SAVED) | 4 | 0 | 4 |
| «ДЕЛАТЬ ТОЛЬКО УЗКИЙ СРЕЗ» (DO ONLY THE NARROW SLICE) | 3 | 1 | 2 |
| «ДЕЛАТЬ НАЗВАННЫЙ РЕМОНТ» (DO THE NAMED REPAIR) | 2 | 0 | 2 |
| «ЖДЁТ РЕШЕНИЯ ВЛАДЕЛЬЦА» (WAITS FOR THE OWNER'S DECISION) | 2 | 0 | 2 |
| **Total** | **86** | **13** | **73** |

### Hence the main number for the first item of your task

Of the 73 remaining rows **twenty carry the instruction "skip"**: in their area
the acceptance is already saved, and a repeat is possible only on a concrete new regression.
So the real executable transfer queue is **53 rows**, not 73 and not 48.

Of them, the two largest groups:

- **23 rows "do the named remainder"**: work that is not yet in the product;
- **20 rows "finish the addressed acceptance"**: work for which the registry directly
  says «**Механизм реализован**» (**The mechanism is implemented**), and it remains to close the acceptance of the named
  gap. Not one of the twenty is accepted yet.

This is an important distinction, which was not in my former parts. The second group is not
a transfer of code, but **a proof of what is already transferred**. For it the benefit filter is
applied differently: the gain is already in the product, and the question is not "whether to admit",
but "by what it is confirmed".

### Three different instructions for rows that I earlier considered identical

I checked six rows verbatim, and they parted into three fates:

| Row | Instruction | What this means in practice |
|---|---|---|
| 16. The wiki trainer prepares the features once (`FIX-WC`) | «ЗАКОНЧИТЬ АДРЕСНУЮ ПРИЁМКУ» (FINISH THE ADDRESSED ACCEPTANCE) | The mechanism is **already in the product**: the preparation of the features is called once per lesson before the loop of eighteen epochs. It remains to close the ordinary reading of the trained and restored state through the internal evaluation path, without disabling the public barrier. Verdict of the registry: "admit the optimization, **first queue**" |
| A mandatory word is checked as a whole (`FIX-P56`) | «ЗАКОНЧИТЬ АДРЕСНУЮ ПРИЁМКУ» (FINISH THE ADDRESSED ACCEPTANCE) | The mechanism is also already in the product: the requirement is read by the canonical signature and checked by whole words. It remains to close the ordinary loading path for a whole word. It is said directly: "do not change the threshold for the sake of passing" |
| The features of a question are prepared once (`FIX-PQ`) | «ПРОПУСТИТЬ» (SKIP) | The acceptance in the area is saved; there is no need to execute |
| The lessons of one file use its parse (`FIX-AST`) | «ПРОПУСТИТЬ» (SKIP) | The same |
| Repeated fragments are counted by weight (`FIX-BW`) | «ПРОПУСТИТЬ» (SKIP) | The same. Separately recorded: the ratio of allocations **does not mean** a processor speed-up |
| An incomplete batch does not erase the memory (`FIX-KHE`) | «ПРОПУСТИТЬ» (SKIP) | The same |

**An amendment to my first addition:** I put the sixteenth row first
in the queue as "the largest clean gain". Its gain is indeed
measured and is indeed the largest of those read: memory minus 88.60
percent with an identical state and answers zero of four against four of
four. But its instruction is **not** "transfer", but
"finish the acceptance of what is already transferred". The work order for it must be a work order for a proof, not for a
transfer of code, and I will draw it up exactly so.

### What remains unclassified after this part

Of the 53 executable rows, 27 from the first three parts of this note plus six above are analysed by the benefit filter.
About twenty rows remain, and most of them are in the
group "finish the addressed acceptance", for which I do not yet have measured
numbers: the registry gives the mechanism and the gap for them, but not the price.

---

## Fifth addition: what really hinders closing the most profitable transfer, and two amendments of mine

Preparing the work order for the row about the wiki trainer preparing the features once per lesson
(the largest measured gain: memory minus 88.60 percent with an identical
state), I checked its permitting conditions against the current tree and found two
errors of mine plus a real remainder of work.

### The first amendment: the permission to see internals from tests DOES exist in the project

I wrote above that there is no such permission anywhere in the repository. **This is wrong.**
The cause of the error is a truncation of the search output: the first to get into the results were extraneous paths
of historical snapshots, and I took them for everything.

The real number: the permission stands in **246** project files and in **230**
sources, including through an assembly attribute. The pattern has long been widely
established; the wiki project simply does not have it yet.

The card of this transfer permits adding it verbatim: a narrow
`InternalsVisibleTo` for the wiki project, the same in both arms of the comparison. And
the contract of checks and execution separately pins this as **a named exception**
to the rule about the absence of friend assemblies, for exactly three cards. That is,
the addition is permitted not by my decision, but by the plan.

### The second amendment: the reservation in the test file is NOT outdated

The existing test file of this transfer itself writes in its header that the parts
requiring the internal reading path, a passport and receipts **are not implemented**,
because they need a common harness "which is not in the repository yet".

I assumed that this was outdated, since the common evidence sink had appeared in the project and
nineteen test files use it. **The assumption was wrong.**
The evidence sink writes receipts: this is not that harness. The card requires something else:
a two-stage full-scale comparison through two launchers in PowerShell, with a
pinned data set and a passport.

A check against the repository itself (only tracked files, so as not to count
garbage):

| What the card requires | Present in the repository |
|---|---|
| launcher of the two-stage run | **0** |
| launcher of the comparison of two stages | **0** |
| directory of common test support | **0 files** |
| directory of experiment transfer | **0 files** |
| the main test named by the card | **0 occurrences** |
| the second file of compatibility checks | **0** |
| the pinned data set of this experiment | **0** |

There are only three pinned sets in the project, and none of them is this one.

### What follows from this for the work order, and this is not a refusal of the work

The card as a whole cannot be closed now: it requires building a common harness, and
this is separate and large work, and part of it runs into the prohibitions of the environment:
I am not permitted to launch third-party processes.

But **the registry does not require this**. Its instruction for this row says verbatim:
close the ordinary reading of the trained and restored state through the internal
evaluation path, do not disable the public barrier, and
**"check only the named gap by the card, not the whole original experiment"**.

So an executable work order exists and it is narrow: add the permitted narrow
`InternalsVisibleTo`, close the ordinary reading of the trained state through the
internal path, close the same reading after a cold restoration, and prove
that the public barrier stayed in place in doing so. The numbers of the gain are already measured
by the experiment, they do not need to be measured anew and the work order does not require it.

This is what I will send. And the fact that there is no common harness I record here separately, so that
nobody later takes the narrow work order for the closing of the whole card.

---

## ACCEPTANCE of the phrase coverage slice: ACCEPT. Five rounds of repair, five rounds of checking, and one defect was mine

The slice of qualifying the transfer "the choice of learned phrases covers the whole source text"
is accepted by my personal acceptance. The fifth round of independent checking returned
`REVIEW_ACCEPT`, and this is the first round of five without a blocking finding.

### How much this cost and what each round found

| Round | Findings | What exactly |
|---|---|---|
| first | **4** | carriage returns in the readings; a smoke threshold; three missing notes; a foreign overwrite of the readings |
| second | **2** | under the word "Proof" stood a log with a crash of the measurer instead of a result; the justification of the threshold margin stood backwards |
| third | **1** | the report claimed a reconciliation of numbers "before and after", which did not exist |
| fourth | **1** | **the product part of the repair was not published: the defect is mine** |
| fifth | **0 blocking** | two remarks on the acceptance step |

Each round found less than the previous one, and each found **something real**. Not one
was a ceremony.

### What proves the acceptance, and all of it against the published state

This is the main lesson of the slice, therefore I did the acceptance checks through the repository, not
against the disk:

| Check | Result at the head |
|---|---|
| ten lines about the class of the check in the code | present |
| the boundary by frequency in both documents | present |
| the heading "Verdict on the threshold" | exactly one, no double truth |
| fingerprint of the code without full-line comments | `9f14d7a4d79d374d`: equal to the one recorded in the evidence |
| declared test cases | 20 |
| unpublished for the slice | **0 files** |
| the readings did not change | 6 of 6 matched |

### What this slice proves

The transfer is installed in the product and qualified on two grounds. Restoration of
right answers: the panel three of four becomes four of four, a cold
load and an export-load give the same answers. The memory expense is measured for the first time, and
a separate decision about the denominator was made on it: the share of the whole
product read governs, about 3.3 percent, that is, below your threshold of five
percent, but **without a margin**, and three conditions of cancellation are named.

### What it does NOT prove, and this is recorded in the evidence directly

The memory expense threshold is **a fuse against a catastrophe, not a guard against**
**regression**, and **both** of its axes of blindness are named: by magnitude it does not catch growth
less than twofold (up to plus 99.98 percent passes green, including plus
fifty), by frequency it catches nothing that did not get into the majority of the seven
repeats, because the median is compared, that is, the fourth value of the series.
A full check of the test suite of the project was not done by this slice.

### Two remarks of the fifth round and what I do with them

**The first, not blocking: the restoration barrier has no named axis of blindness.**
The limits of the restoration are named, but only by area, not by the barrier itself:
the claim rests on a panel of four rows and a state of three phrases,
trained in one batch, therefore a loss of learned state not engaged
by these four rows would pass green. The checker says directly: not a single
published claim is false because of this: they are written narrowly and are correct.
I accept it as a named boundary and do not open one more round: this is the work of the next
slice on this ground, not a debt of this one.

**The second, and it is more important: the registry row refers past its own measurements.** In the column
"Deteriorations and limits" stand the numbers of **the rejected prototype**: allocations 19 336
→ 33 872 bytes, plus 75.18 percent, and not a single pointer to the measurement of
**the installed** planner, which this slice performed. The slice itself does not consider this
number its own and calls it foreign.

This is a real substitution of the carrier: a reader of the registry will conclude that the installed
transfer costs plus 75 percent of memory, whereas something else was measured and the decision about the
denominator was made separately. The checker tested the hypothesis that the same substitution
lives in the product code, and **refuted** it: the head comment of the planner
attributes the extra memory precisely to the former prototype.

The registry is your carrier, therefore I do not change the original wording. A work order is assigned
for **appending** a dated note under the row: that the numbers in the column refer to the
rejected prototype, which numbers were measured by this slice, and where the decision about the
denominator lies.

### What this acceptance does not close

The common harness of the card is not built. The full run of the test suite of the project goes on
separately and is not part of this acceptance. And separately: the run going on now
rewrites the published evidence of other work items: this is the fourth leg of the first
finding of the audit, it is recorded above on this board, and it has no relation
to this slice.

---

## A new candidate found by the acceptance of the wiki transfer: eleven empty epochs of eighteen

Nobody searched for this candidate: it came out of **a refuted prediction** of the
executor, and therefore it is more reliable than an ordinary guess.

### What was observed

Checking the sensitivity of the checks of the wiki features transfer, the executor ran
a mutation: he changed the number of training epochs from **eighteen to seventeen**. He
predicted that the confidences and the fingerprint of the state would change.

**The prediction did not come true.** Only the reconciliation of the bytes of the snapshot turned red; the confidences
did not change by a single trillionth.

### Why, and this is a measured fact, not a guess

The training of this model **converges in seven weight edits**: this is the published
number of the experiment itself. So the epochs from the eighth to the eighteenth are **empty passes**:
they read the data, compute the features, but no longer move the state.

Hence a direct consequence: **seventeen epochs give bit for bit the same state as**
**eighteen.** Checked by a run, not by reasoning.

### What this means for the first item of the task

Eleven empty passes of eighteen are **a price without return**. By your benefit
filter such a row is a candidate of the first queue on the ground
"a significant improvement in parameters without a significant deterioration in others": training time and
expense are reduced, while the state must remain identical, otherwise the mutation
would have turned red on the confidences, which did not happen.

### What I do NOT claim, and the limits here are narrow

1. **How many epochs are really needed is not measured.** Only
   seventeen is checked. From the fact that the training converges in seven edits it does not
   automatically follow that seven epochs are enough: a weight edit and an epoch are not one and the same
   thing, and the number of edits can depend on the order of the rows.
2. **The gain is not measured at all.** Nobody measured either the time or the memory expense with a smaller number of
   epochs: the mutation was made to check sensitivity, not to
   measure the gain.
3. **Claiming that eighteen epochs are needed is not allowed on this evidence**, but
   claiming the opposite without a measurement is not allowed either. Exactly one thing is proven: on these
   data seventeen and eighteen are indistinguishable bit for bit.
4. **This is not a registry row.** I do not assign it myself to the transfer queue: the registry is
   your carrier. I record it as a candidate with named limits, so that the finding is not
   lost.

### Which work order would close this

Measure the state and the expense with a decreasing number of epochs, for example eighteen,
seventeen, twelve, eight, seven; find the smallest at which the state is
still bit-for-bit identical, and measure the gain in time and memory exactly at it.
Write down the expectations before the run, otherwise the result will be fitted.
