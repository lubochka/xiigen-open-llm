# The candidate of a transfer into the main code: to read the expression body of a method (experiment 83)

Experiment 83 "the expression body of a method turns into emptiness" (the passport P83-PRIMARY-01,
the subcase P83.1, the check profile D02, the recognition of the structure and of the roles of code
in C#). The run: `experiments-v2/RP01-MICRO/P8301/results/attempt-0001`, the outcome
`COMPLETED`, the training `VALID_FOR_NAMED_UNIT`, the hypothesis
`SUPPORTED_FOR_NAMED_METRIC`, self-checks with a mismatch 0.

The main code is NOT changed by this file. This is a proposal for a decision of the owner
of the project.

---

## 1. What exactly to change

File: `12.SemanticCompiler/Prediction/MethodKnn.cs`.

### The first half: the set of features (lines 137–151). It moves the accuracy.

Now in the absence of a block body an early exit with an empty
set happens (lines 140–141), and the expression body is not read at all:

```csharp
    private static HashSet<string> ExtractKindBag(MethodDeclarationSyntax method)
    {
        var bag = new HashSet<string>(StringComparer.Ordinal);
        if (method.Body is null)
            return bag;

        foreach (var node in method.Body.DescendantNodes())
```

The proposed edit: when there is no block body but there is an expression body, to read
its subtree together with the expression itself; when there is neither the one nor the other,
to return an empty set as before.

```csharp
    private static HashSet<string> ExtractKindBag(MethodDeclarationSyntax method)
    {
        var bag = new HashSet<string>(StringComparer.Ordinal);

        // The nodes of the body of a method. A method written in one line through an arrow
        // has no block body but has an expression body: its subtree is exactly what
        // the method does, therefore it is read together with the expression itself.
        // A real declaration without a body (an abstract one, a declaration in
        // an interface, an external one) has neither a block nor an expression, and an empty
        // set is honest for it.
        IEnumerable<SyntaxNode> nodes;
        if (method.Body is not null)
            nodes = method.Body.DescendantNodes();
        else if (method.ExpressionBody is not null)
            nodes = method.ExpressionBody.Expression.DescendantNodesAndSelf();
        else
            return bag;

        foreach (var node in nodes)
```

### The second half: the packing of the signature (lines 122–134). For a human being, not for the accuracy.

Now the conditional access to the block body (line 125) together with `?? []`
(line 131) gives an empty list, and line 132 puts in a word-stub, that
is, the signature of a one-liner looks like `fn Task<int> M() [Empty]`. The same
edit turns it into `fn Task<int> M() [Await Call]`.

By a number: the edit of this half **does not move a single answer**. The panel 4 beyond the budget
ran the arm with the edit ONLY in the set of features and with the product
signature: the examination 4 of 4, that is, exactly as with the full arm B. The reason is in
the code: the choice of a neighbour reads only the set of features (line 265), there is no signature in
the distance. So the second half is needed for people and for the debugging output and not for
the accuracy, and it may be transferred or not transferred independently.

### A WARNING TO THE EXECUTOR OF THE TRANSFER: these two lines must not be made the same as each other

In the text of the replacement the block path reads the subtree **without the node itself**
(`method.Body.DescendantNodes()`), and the path of the expression body the subtree **together with
the expression itself** (`method.ExpressionBody.Expression.DescendantNodesAndSelf()`).
This asymmetry is a bearing detail and not a carelessness. A future executor
will easily "align" the two lines for the sake of beauty and silently break the whole edit.

**Why for a block body the node itself is not read.** The node of a block carries no meaning:
it is curly brackets. It is measured: the set of features of the block twin
`{ return await R(); }` equals `Await, Call, Ret`: **three real features and not
a single "block"**, although the body is exactly the node of a block. So it must be.

**Why for an expression body it is obligatory to read the expression itself.** In a one-liner
the expression IS the content of the method. It is measured in this run: in arm B
the asynchronous one-liner `=> await R()` gives `Await, Call`, and the ordinary
one-liner `=> Calc()` gives `Call`. The whole difference between two different kinds
of methods is exactly one feature of awaiting, and it comes from the expression itself:
in `await R()` there is only one node of awaiting, the root one.

**What will happen if they are made the same.** This is a conclusion from the measured sets and the product
rule of throwing out names (lines 176–179 throw out `IdentifierName` and
`ArgumentList` as "?") and not a separate measurement:

| If the subtree is read WITHOUT the expression itself | Set of features | Consequence |
|---|---|---|
| `=> await R()` | `Call` | **exactly the same set that is measured for the ordinary one-liner**: two different kinds of methods are indistinguishable again, the tie removed by the edit returns |
| `=> Calc()` | **empty** | the own node of the call is the only source of a feature, the rest is thrown out; the one-liner returns to the original defect entirely |

That is, without the reading of the expression itself the edit **loses its meaning entirely and not
partially**: one one-liner becomes empty again, and the second merges with
the first. Both lines must be transferred exactly in the form in which they are written above,
and in the code this paragraph must be kept next to them as a comment.

---

## 2. What the admission by the criterion of the owner is grounded by

The criterion of the owner: any actually measured useful improvement in
a valid training comparison is a success on its own axis.

### The measured accuracy, at the two settings separately

| Setting | Measure | Arm A (as now) | Arm B (with the edit) | Change |
|---|---|---:|---:|---|
| **One neighbour**, 4 training pairs (the setting of the card) | the examination, 4 cases | 3 | **4** | +1 case, +25 percentage points |
| **One neighbour**, 4 pairs | control questions on the training methods, 4 cases | 3 | **4** | +1 case |
| **Five neighbours** (as in the product), **24 pairs** against 5 neighbours | the examination, 4 cases | 3 | **4** | +1 case, +25 percentage points |
| **Five neighbours**, 24 pairs | control questions, 24 cases | 18 | **24** | +6 cases, from 75 % to 100 % |
| **Five neighbours**, 24 pairs | purity of the neighbourhood (the share of right ones among the five nearest) | 0.750 | **1.000** | +0.250 |
| **Five neighbours**, 24 pairs | ties where an arbitrary cut of an equidistant group decides the answer | 2 | **0** | −2 |

The improvement is noticeably greater than five per cent and is preserved at the production
number of neighbours when the volume of the training exceeds this number. This is exactly the answer to
the main objection: the advantage is proved not only on the toy setting
"one neighbour, four pairs".

Separately and honestly: with **five neighbours on the volume of the card** (4 pairs are fewer than 5
neighbours) both arms give 2 of 4, and the difference disappears structurally: the selection takes
the whole table, the votes are divided 2:2, the tie is resolved alphabetically. On such a volume
this factor cannot be measured in principle, and this is not an argument against the edit.

### The control of degeneration

The constant answer "mixed" is 2 of 4; the constant answer "asynchronous" 2 of 4;
a cold memory that was taught nothing answers with a constant "mixed", 2 of 4
(lines 261–262). With one neighbour arm A exceeds a constant answer **by
one case**, arm B **by two**. Moreover, the only case of arm A is won by
the order of the insertion of the pairs: panel 3, beyond the budget, presents the same files in the reverse
order, and the question won turns over (the score remains 3 of 4, another question
becomes the right one). Arm B gives 4 of 4 with both orders.

### An obvious logical error of the diagnostics is the second, independent reason of the admission

The distance function over the sets of features (lines 275–283) contains two halves
of one defect: a separate branch "both sets are empty → the distance is zero"
(lines 277–278) and the general formula (lines 280–282), where the intersection with an empty
set equals zero and the union equals the size of the non-empty one, that is,
the distance becomes exactly one. The measured consequences:

| Pair of methods | Arm A | Arm B |
|---|---:|---:|
| an asynchronous one-liner ↔ its own block twin in meaning | **1.000, the maximum** | 0.333 |
| an asynchronous one-liner ↔ an abstract method without a body | **0.000, a perfect match** | 1.000 |
| an asynchronous one-liner ↔ a declaration of a method in an interface | **0.000** | 1.000 |
| an asynchronous one-liner ↔ an external method without a body | **0.000** | 1.000 |
| an asynchronous one-liner ↔ an ordinary one-liner of another kind | **0.000** | 0.500 |

A one-line method is at the same time maximally far from every real method,
including its own twin in meaning, and perfectly close to any method without a block
body, whatever it may be. This is an error of the diagnostics and not a lack of features.

### The production reachability

| What | Address | Value |
|---|---|---|
| The mechanism is switched on by default | `12.SemanticCompiler/SemanticCompilerOptions.cs` line 18 | `UseMethodKnn = true` |
| The admission threshold of the training | `12.SemanticCompiler/SemanticCompilerFacade.cs` line 196 | not fewer than 4 neighbouring pairs |
| The admission threshold of the answer | in the same place, line 370 | not fewer than 4 pairs are trained |
| What is taken as the question | in the same place, line 377 | the last method of the source |
| The number of neighbours in the product | in the same place, lines 45–46 | 5 |

The edit touches a path that is switched on by default and not an experimental branch.

### The deteriorations

No lost cases are measured in any panel: there is not a single question where
arm A answers rightly and arm B wrongly, neither with one neighbour, nor with five,
nor on the volume of the card, nor on the volume of 24 pairs. The purity of the neighbourhood and the number
of deciding ties of arm B are better. The increase of the work is the processor time: arm B
additionally descends into the subtree of the expression body, and only in methods without
a block body with an expression body present (4 methods of 12 in the set
of the card); for all the other methods the path of the code is byte for byte the same. The time,
the processor time, the bytes allocated and the peak of the memory are **not measured** in this
run; the reason is in the table of measurements next to this (`metrics.json`): the card directly
forbids adding a warm-up and repetitions beyond its own counters, and a single
extraction over a line of about a hundred characters lies below the limit of the resolution of a one-time
measurement, and a number there would be noise passed off as a measurement.

---

## 3. The remainder that is NOT closed by this transfer

The rule "both sets are empty, the distance is zero" (lines 277–278) remains as it is.
Therefore after the transfer **the real declarations without a body lie as before at a zero
distance to each other and maximally far from every real method**:
an abstract method, a declaration of a method in an interface, an external method. It is measured:
in arm B all three give an empty set of features and the kind "simple", the distance between
any two of them is zero, the distance to any real method is one.

For them "there are no features" is an honest description: such a declaration really
has no body. Therefore this rule must not be touched without a separate measurement: it is unclear
which is better, to consider two declarations without a body perfectly alike or to introduce a feature of its own
for the absence of a body. **This is a separate question that is not measured and not
a part of this transfer.**

---

## 4. The risk of the transfer, in a separate line

**The edit changes not only what is answered but also what is learned.**

The product function of the kind of a method names an empty set of features "simple"
(lines 307–308). So now a one-liner that stands in the place of **THE TARGET** of a training
pair is trained as "simple"; after the edit it will get its real kind,
"asynchronous", "mixed" and so on. It is measured on the panel of the edges: the asynchronous
one-liner has the kind "simple" in arm A and "asynchronous" in arm B.

In the set of the card all the second methods of the files are block ones, therefore the risk
is **not covered** by this measurement: the difference of the arms came here only from the side of the question and not from
the side of the target. This is recorded as a limit of the conclusion.

**The next experiment, executable without conjecture:** a panel where a one-liner stands
as THE TARGET of a training pair: training files of the kind "a block method, then
a one-line method", and with the same product function of the kind of a method it is measured how
the learned labels of the targets and the answers change. The card of this experiment is created by the documentation
session, not by the executor.

---

## What this candidate proves and what it does not

It is proved: with one neighbour and with five neighbours with a volume of 24 pairs the reading
of the expression body raises the accuracy of the named measure by one case of four,
removes all the ties that decide the answer, raises the purity of the neighbourhood from 0.750 to
1.000 and corrects both halves of the two-sided defect of the distance. All the numbers are
from one run, recorded next to this.

It is not proved and not measured: the behaviour at a real project volume and
diversity of the forms of methods; the influence on the learned labels of the targets; the cost in
seconds and bytes; the behaviour of the rule "both are empty, zero"; the influence on other
consumers of the mechanism. It is not declared that the set compiles: the parser builds
a syntax tree, the calls `R()` and `Calc()` are not defined anywhere.
