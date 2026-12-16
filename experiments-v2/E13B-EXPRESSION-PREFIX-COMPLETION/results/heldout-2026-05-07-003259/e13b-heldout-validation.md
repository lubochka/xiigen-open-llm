# E13B Held-Out Validation

- Success: False
- Training rows: 20
- Held-out rows: 10
- Training top-1 accuracy: 100.0%
- Held-out top-1 accuracy: 0.0%
- Held-out average cosine gap: 0.6733
- Held-out knowledge-edge rate: 30.0%

## Held-Out Rows

| Partial | Expected | Predicted | Confidence | Knowledge Edge | Correct |
|---|---|---|---:|---|---|
| `Signal + Threshold =` | `Alert` | `Current` | 0.6172 | True | False |
| `Vector + Predicate =` | `Score` | `Charge` | 0.7423 | False | False |
| `Score + Margin =` | `Rank` | `OuterHeight` | 0.6667 | False | False |
| `Plan + Constraint =` | `Task` | `X` | 0.5455 | True | False |
| `Spec + Design =` | `Blueprint` | `Charge` | 0.6547 | False | False |
| `Frame + Bytes =` | `Payload` | `Recall` | 0.7638 | False | False |
| `Assets - Liabilities =` | `Equity` | `Current` | 0.7011 | False | False |
| `Errors + Warnings =` | `Findings` | `Fee` | 0.6276 | True | False |
| `Request + Context =` | `Prompt` | `Profit` | 0.7006 | False | False |
| `Success + Warning =` | `Status` | `Charge` | 0.7139 | False | False |
