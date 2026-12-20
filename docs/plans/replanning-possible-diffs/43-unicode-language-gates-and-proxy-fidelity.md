# Unicode, language restrictions and the precision of evidence from a proxy

Date: 2026-10-16. Phase: `READ_ONLY_RESEARCH`. A new intake of the helpers: planning `f4d79705ded6650029b6351c2487eaba15b799ef`. The current code is read; experiments, C# and the provided proxy scripts were not launched. This is a supplement to [the intake registry](42-helper-f4d79705-new-intake.md), and not a conclusion on the cause of RP01.

## What this means for training

In the translation path there are two different ways to lose a useful lesson. The first: different spellings of one word turn into different keys, and sometimes different words merge. The second: a right translation with a kept identifier is thrown away by a language filter. Separately a risk of a wrong assessment of the answer is found: the counter `ProductMatch` checks features, but is not equivalent to a right translation.

These mechanisms belong to the structured translation Units and to a separate translation runner. Their participation in the already measured neural RP01 is not established. One must not explain its 0/3 or 0/4 by them without a chain of calls.

## 1. The meaning key depends on the Unicode form and on a capital Ñ

Source: [TranslationTrainedUnits.cs](../../../27.TranslationDomain/TranslationTrainedUnits.cs), `NormalizeMapKey`, lines 1008–1028; the choice of exact/phrase/word/kNN in lines 263–288.

- Before lowercasing, `LooksLikeUtf8Mojibake` considers the characters `Ð`, `Ñ`, `Ã` a sign of a broken encoding. But Ñ can be an ordinary Spanish letter.
- When it triggers, another cleaning is used: punctuation at the edges of separate words is removed. In the ordinary branch all characters except letters, digits, `_`, `$` and spaces are removed.
- A canonical NFC normalization is absent. `sí` and `si` with a separate combining accent may get different keys; the ordinary filtering will remove the combining mark, bringing the second variant closer to `si`.

A consequence by the source: the appearance and the case of the input may change the exact matching, although the assumed language meaning does not change. This is not a proof of an actual miss in all paths: a match by phrase/word/kNN may hide the loss of the exact key. For Spanish the difference `sí/si` is significant for the subject; for C# and RU→EN this is not a universal criterion.

A future limited experiment: record one correct lesson and present NFC/NFD, Ñ/ñ and a control variant without the corresponding letters; keep the keys and the really chosen branch. First measure the existing behaviour, then separately compare the proposed canonicalization. Do not change the other cleaning rules in the same pair of variants. **Not launched.**

## 2. EN→RU: an ASCII identifier may be accepted by one branch and rejected by another

Source: the same file, lines 924–960 and 991–1005.

For a strict EN→RU candidate both Cyrillic and the absence of ASCII Latin are required at the same time. For a phrase candidate the requirement of the absence of Latin is not used. The copy check separately excludes `CODE_IDENTIFIER`, but this exclusion does not cancel the strict ban of ASCII Latin.

Therefore a kept `HTTP`, `Task`, an API name or a code identifier may hinder one path of accepting a correct Russian explanation. One must not generalize this to "EN→RU always throws away identifiers": the order of the search and the softer phrase branch are counter-evidence to such a formulation. The Latin check is limited to A–Z/a–z, and not the whole Latin script.

A future experiment: one and the same admissible translation with a protected identifier and without it, with a trace of exact/phrase/word/kNN and of the concrete reject predicate. The domain is technical EN→RU; the control is an ordinary sentence. Assess the preservation of the meaning and of the identifier, and not only the Cyrillic. **Not launched.**

## 3. ProductMatch measures a limited set of features

Source: [TranslationProductHeldOutRunner.cs](../../../27.TranslationDomain/TranslationProductHeldOutRunner.cs), lines 149–179, 339–362, 594–644.

`ExactMatch` is computed separately and is not part of `ProductMatch`. The latter uses the absence of bootstrap, required/forbidden markers, the script, copying and optional lists of emoji/names. An empty list for `.All` gives a true result. `Bleu1` here is the share of matched words of the actual answer without a penalty for its brevity; `ChrF1` is an intersection of character counters without order. A swap of the actor and the object therefore may not show in these counters.

A fresh additional limit: at `runtime.IsSuccess == false` `ErrorMessage` is put into `actual`, but the success flag itself is not part of `ProductMatch`. From the source follows the possibility of checking the error text as a translation. A real erroneous answer that passed the acceptance is not found in this work; this is a conditional candidate depending on the error text and the configured markers.

At the same time the runner explicitly returns `PassesPromotionGate = false`: its `PassesGate` must not be presented as a permission for publication. A search of the class name in all tracked C# gave only its file and `Tests/TranslationDomainTests.cs`. This limits the proven consumer; it does not prove the absence of an external call.

A future experiment: a right translation, a swap of roles, a loss of negation, an absence of emoji at an empty/filled `EmojiMarkers`, separately a runtime error. Compare the current fields and a meaning assessment defined in advance. Do not train the model for the sake of checking the arithmetic of the gate. **Not launched.**

## 4. A correction to the sent Python proxy: an emoji gives another ChrF1 in C#

The helper kept for `actual = Hello`, `expected = Hello 🙂` the value `ChrF1 = 1`. Its [Python proxy](C:/Users/usr01/Documents/xiigen/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/28-PRODUCT-HELDOUT-SCORER-PROXY.py) iterates over Unicode characters and removes a character of category `S`. C# in lines 633–644 iterates over `char`, that is separate UTF-16 units. 🙂 consists of two surrogate units; they are not `char.IsSymbol`.

A static consequence for exactly this example: `Hello` has 5 counted units, `Hello 🙂` — 7, the intersection — 5. Therefore the expected C# `ChrF1 = 2 × 1 × (5/7) / (1 + 5/7) = 5/6` is approximately 0.8333, **and not 1**. This is a computation by the source and the .NET contract, not an executed native measurement. The categories `IsSymbol` and the specifics of `Char` are described in [Microsoft Char.IsSymbol](https://learn.microsoft.com/en-us/dotnet/api/system.char.issymbol?view=net-10.0) and [Microsoft CharUnicodeInfo.GetUnicodeCategory](https://learn.microsoft.com/en-us/dotnet/api/system.globalization.charunicodeinfo.getunicodecategory?view=net-10.0).

The correction does not cancel the problem of `EmojiPreserved`: at empty `EmojiMarkers` it stays true, and `ProductMatch` does not depend on `ChrF1`. It cancels the concrete numeric proof that this C# counter does not see this emoji at all. One more difference of the proxy: Python `\w` includes `_`, whereas the C# tokenizer here uses `\p{L}\p{N}` and the apostrophe. The proxy must not be considered a bitwise copy of the implementation.

## 5. Shuffle: the loss of the admission envelope exists, a call in the researched RP01 is not found

[DpoDataset.cs](../../../11.DPO/DpoDataset.cs), lines 61–75: `Shuffle` returns `DpoPair`, having chosen `row.Pair`, while `GetRow` keeps `DpoDatasetRow`. This is a real difference of contracts.

A read-only search of `.Shuffle(` in `11.DPO`, `14.ContinuousLearning`, `18.CapabilityTraining`, `43.LearningLocalWikiData` gave no matches (git grep exit 1). Therefore this is a potential error of a future/other consumer, and not a found cause of the current RP01. The search is limited to the named directories and the direct spelling of the call.

## How to use this packet

The conditions in the sources are confirmed; a causal influence on the quality of a concrete training still requires a separate allowed experiment. Designs of such experiments are kept now. C#, proxy, training, tests or inference were not launched; product files were not changed. Historical positive results of other tasks are not relabelled as errors because of these findings.
