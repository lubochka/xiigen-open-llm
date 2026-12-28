# The candidate of a transfer from experiment 85 (the subcase P85.1): to return a lost responsibility by widening the contract of the return

The decision is taken by Luba. The main code is not changed by this document. The numbers are from the panels of this experiment, the setting is stated for each.

## 1. What exactly is broken, in one phrase

The predictor of the kind of the next method knows more about a method than it can say: its set of features is full, and the channel of the return is one string. Therefore an asynchronous method with a guard check comes to the consumer as "a guard", and the consumer does not learn that the method is asynchronous.

A proof by a direct display (the panel of the actual features, the setting of the card): the set of features of the next method of the training pair is `Await, Call, Expression, If, LessThan, NumericLiteral, Ret, SimpleMemberAccess`; the feature of awaiting **is** in the set; the priority label is **Guard**.

## 2. The defect sits in the contract of the return and not in the order of the checks, and this is a numerical assertion

The priority chain `CanonicalType` (`12.SemanticCompiler/Prediction/MethodKnn.cs:297-310`) returns the first match: error handling (the address 300) → a guard (the address 302) → a loop (the address 304) → awaiting (the address 306) → empty → mixed.

**A prohibition of a false mending.** Any rearrangement of this chain changes only which responsibility survives and does not change the number of the lost ones. It is measured on the edges of the card:

| Edge | Responsibilities in the set | Label | Hidden by one label |
|---|---:|---|---:|
| a loop + awaiting + a guard | 3 | Guard | **2** |
| the same plus error handling | 4 | ErrorHandling | **3** |

The hidden ones are always exactly "how many responsibilities minus one". If awaiting is raised higher, the guard will begin to be lost; if the guard is put first, error handling will be lost. **A rearrangement of the chain is not a mending of this defect, and the executor of the transfer has no right to close the row by a rearrangement.** A single channel of one string physically cannot carry two obligations.

## 3. What a real mending touches

| Role | Exact address | What the transfer does with it |
|---|---|---|
| The public record of the result (the owner of the contract) | `12.SemanticCompiler/Core/Core.cs:34-54`, the field `public string? PredictedNextMethodType { get; init; }`, the address **50** | a new field is **added** next to it; the old one remains as it is |
| The only live producer | `12.SemanticCompiler/SemanticCompilerFacade.cs:368` (the method `PredictNextMethodType`), the value at the address **162**, the record into the result at the address **175** | a second producer of the same form is **added** next to it |
| The algorithm | `MethodKnn.cs:297-310` (`CanonicalType`), `:259-272` (`Predict`) | `CanonicalType` **does not change**; a public output of the set is added next to it |

## 4. The proposed edit

**4.1. The record of the result**: `12.SemanticCompiler/Core/Core.cs`, right after the address 50, literally following the pattern of the neighbouring collection field at the address 47:

```csharp
    // Optional E13 composite obligations of the next method: the same kind bag,
    // reported without collapsing it to a single priority label. Ordinal-sorted,
    // no duplicates, never null; an empty list means "no obligations", which is
    // not the same as PredictedNextMethodType == null ("the route did not answer").
    public IReadOnlyList<string> PredictedNextMethodObligations { get; init; } = [];
```

The form is chosen literally following an already existing pattern: an optional collection field with the default value "empty", next to the old string field, which remains without changes. If the team prefers a set type, the default value will have to be set explicitly (`new HashSet<string>(StringComparer.Ordinal)`), because the short notation `[]` is not converted to `IReadOnlySet<string>`; the invariant "ordered by an ordinal comparison, without repetitions" must be kept in any case.

**4.2. The algorithm**: `MethodKnn.cs`, next to `CanonicalType`, a public method without early returns (it is exactly the absence of early returns that is the mending):

```csharp
    // Composite obligations of one kind bag. Unlike CanonicalType, this does not
    // return on the first match, so a bag carrying several obligations reports all
    // of them. CanonicalType stays unchanged and remains the answer for a consumer
    // whose contract needs exactly one priority class.
    public static IReadOnlyList<string> Obligations(HashSet<string> kinds)
    {
        var found = new List<string>(4);
        if (kinds.Contains("Try") || kinds.Contains("Catch")) found.Add("ErrorHandling");
        if (kinds.Contains("If") && kinds.Contains("Ret")) found.Add("Guard");
        if (kinds.Contains("ForEach") || kinds.Contains("For")) found.Add("Loop");
        if (kinds.Contains("Await")) found.Add("Async");
        found.Sort(StringComparer.Ordinal);
        return found;
    }
```

plus a public method of the prediction of the set with the same ranking as in `Predict` and with the same order of the pairs.

**4.3. The facade**: a second producer of the same form, with the same three conditions of admission as at the address 370 (the flag is on, the stack is C#, the training volume is not less than four pairs), which returns an empty list when the admission is closed, with the assignment next to the addresses 162 and 175.

## 5. An open decision that must be taken before the edit, and its measured price

From which neighbour to take the set of responsibilities:

| Rule | What is measured in this experiment | Consequence |
|---|---|---|
| **from the nearest pair** (the rule of the card, measured) | with one neighbour the label is always inside the set, 4 of 4; with five neighbours the label is **not** inside the set, **4 of 4 cases** | the channels may contradict each other |
| **from the group that won the vote** (not measured in this experiment) | was not measured | the label is inside the set by construction, a contradiction is impossible |

The numbers of the experiment support the second rule: at the live setting the first rule gives a contradiction in each case. I say directly: the second rule **was not checked** by this experiment, and this measurement is separate work before the transfer.

## 6. The old string field must remain. Five grounds, all numerical

1. **The old label did not become worse even once.** It is right 4 of 4 in both arms at the setting of the card and at the live admission threshold with one neighbour; not one label changed in any of the 8 verdicts (the self-check "the label diverged" 0, "the neighbour diverged" 0). There is no measured reason to remove the field.
2. **The consumer "only the priority class" is measurably right.** This is exactly the control of the card: its reference is one label, and it got 4 of 4 in both arms. A deletion of the string field would break a consumer that is proved to be right.
3. **The set cannot replace the label: the channels carry different things.** With five neighbours the label of the vote is `ErrorHandling`, and the set of the nearest neighbour is right; the disagreement is recorded in 4 cases of 4. A merging into one field would silently throw out one of the two answers.
4. **An empty set and "did not answer" are different things.** The edge "only unknown features": the set is empty, the label is `Mixed`. And with a training volume below four pairs the live route does not answer at all (`string?` = `null`). Two different "nothings" require two fields.
5. **The price of keeping it is zero, as measured.** Arm B has 0 superfluous responsibilities; the record of the result already contains two optional collection fields next to an optional string one (the addresses 44, 47 and 50), that is, a sample of their coexistence in this same contract already exists.

## 7. The check of the rightness of the design, the shortest one

An addition of an optional field with the default value "empty" cannot break a single existing reader. Hence the check:

**If the edit requires at least one existing test to be edited, the design is wrong and must be made again.**

All three reader files must remain untouched and green without a single edit. If the executor of the transfer found that an expectation in an existing test needs to be changed, then the executor changed the old field and did not add a new one: the contract is broken and not widened. New tests for the new field need to be added; the existing ones must not be changed.

## 8. The area affected, as a list

I searched over the whole tree and not only over one type of files. An honest correction: my first quick search gave "there are no readers"; **the full search refuted this conclusion**, there are readers; it was corrected before the publication.

| Who | Where | What will happen when the field is added | What would have happened if the type of the old field were changed |
|---|---|---|---|
| The declaration of the record | `12.SemanticCompiler/Core/Core.cs:50` | a new field appears next to it | a change of the type of a public contract |
| The only producer | `SemanticCompilerFacade.cs:368`, `:162`, `:175` | a second producer appears next to it | a change of the type of the return |
| Reader-test 1 | `Tests/E13E14FeatureFlagTests.cs:22`, `:33` (a check for "nothing"), `:58` (a check of belonging to the list of admissible labels) | **is not touched, remains green** | would cease to compile |
| Reader-test 2 | `Tests/MethodKnnAdmissionLearningTests.cs:165` (returns the label) | **is not touched** | would cease to compile |
| Reader-test 3 | `Tests/MethodKnnTargetScopeLearningTests.cs:208` (a comparison with the expected label) | **is not touched** | would cease to compile |
| Frozen copies of the record in past experiments | `35.ExperimentsV2/Experiments/Rp01Micro/KHE/Source/Core12.cs:50`; `experiments-v2/RP01-MICRO/MKSC01/Common/Core12.cs:50` | are not touched: these are separate copies; **it is forbidden to edit them** | are not affected but would diverge from the product |
| Documentation with a snapshot of this code | 7 files, including `docs/projects/12-semantic-compiler-legacy.md:180` | the snapshot is supplemented in the same slice | the snapshots would become outdated |
| Lists of the names of tests in saved runs | JSON receipts under `.kiro/xiigen-slices/work/results/.../ci-run-*` | do not read the field, need not be changed | the same |

**There are no live readers of the field outside the facade, which itself writes it.** The readers are exactly three files of tests, seven places. This is the surface of the second executor: I read them, did not edit them, and under the check from section 7 the executor of the transfer will not have to edit them.

## 9. What this candidate does NOT close

It neither closes nor worsens the second finding of this experiment, the even vote with five neighbours resolved alphabetically (`Predict`, the address 269): with four pairs, one pair per label, all four requests get `ErrorHandling`, and the old accuracy falls from 4 of 4 to 0 of 4 in both arms. This is an independent defect, it goes in a separate row of the work map. Until it is closed, the live label remains degenerate independently of whether the new field is added or not.

Nor does it introduce a real external consumer of composite responsibilities: the card directly says that there is no live consumer with such a contract. The field widens the contract for the future and measurably breaks nothing; the benefit for the product will come when a consumer appears that needs two obligations at the same time.
