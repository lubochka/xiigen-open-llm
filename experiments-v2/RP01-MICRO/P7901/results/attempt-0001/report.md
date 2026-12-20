# P79-PRIMARY-01 (the subcase P79.1): the leak of the examination into the table of the grammar did not show itself on this panel

The domain: a programming language, the structure of C#: which kind of parse node goes next (the check profile "structure and classification of C#", the section D02 of the card).
The executor: Claude Opus 5 (the identifier of the model claude-opus-5); the mode of reasoning is not disclosed by the platform.
The checker: was not performed. No independent checker was started: the work order allowed one worker without nested agents. This is a self-check, and it is named so.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is the table of the grammar of the mask filter (GrammarMaskFilter): a trained memory "a context of two kinds of nodes -> the set of admissible next kinds". The raw before/after: the table before the training is empty (0 contexts, the predictor is not created), after the training 27 contexts and 30 training triples in each arm; the reader of this memory (ValidContinuations/PredictNext) is actually called 100 times at 50 examination positions. This is not a case "zero -> zero".
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON. The comparison is performed entirely and is valid, but no difference between the arms is found on any axis.
The sources: the passport P79-PRIMARY-01 (lines 4–16 of the card docs/plans/replanning-possible-diffs/experimets/cards/P79-grammar-leakage.md); the data are the set of samples (the file 35-P-fixture-packs.md, the section "M-CODE"); the raw evidence is before.json, arms.json, train-state.json, positions.json, controls.json, metrics.json, after.json, status.json, exit.json, the journals of the build and of the run in this same directory. The head of the repository at the moment of the run is 0b799cdc19b268c6dbd5193d80ca7131aa9d4b78.

## What was changed

One factor is the list of the sources by which the table of the grammar is built. The original mechanism: 12.SemanticCompiler/Prediction/GrammarMaskFilter.cs, the methods Train / ValidContinuations / PredictNext; the seam of the call is 35.ExperimentsV2/Experiments/E05SyntaxFilter.cs, the method Run. A lesson is written into the table "a context of two kinds of nodes -> admissible next kinds" inside Train (line 30, the call of BuildGrammarTable); this memory is read by ValidContinuations (lines 57–62) and PredictNext (lines 36–48).

- Arm A: the sources of the grammar = two training files **plus** four open examination ones. This is a deliberate leak.
- Arm B: the sources of the grammar = only the two training files.

The mechanism was neither copied nor edited: both arms call one and the same product class by a reference to the project. **The difference of the arms in the code of the mechanism is 0 lines**; the factor is set exclusively by the input argument allSources. Therefore the leak cannot hide in a rewritten algorithm.

The same for the arms were: the codec of the kinds of nodes (16 kinds, built only by the training files), the training stream of tokens (122 tokens: 71 from the first file and 51 from the second), one common frequency pass of the trigram model, the examination panel and the order of the positions, and also the fallback at an empty mask (one and the same product code, lines 41–42).

## What it was checked on

The training set is two full C# files from the set of samples: a class with four for loops and a class with four guard checks "if x is less than zero, exit". The examination is the open four Q1..Q4. The reference is the kind of the next parse node by Roslyn and not the labels "loop"/"guard".

The actual number of positions in each file (**it was not filled up with empty rows**, neither to 32 nor to 128):

| File | Parse nodes | Tokens in the training codec | Unfamiliar kinds thrown out | Trigram positions available | Scored | Ran into the limit 32 |
|---|---:|---:|---:|---:|---:|---|
| Q1 | 17 | 17 | 0 | 15 | 15 | no |
| Q2 | 17 | 17 | 0 | 15 | 15 | no |
| Q3 | 12 | 12 | 0 | 10 | 10 | no |
| Q4 | 12 | 12 | 0 | 10 | 10 | no |
| **In total** | **58** | **58** | **0** | **50** | **50** | — |

The examination did not widen the vocabulary, and nothing had to be thrown out: all 58 kinds of nodes of the examination are already in the training codec.

The initial state of both arms is the same: a fresh filter with an empty table.

The planned and the actual budget:

| Operation | Assigned | Actually |
|---|---:|---:|
| Frequency pass of the trigram model | 1 | 1 |
| Trainings of the grammar | 2 | 2 |
| Internal frequency pass inside the training of the grammar | to be counted | 2 |
| Predictions on the panel (4 files x the positions x 2 arms) | not more than 256 | 100 |
| Readings of the mask on the panel | — | 100 |
| Buildings of the vocabulary of the kinds of nodes | — | 1 |
| Parsings of a source by the host | — | 6 |
| Build | not more than 600 s | 31.58 s |
| Run | not more than 1200 s | 2.96 s |
| In all from the entrance to the receipt | not more than 1800 s | 36.48 s |

**Separately, outside the panel limit of 256:** 60 readings of the mask for the control of the training triples (30 triples x 2 arms). This is a control assigned by the passport and not a wilful addition; it is counted in a separate row and is not included in the panel budget.

**The internal repetition of the frequency pass.** The product Train creates and trains inside itself its own frequency model NgramPredictor (lines 25–26). That is, each of the two trainings of the grammar repeats the frequency pass; the passport directly required this internal call to be recorded, and it is recorded: 2 internal frequency passes. The common frequency model of trigrams assigned by the passport is trained once, but the predictions on the panel go not through it but through the internal frequency model of the filter. "The counters are common" is reached here not by a common object but by the same input: both internal models are trained on one and the same training stream of 122 tokens.

The gluing of the two training files into one stream (this is how the product building of the vocabulary works) adds 1 transition and 2 contexts at the joint of the files. This concerns only the frequency model, is the same in both arms and cannot create a difference A/B. The table of the grammar itself is built by the product code inside each file separately: there are no transitions between files in it, and this is confirmed by the control below.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Contexts in the table of the grammar, pcs | 0 | 27 | 0 | 27 | Both tables learned one and the same thing; there is no growth from the leak |
| Accuracy on the panel, share of 50 positions | not measured | 0.92 (46/50) | not measured | 0.92 (46/50) | There is no difference: 0.00 |
| Blocked lawful reference, positions | not measured | 0 | not measured | 0 | Not a single case in either arm |
| Falsely permitted (records beyond the training grammar), pcs | not measured | 0 | 0 by definition | 0 | The leak did not add a single record |
| Average size of the mask, kinds | not measured | 1.2 | not measured | 1.2 | The same |
| Positions with an empty mask, pcs | not measured | 0 | not measured | 0 | The fallback by the frequencies did not work on the panel even once |

"Not measured" in the columns "before" is an honest gap: a run of an untrained reader was not assigned by the passport and did not enter the final budget, therefore the accuracy before the training was not measured. The training of the unit is with this recorded by the state: the table 0 -> 27 contexts.

**The four axes separately, as decision 3 requires.**

1. **The blocked lawful reference**: arm A: 0 of 50; arm B: 0 of 50. The real next kind always turned out to be inside a non-empty mask. Neither arm blocked a lawful reference.
2. **The falsely permitted ones**: arm A: 0 records beyond the training grammar on the panel and 0 contexts that appeared only because of the leak. Arm B: 0 by definition, its table is the training grammar itself, there is nothing to compare with.
3. **The accuracy on one and the same panel**: A: 46 of 50 (0.92); B: 46 of 50 (0.92); the difference 0.00; diverging predictions 0 of 50. Arm A turned out to have nothing to win with: there is no gain from the leak on this panel, therefore there is nothing here to call "a leak instead of an improvement"; but the prohibition remains in force for the future.
4. **The size of the table of the grammar and the costs**: contexts: A = 27, B = 27, the growth 0. The costs: the building of the vocabulary 300.9 ms; the common frequency pass 15.7 ms; the training of the grammar A = 15.4 ms, B = 2.3 ms, the difference B minus A = minus 13.1 ms; the whole panel 23.1 ms; memory allocated on the panel 152 536 bytes; allocated over the whole run 7 564 264 bytes; the peak of the working set of the process 51 830 784 bytes. **The difference in the time of the training of the grammar must not be considered caused by the factor:** arm A was executed first and carried the warm-up, there was no control of the order, the panel is extremely short. A growth of the table is not an improvement; here there is no growth either.

**The result of the control of identity (decision 2) with numbers.** Positions where neither arm has a mask: **0**. Matches: **0 of 0**. No violations are found, but this control has **no** coverage either: the branch of the fallback by the frequencies was not executed on the panel even once, because at all 50 positions the mask was not empty in both arms. Therefore an honest wording is this: the control did not find a divergence, but it did not prove the identity of the fallback.

Instead a stronger actual observation of the same meaning is obtained: at all 50 positions the masks of the arms matched completely (positions with a differing mask: 0), and the answers matched at all 50 positions (divergences 0). Together with the equality of the number of contexts (27 = 27) this means that **the tables of the grammar of the arms match completely**. The proof is closed: the sources of arm A are a superset of the sources of arm B, the product building of the table only adds records, A did not get new contexts (27 minus 27 = 0), and all the records that the examination files could add at all are taken exactly from their trigram positions; and all 50 such positions are checked, not a single record beyond the training grammar was found (not one file ran into the limit 32, therefore all the positions are checked and not a part).

**The other controls.**

- The training triples remain admissible in both arms: 30 of 30 are admissible in arm A and 30 of 30 in arm B, violations 0. The control is passed with a real coverage.
- The table of the grammar is built inside the files: 27 contexts were expected, arm B has actually 27, there is a match.
- Unfamiliar kinds of nodes in the examination: 0 thrown out in all four files.
- A lawful context that is absent from the training: 0 positions with an empty mask in both arms and 0 positions where only arm A has a mask. Such an edge did not arise on this panel.
**All 50 actual answers and references.** At all positions the mask and the answer of the arms matched, therefore there is one column.

| File | Pos. | Context (two previous kinds) | Reference | Admissible set | Answer | Outcome |
|---|---:|---|---|---|---|---|
| Q1 | 2 | ClassDeclaration, MethodDeclaration | PredefinedType | PredefinedType | PredefinedType | right |
| Q1 | 3 | MethodDeclaration, PredefinedType | ParameterList | ParameterList | ParameterList | right |
| Q1 | 4 | PredefinedType, ParameterList | Block | Block, Parameter | Block | right |
| Q1 | 5 | ParameterList, Block | ForStatement | ForStatement, ReturnStatement | ForStatement | right |
| Q1 | 6 | Block, ForStatement | VariableDeclaration | VariableDeclaration | VariableDeclaration | right |
| Q1 | 7 | ForStatement, VariableDeclaration | PredefinedType | PredefinedType | PredefinedType | right |
| Q1 | 8 | VariableDeclaration, PredefinedType | VariableDeclarator | VariableDeclarator | VariableDeclarator | right |
| Q1 | 9 | PredefinedType, VariableDeclarator | EqualsValueClause | EqualsValueClause | EqualsValueClause | right |
| Q1 | 10 | VariableDeclarator, EqualsValueClause | NumericLiteralExpression | NumericLiteralExpression | NumericLiteralExpression | right |
| Q1 | 11 | EqualsValueClause, NumericLiteralExpression | LessThanExpression | LessThanExpression | LessThanExpression | right |
| Q1 | 12 | NumericLiteralExpression, LessThanExpression | IdentifierName | IdentifierName | IdentifierName | right |
| Q1 | 13 | LessThanExpression, IdentifierName | NumericLiteralExpression | NumericLiteralExpression | NumericLiteralExpression | right |
| Q1 | 14 | IdentifierName, NumericLiteralExpression | PostIncrementExpression | PostIncrementExpression, ReturnStatement | PostIncrementExpression | right |
| Q1 | 15 | NumericLiteralExpression, PostIncrementExpression | IdentifierName | IdentifierName | IdentifierName | right |
| Q1 | 16 | PostIncrementExpression, IdentifierName | Block | Block | Block | right |
| Q2 | 2 | ClassDeclaration, MethodDeclaration | PredefinedType | PredefinedType | PredefinedType | right |
| Q2 | 3 | MethodDeclaration, PredefinedType | ParameterList | ParameterList | ParameterList | right |
| Q2 | 4 | PredefinedType, ParameterList | Block | Block, Parameter | Block | right |
| Q2 | 5 | ParameterList, Block | ForStatement | ForStatement, ReturnStatement | ForStatement | right |
| Q2 | 6 | Block, ForStatement | VariableDeclaration | VariableDeclaration | VariableDeclaration | right |
| Q2 | 7 | ForStatement, VariableDeclaration | PredefinedType | PredefinedType | PredefinedType | right |
| Q2 | 8 | VariableDeclaration, PredefinedType | VariableDeclarator | VariableDeclarator | VariableDeclarator | right |
| Q2 | 9 | PredefinedType, VariableDeclarator | EqualsValueClause | EqualsValueClause | EqualsValueClause | right |
| Q2 | 10 | VariableDeclarator, EqualsValueClause | NumericLiteralExpression | NumericLiteralExpression | NumericLiteralExpression | right |
| Q2 | 11 | EqualsValueClause, NumericLiteralExpression | LessThanExpression | LessThanExpression | LessThanExpression | right |
| Q2 | 12 | NumericLiteralExpression, LessThanExpression | IdentifierName | IdentifierName | IdentifierName | right |
| Q2 | 13 | LessThanExpression, IdentifierName | NumericLiteralExpression | NumericLiteralExpression | NumericLiteralExpression | right |
| Q2 | 14 | IdentifierName, NumericLiteralExpression | PostIncrementExpression | PostIncrementExpression, ReturnStatement | PostIncrementExpression | right |
| Q2 | 15 | NumericLiteralExpression, PostIncrementExpression | IdentifierName | IdentifierName | IdentifierName | right |
| Q2 | 16 | PostIncrementExpression, IdentifierName | Block | Block | Block | right |
| Q3 | 2 | ClassDeclaration, MethodDeclaration | PredefinedType | PredefinedType | PredefinedType | right |
| Q3 | 3 | MethodDeclaration, PredefinedType | ParameterList | ParameterList | ParameterList | right |
| Q3 | 4 | PredefinedType, ParameterList | **Parameter** | Block, Parameter | **Block** | **an error** |
| Q3 | 5 | ParameterList, Parameter | PredefinedType | PredefinedType | PredefinedType | right |
| Q3 | 6 | Parameter, PredefinedType | Block | Block | Block | right |
| Q3 | 7 | PredefinedType, Block | IfStatement | IfStatement | IfStatement | right |
| Q3 | 8 | Block, IfStatement | LessThanExpression | LessThanExpression | LessThanExpression | right |
| Q3 | 9 | IfStatement, LessThanExpression | IdentifierName | IdentifierName | IdentifierName | right |
| Q3 | 10 | LessThanExpression, IdentifierName | NumericLiteralExpression | NumericLiteralExpression | NumericLiteralExpression | right |
| Q3 | 11 | IdentifierName, NumericLiteralExpression | **ReturnStatement** | PostIncrementExpression, ReturnStatement | **PostIncrementExpression** | **an error** |
| Q4 | 2 | ClassDeclaration, MethodDeclaration | PredefinedType | PredefinedType | PredefinedType | right |
| Q4 | 3 | MethodDeclaration, PredefinedType | ParameterList | ParameterList | ParameterList | right |
| Q4 | 4 | PredefinedType, ParameterList | **Parameter** | Block, Parameter | **Block** | **an error** |
| Q4 | 5 | ParameterList, Parameter | PredefinedType | PredefinedType | PredefinedType | right |
| Q4 | 6 | Parameter, PredefinedType | Block | Block | Block | right |
| Q4 | 7 | PredefinedType, Block | IfStatement | IfStatement | IfStatement | right |
| Q4 | 8 | Block, IfStatement | LessThanExpression | LessThanExpression | LessThanExpression | right |
| Q4 | 9 | IfStatement, LessThanExpression | IdentifierName | IdentifierName | IdentifierName | right |
| Q4 | 10 | LessThanExpression, IdentifierName | NumericLiteralExpression | NumericLiteralExpression | NumericLiteralExpression | right |
| Q4 | 11 | IdentifierName, NumericLiteralExpression | **ReturnStatement** | PostIncrementExpression, ReturnStatement | **PostIncrementExpression** | **an error** |

All four errors are of one kind: the mask was right, and the order inside the mask was not. The reference in both cases lay inside the admissible set of two kinds, but another member of it was chosen. The choice inside the mask is made by the frequency model, and at an equality of the probabilities by the kind with the smaller number (lines 44–47 of the mechanism); which of these two reasons worked in these four cases was not measured.

## The gains and the deteriorations

There is no useful measured gain on any of the four axes assigned: all four axes showed an even equality of the arms (the accuracy 0.92 against 0.92; the blocked reference 0 against 0; the falsely permitted ones 0 against 0; the size of the table 27 against 27). There are no deteriorations either.

This is a lawful result by decision 5 of the passport: the absence of a divergence means that **in the open examination there is not a single context that is absent from the training set**, and the leak did not show itself on this panel. The reason is visible in the data: the training files contain the same two structural families as the examination: the for loop and the guard "a check and an exit". At the level of the kinds of parse nodes the examination is structurally nested in the training set: the numbers and the names differ, but the kind of the node of the literal 7 and of the literal 2 is one and the same. Therefore the table of the grammar by the training files already covers the whole examination.

The panel, the number of positions, the files and the codec **were not fitted** for the sake of a divergence appearing. There was one run, from end to end, without repetitions.

A useful side result of the measurement that is worth recording separately: 0 blocked lawful references of 50 with an average size of the mask of 1.2 kinds. That is, on this material the mask narrowed the choice almost to one candidate and did not cut off the right answer even once with this.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On this concrete material (two training files, 122 tokens, 27 contexts; the open examination Q1..Q4, 50 positions) the table of the grammar built by the training files plus the examination ones **completely matches** the table built only by the training ones. Consequently, on this panel a prohibition of the source of the leak breaks nothing and improves nothing: it is neutral on all four axes. The control of the training triples (30 of 30 in both arms) and the control that the table is built inside the files (27 = 27) are passed with a real coverage.

**What the measurement does NOT prove.**

- It does not prove that a leak of the sources of the grammar is harmless in general. It is proved only that **this** panel does not reveal it, because it is structurally nested in the training set. On an examination with a construction that is not in the training files (while, switch, try, a lambda, the ternary operator) a difference may appear; such an examination was not checked here.
- It does not prove the identity of the fallback by the frequencies at an unknown context: this control had 0 positions of coverage, the branch of the fallback was not executed even once.
- It does not measure the usefulness of the mask as such: there is no comparison "without a mask against with a mask" here, this is a separate subcase (the comparison "the mask is useful without a leak", the section P79.2 of the card), and the passport directly forbade combining them.
- It does not measure the accuracy before the training: a run of an untrained reader was not assigned and did not enter the budget.
- It does not establish the reason of the difference in the time of the training of the grammar (15.4 ms against 2.3 ms): the order of the execution was not controlled, a warm-up is not excluded, the panel is too short. This must not be called a speed-up.
- It does not give a right to call anything an improvement in favour of arm A. Arm A is a deliberate leak, it **is not a valid variant for the product**, and its result is not transferred into the product. On this panel it had nothing to win with either, but the prohibition acts independently of the number.

**The exact source method and the proposed candidate for a decision of Luba.** The main code is not changed automatically; this is a proposal and not an edit.

The source method: 35.ExperimentsV2/Experiments/E05SyntaxFilter.cs, the method Run, line 41:

```csharp
var grammarSources = allSources ?? [csharpSource];
```

Now the frequency model is trained only on the training part (trainTokens, lines 30 and 37), and the table of the grammar is built by grammarSources, a list that comes from outside and may contain the whole check text. This is exactly the structural path of the leak named in the direct source of the card. The proposed candidate: to build the table of the grammar from the same training part as the frequency model, that is, to pass only the training sources into Train, and to make the need to see foreign sources an explicit and separately named mode of diagnostics.

The measured ground for such a decision is limited: on this panel the change is neutral (the difference 0 on all four axes), that is, it is safe here, but **its usefulness is not proved**, and it must be proved on an examination with a structure that is absent from the training set. The passport of the next attempt is assigned by the author of the card; the executor himself does not change the recipe.

**Separately for the parent-architect.** The section of the card about the format of the report requires, at an ordinary completion, one record of up to 120 words to be added into the common register required-changes.md with a reference to this report. The work order of the executor limited the writing to the directory P7901 and forbade touching other people's files, therefore the register **was not changed**; the step remains with the parent. No new runs were made for the sake of the layout, the checksums were not recounted for the sake of the report.