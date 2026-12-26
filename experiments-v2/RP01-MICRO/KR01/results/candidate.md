# The candidate is accepted: the reader brings the spelling of technologies to the same form as the lesson does

The experiment "the same spelling of the learned keys when choosing a Unit"
(`KN-ROUTER-LEARNED-KEY-01`), 23 October 2026. The product code is not changed.

## What is proposed

In the file `26.TrainableRouter/Training/BaselineKeywordCandidateGenerator.cs`, in the method
`ScoreAsync`, in the only line that builds the text of the query, add before the conversion
to lower case exactly two replacements, the same and in the same order that the trainer already makes
`RoutingProfileTrainer.ExtractKeywords`:

```csharp
var text = $"{request.OriginalPrompt} {request.TaskSlice} {request.RequiredDirection} {request.DomainHint}"
    .Replace("C#", "csharp", StringComparison.OrdinalIgnoreCase)
    .Replace(".NET", "dotnet", StringComparison.OrdinalIgnoreCase)
    .ToLowerInvariant();
```

Nothing else changes: the thresholds of the confidence and of the gap of the scores, the substring comparison,
the bonuses for the topic and the direction, the profiles, the data and the consumer remain as before.

## Why it is accepted

The lesson records the keys in the canonical spelling (`csharp`, `dotnet`), and the reader looked for them
in a text where the technology is written as in natural speech (`C#`, `.NET`). Because of this a part of the already recorded
knowledge was not found.

| Indicator of the panel of four queries | The present reader | With the two replacements |
|---|---:|---:|
| Right routes | 2 of 4 | **4 of 4** |
| Refusals "edge of knowledge" | 2 | **0** |
| Wrong routes | 0 | 0 |
| Confidence on the query `C# .NET` | 0.200 (below the threshold of 0.40) | **0.440** |
| Matches of a learned key on `C# .NET` | 0 | **2** |

The trained memory of the two arms matched completely: identical profiles (`code` → `csharp`,
`dotnet`; `docs` → `guide`, `manual`), an identical size of 426 bytes. So the gain is given
exactly by the reading and not by another training.

## The deteriorations and the limits

- The two replacements are a real additional work at each reading, but at this size their
  price is not measured: the inexact counter of allocations grows in steps, and after the training both arms
  showed an identical 8 200 bytes.
- The training time and the allocations around the training differ, although the code of the training in the two arms
  is identical byte for byte and the factor does not concern it. On these axes the difference is not attributed to
  the factor.
- The panel is not independent: two queries repeat the training rows word for word, the third is their
  rearrangement, the fourth is the canonical spelling. A wide generalisation is not proved.
- A constant answer "code" would give 3 of 4; the present reader with 2 of 4 is below this line, but
  its misses are refusals to answer and not mistaken routes.

The raw files: `A.json`, `B.json`, the full analysis is `report.md` in the same directory.
