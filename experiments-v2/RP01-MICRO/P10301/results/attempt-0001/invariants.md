# Invariants of the product and the expected behaviour: before the diff and before the first build

Experiment: P103-PRIMARY-01 (the card "The stack detector before the loss of the original features").
The head from which the product was read: `e7b131f1880c`.
Written down BEFORE the creation of the host of the experiment and BEFORE the first build. The order is mandatory:
first the invariants, then the diff, and only then the checks.

## The fingerprints of the product that was read (the head, not the disk)

| Product file | Fingerprint in the head | Bytes |
|---|---|---:|
| `29.SemanticCompiler/Routing/StackDetector.cs` | `1101b083955be3faa0f00c4e00d0baa1023643e3` | 3827 |
| `35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs` | `f339d0a51037cedc59cf840d0ab8d68afd06324b` | 11987 |
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` | `e406f5fe324481dad8a3cb61f367d794374362a9` | 28052 |
| the card `P103-stack-before-normalization.md` | `be527b506eb87dc16ba495ea70b6eb02d80fefbd` | 95177 |

The card on the working disk is shorter than the head by 5851 bytes, therefore all the judging
work was done only against the head.

## The invariants read from the live code

**I-1. The comparison of the markers is case-sensitive by construction.**
`StackDetector.CountMatches` compares byte by byte
(`29.SemanticCompiler/Routing/StackDetector.cs:85-86`,
`text.Contains(m, StringComparison.Ordinal)`). The consequence: any marker
that contains a capital letter cannot match after the lowercasing.

**I-2. A language is declared only with two markers.**
`MinMarkers = 2` (`StackDetector.cs:20`); the checks are lines 72, 75, 78.

**I-3. The order of the decision: TypeScript, then Python, then C#.**
`StackDetector.cs:72-79`. There is no other order in the product.

**I-4. An empty or whitespace input gives `unknown`.**
`StackDetector.cs:64`.

**I-5. The product lowercasing lives in the normalization, and it loses features.**
`SemanticTokenizerPipeline.SplitIdentifier` returns `w.ToLowerInvariant()`
(`35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs:85` and `:90`).
So the normalization irreversibly destroys the case on which I-1 depends.

**I-6. The student trains a real memory.**
`KnnLogicalUnit.Train` trains the word-piece vocabulary exactly on the texts of the lessons
(`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:250-252`,
`tokenizer.Train(trainingText, vocabSize: 320)`) and builds the neighbour index
(`:255`, `new HnswIndex(m: 8, efConstruction: 64, efSearch: 32)`).
State = the word-piece vocabulary + the neighbour index + the mapping of the answers.

**I-7. The student answers only from memory.**
`ExecuteAsync` returns `bestExample.Output` through the policy of owning the answer
(`KnnLogicalUnit.cs:351-420`). It cannot output a token that was not in the lessons.

**I-8. An empty trained instance does not exist.**
`Train` with zero lessons refuses with the code `TRAINING_EXAMPLES_REQUIRED`
(`KnnLogicalUnit.cs:179`), the constructor is private (`KnnLogicalUnit.cs:81`).
Therefore the cold arm is an observation of the infrastructure `NO_TRAINED_UNIT`
and not an answer of the model and not an error of the training.

**I-9. Every training is a cold rebuild of the state.**
`Train` creates each time `new BpeTokenizer()` (`:250`) and `new HnswIndex(...)`
(`:255`). There is no accumulation, there is no continuation of training from a loaded point.

**I-10. The student has neither an export nor a load of the state.**
In `KnnLogicalUnit.cs` there are zero members `Save`, `Load`, `Export`, `Import`, `Serialize`.
At the same time the parts of the state can be saved: `BpeTokenizer.Save/Load/ComputeStateSha256`
(`01.Tokenizer/BpeTokenizer.cs:258,272,286,318,325`) and
`HnswIndex.Save/Load` (`06.VectorSearch/HnswIndex.cs:197,216`).
That is, the checkpoint is assembled from parts, but there is no way to return it into the product
block.

## The expected behaviour of the experiment (before the diff)

The single factor is the entry point of the detector. The text that goes into the trainable block
is one and the same in both arms: `raw.ToLowerInvariant()`.

**Arm A: `Detect(raw.ToLowerInvariant())`.** By I-1 and I-5 all three marker
sets of the lessons lose their case, therefore `unknown` is expected on all three lessons,
zero created recipients and zero admitted lessons.

**Arm B: `Detect(raw)`.** The markers are whole, what is expected is `csharp`, `typescript`,
`python`; three recipients, three admitted lessons.

**The unknown input `hello`.** In both arms `unknown`; there is no answer. Do not create a fictitious
recipient, do not substitute one in alphabetical order.

## The acceptance conditions that must catch a corruption

Every condition below is checked by a deliberate corruption: if a condition cannot be broken
by a corruption, it is not an acceptance.

| Code | Condition | The deliberate corruption that must break it |
|---|---|---|
| C-1 (`У-1`) | B detects `csharp`/`typescript`/`python` on the three lessons | give B the input in lower case |
| C-2 (`У-2`) | A detects `unknown` on all three lessons | give A the original input |
| C-3 (`У-3`) | recipients: A zero, B three | allow training `unknown` |
| C-4 (`У-4`) | the text for the trainable block is byte for byte one and the same in the arms | give B the original text instead of the lowercased one |
| C-5 (`У-5`) | `hello` does not receive a learned label | direct the unknown into the first registered block |
| C-6 (`У-6`) | the accuracy of B on the named lessons is above the threshold of degeneration | replace the learned answer by a constant label |
| C-7 (`У-7`) | the answer is read from the memory and not from the reference | corrupt the answers stored in the memory |
| C-8 (`У-8`) | the preservation of the markers is counted as the share of the preserved ones among those that were present | count the absent markers as present |
| C-9 (`У-9`) | the copy of the correction differs from the product by exactly one decision | make a copy with zero differences |
| C-10 (`У-10`) | the text evidence is in a usable form | write a byte order mark, a carriage return, a trailing space |

## What this experiment will certainly not prove

The card's exam consists of three inputs that coincide with the lessons and one
unknown one. Therefore the numbers on the three named inputs are a rereading of what was learned
and not a generalization on a held-out sample. There is no held-out sample in the assigned set,
and the executor does not change the composition of the set.
