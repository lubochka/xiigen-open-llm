# E09 — Patch: syntactic role instead of position
## Plan v1.0 · 35.ExperimentsV2

**This document does not concern XIIGen.**

---

## The problem in brief

Now the vector stores `PositionInParent=0`. This number means
"the first child of its parent". But the first child can be:
- the left side of an assignment (`A` in `A = B + F`)
- the first argument of a call (`x` in `Foo(x, y)`)
- the first element of an array (`1` in `new[] {1, 2, 3}`)

These are different **roles** — but the vector does not distinguish them.
K-NN considers them similar → the prediction is bad.

One field must be added: **SyntacticRole** — the named role
that the node plays in its parent.

---

## Role table (30 values, vocab=30)

```
 0  UNKNOWN           — no rule matched
 1  ASSIGNED_TO       — left side of an assignment: A in  A = B
 2  ASSIGNED_VALUE    — right side of an assignment: B in  A = B
 3  BINARY_LEFT       — left operand:               A in  A + B
 4  BINARY_RIGHT      — right operand:              B in  A + B
 5  CALLED_TARGET     — what is called:             Foo in  Foo(x)
 6  ARGUMENT          — argument of a call:          x in  Foo(x)
 7  IF_CONDITION      — condition:                  x>0 in  if(x>0)
 8  IF_THEN           — then body:                  {...} in  if(...) {...}
 9  IF_ELSE           — else body:                  {...} in  if(...) {} else {...}
10  RETURN_VALUE      — return value:                x in  return x
11  VAR_NAME          — variable name:               x in  int x = 5
12  VAR_INIT          — initial value:               5 in  int x = 5
13  MEMBER_TARGET     — object before the dot:      list in  list.Add(x)
14  MEMBER_NAME       — name after the dot:         Add in  list.Add(x)
15  METHOD_PARAM      — method parameter:            x in  void Foo(int x)
16  METHOD_BODY       — method body:                {...} in  void Foo() {...}
17  METHOD_RETURN_TYPE — return type:               int in  int Foo()
18  WHILE_CONDITION   — loop condition:             i<10 in  while(i<10)
19  WHILE_BODY        — loop body:                  {...} in  while(...) {...}
20  FOR_INIT          — for initialization:         int i=0 in  for(int i=0;...)
21  FOR_CONDITION     — for condition:              i<10 in  for(...;i<10;...)
22  FOR_INCREMENT     — for step:                   i++ in  for(...;...;i++)
23  FOR_BODY          — for body:                   {...} in  for(...) {...}
24  CAST_TYPE         — cast type:                  int in  (int)x
25  CAST_EXPRESSION   — what is cast:               x in  (int)x
26  LAMBDA_PARAM      — lambda parameter:           x in  x => x+1
27  LAMBDA_BODY       — lambda body:                x+1 in  x => x+1
28  ARRAY_ELEMENT     — array element:              1 in  new[]{1,2,3}
29  BLOCK_STATEMENT   — statement in a block:       return x; inside {}
```

---

## Step 1 — Add a field to `StructuralVector`

**File:** `35.ExperimentsV2/Infrastructure/StructuralVectorExtractor.cs`

In the `StructuralVector` record — add one field after `AstNodeType`:

```csharp
public readonly record struct StructuralVector
{
    public short AstNodeType      { get; init; }
    // ADD:
    public byte  SyntacticRole    { get; init; }  // role from the table above (0-29)
    // the other fields unchanged
    public short Parent1Type      { get; init; }
    public short Parent2Type      { get; init; }
    public short Parent3Type      { get; init; }
    public byte  PositionInParent { get; init; }
    public byte  SiblingCount     { get; init; }
    public byte  DepthInMethod    { get; init; }
    public byte  ScopeDepth       { get; init; }
    public short FileId           { get; init; }
    ...
}
```

In `DistanceTo` — add the role with the highest weight:

```csharp
public double DistanceTo(StructuralVector other) =>
    // ADD as the first line:
    (SyntacticRole    != other.SyntacticRole    ? 4.0 : 0) +  // new — the most important
    // existing fields — reduce the weight of PositionInParent:
    (Parent1Type      != other.Parent1Type      ? 2.0 : 0) +
    (AstNodeType      != other.AstNodeType      ? 2.0 : 0) +
    (Parent2Type      != other.Parent2Type      ? 1.5 : 0) +
    (Parent3Type      != other.Parent3Type      ? 1.0 : 0) +
    (PositionInParent != other.PositionInParent ? 0.3 : 0) +  // was 1.0 → now 0.3
    Math.Abs(ScopeDepth    - other.ScopeDepth)    * 0.3 +
    Math.Abs(DepthInMethod - other.DepthInMethod) * 0.2;
```

---

## Step 2 — Add `SyntacticRoleMapper.cs`

**New file:** `35.ExperimentsV2/Infrastructure/SyntacticRoleMapper.cs`

```csharp
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ExperimentsV2;

// SyntacticRoleMapper determines the role of a node in the compiler tree.
// Role = what exactly this node means for its parent:
// "left side of an assignment", "argument of a call", "if condition", etc.
// This is not the same as the parent type — two nodes of one type can play
// different roles (left and right operand of a Binary expression).
public static class SyntacticRoleMapper
{
    // Get the numeric identifier of the role of node in its parent.
    // Returns 0 (UNKNOWN) if the parent is unknown or no rule matched.
    public static byte GetRole(SyntaxNode node)
    {
        var parent = node.Parent;
        if (parent == null) return 0;

        switch (parent.Kind())
        {
            case SyntaxKind.SimpleAssignmentExpression:
            case SyntaxKind.AddAssignmentExpression:
            case SyntaxKind.SubtractAssignmentExpression:
            case SyntaxKind.MultiplyAssignmentExpression:
            {
                // AssignmentExpression: first child = left side, second = right side
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                return idx == 0 ? (byte)1   // ASSIGNED_TO
                     : idx == 1 ? (byte)2   // ASSIGNED_VALUE
                     : (byte)0;
            }

            case SyntaxKind.AddExpression:
            case SyntaxKind.SubtractExpression:
            case SyntaxKind.MultiplyExpression:
            case SyntaxKind.DivideExpression:
            case SyntaxKind.ModuloExpression:
            case SyntaxKind.EqualsExpression:
            case SyntaxKind.NotEqualsExpression:
            case SyntaxKind.LessThanExpression:
            case SyntaxKind.GreaterThanExpression:
            case SyntaxKind.LogicalAndExpression:
            case SyntaxKind.LogicalOrExpression:
            {
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                return idx == 0 ? (byte)3   // BINARY_LEFT
                     : idx == 1 ? (byte)4   // BINARY_RIGHT
                     : (byte)0;
            }

            case SyntaxKind.InvocationExpression:
            {
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                return idx == 0 ? (byte)5   // CALLED_TARGET
                     : (byte)6;             // ARGUMENT (ArgumentList)
            }

            case SyntaxKind.Argument:
                return 6;   // ARGUMENT

            case SyntaxKind.IfStatement:
            {
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                return idx == 0 ? (byte)7   // IF_CONDITION
                     : idx == 1 ? (byte)8   // IF_THEN
                     : (byte)9;             // IF_ELSE
            }

            case SyntaxKind.ReturnStatement:
                return 10;  // RETURN_VALUE

            case SyntaxKind.VariableDeclarator:
            {
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                return idx == 0 ? (byte)11  // VAR_NAME
                     : (byte)12;            // VAR_INIT
            }

            case SyntaxKind.MemberAccessExpression:
            {
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                return idx == 0 ? (byte)13  // MEMBER_TARGET
                     : (byte)14;            // MEMBER_NAME
            }

            case SyntaxKind.Parameter:
                return 15;  // METHOD_PARAM

            case SyntaxKind.MethodDeclaration:
            {
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                // The last child is usually the method body (Block)
                if (node.IsKind(SyntaxKind.Block)) return 16;      // METHOD_BODY
                if (idx == 0) return 17;                            // METHOD_RETURN_TYPE
                return 15;                                          // METHOD_PARAM
            }

            case SyntaxKind.WhileStatement:
            {
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                return idx == 0 ? (byte)18  // WHILE_CONDITION
                     : (byte)19;            // WHILE_BODY
            }

            case SyntaxKind.ForStatement:
            {
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                return idx == 0 ? (byte)20  // FOR_INIT
                     : idx == 1 ? (byte)21  // FOR_CONDITION
                     : idx == 2 ? (byte)22  // FOR_INCREMENT
                     : (byte)23;            // FOR_BODY
            }

            case SyntaxKind.CastExpression:
            {
                var children = parent.ChildNodes().ToList();
                int idx = children.IndexOf(node);
                return idx == 0 ? (byte)24  // CAST_TYPE
                     : (byte)25;            // CAST_EXPRESSION
            }

            case SyntaxKind.SimpleLambdaExpression:
            case SyntaxKind.ParenthesizedLambdaExpression:
            {
                if (node.IsKind(SyntaxKind.Parameter)) return 26;  // LAMBDA_PARAM
                return 27;                                          // LAMBDA_BODY
            }

            case SyntaxKind.ArrayInitializerExpression:
            case SyntaxKind.ImplicitArrayCreationExpression:
                return 28;  // ARRAY_ELEMENT

            case SyntaxKind.Block:
                return 29;  // BLOCK_STATEMENT
        }

        return 0; // UNKNOWN
    }
}
```

---

## Step 3 — Use the role in `StructuralVectorExtractor.Extract()`

In the method `Extract()` — add one line to fill `SyntacticRole`:

```csharp
public static StructuralVector Extract(SyntaxNode node, short fileId = 0)
{
    // ... existing code unchanged ...

    return new StructuralVector
    {
        AstNodeType      = NodeTypeId(node),
        // ADD:
        SyntacticRole    = SyntacticRoleMapper.GetRole(node),
        // the other fields unchanged:
        Parent1Type      = p1,
        Parent2Type      = p2,
        Parent3Type      = p3,
        PositionInParent = posInParent,
        SiblingCount     = siblingCount,
        DepthInMethod    = ...,
        ScopeDepth       = ...,
        FileId           = fileId
    };
}
```

---

## Step 4 — Build and run

**Build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

**Run E09:**
```csharp
runner.Run("E09", tier: 1);
```

**Expected output — it must improve compared with +3.1%:**
```
[E09] Tier 1 loading... 3 files, 6 468 chars.
[E09] Running...
OK top1_accuracy (up) baseline=0.337 enhanced=0.420 delta=+24.6% | PASSED
  -> .../E09-STRUCTURAL-KNN/results/run-YYYY-MM-DD-002.json
```

**What to look at in notes:**
```
tokens=968, k=5, baseAcc=33.7%, knnAcc=42.0%, avgDist=1.85
```

`avgDist` must fall (identical roles → the neighbours are closer).
`knnAcc` must grow (the right operand predicts the next node better).

**If delta is still < 5%:** add `ShouldScaleUp = avgDist > 1.5`
to move to Tier 2 automatically.

---

## Why this works the same way for code and text

In the code `A = B + F`:
- `A` has the role `ASSIGNED_TO`
- `B` has the role `BINARY_LEFT`
- `F` has the role `BINARY_RIGHT`

In the text «кот ловит мышь» (the cat catches the mouse):
- «кот» (cat) has the role `nsubj` (subject)
- «ловит» (catches) has the role `ROOT` (main verb)
- «мышь» (mouse) has the role `dobj` (direct object)

This is one and the same idea: **each element plays a named role**
**in the structure it belongs to**. K-NN works because
elements with the same role have similar neighbours —
the right operand most often leads to a bracket or a semicolon,
the direct object most often follows a verb.

For E08 (text) — SpaCy gives `dep_` labels (`nsubj`, `dobj`, `amod`...)
which play the same role as `SyntacticRole` here.
When E08 is run, it will be possible to compare how strong the improvement is,
and this will give the answer: is the principle of roles universal or specific to code.

---

*E09 Role Patch v1.0 · does not concern XIIGen*
