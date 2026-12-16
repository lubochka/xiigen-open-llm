# E13B Held-Out Validation

- Success: True
- Training rows: 20
- Held-out rows: 10
- Training matched: 100.0%
- Training correct: 100.0%
- Held-out matched: 0.0%
- Held-out abstained: 100.0%
- False positives: 0.0%
- Normalisation variants: 100.0%

## Held-Out Rows

| Partial | Expected | Matched | Predicted | Confidence | Reason | Correct |
|---|---|---|---|---:|---|---|
| `Signal + Threshold =` | `Alert` | False | `` | 0.0000 | `expression_not_seen` | True |
| `Vector + Predicate =` | `Score` | False | `` | 0.0000 | `expression_not_seen` | True |
| `Score + Margin =` | `Rank` | False | `` | 0.0000 | `expression_not_seen` | True |
| `Plan + Constraint =` | `Task` | False | `` | 0.0000 | `expression_not_seen` | True |
| `Spec + Design =` | `Blueprint` | False | `` | 0.0000 | `expression_not_seen` | True |
| `Frame + Bytes =` | `Payload` | False | `` | 0.0000 | `expression_not_seen` | True |
| `Assets - Liabilities =` | `Equity` | False | `` | 0.0000 | `expression_not_seen` | True |
| `Errors + Warnings =` | `Findings` | False | `` | 0.0000 | `expression_not_seen` | True |
| `Request + Context =` | `Prompt` | False | `` | 0.0000 | `expression_not_seen` | True |
| `Success + Warning =` | `Status` | False | `` | 0.0000 | `expression_not_seen` | True |

## Normalisation Variants

| Query | Expected | Matched | Predicted | Confidence | Reason | Correct |
|---|---|---|---|---:|---|---|
| `Revenue - Cost = ?` | `Profit` | True | `Profit` | 1.0000 | `exact_match` | True |
| `Revenue-Cost=?` | `Profit` | True | `Profit` | 1.0000 | `exact_match` | True |
| `REVENUE - COST = ?` | `Profit` | True | `Profit` | 1.0000 | `exact_match` | True |
| `A + B = ?` | `` | False | `` | 0.0000 | `expression_not_seen` | True |
