# T-TRAIN-CONTEXT-01, a candidate: first to establish the writer and not to edit `AddEntry`

The status: a candidate for a decision of Luba. The product code is not changed by this experiment. The ground is `report.md` and the raw data next to it.

## What must not be done and why

An edit of `SemanticCompiler.ContextualDictionary.AddEntry` **must not** be proposed: it already saves exactly what was passed to it, and in the experiment it took part unchanged in both arms. The card stipulates this directly. The experiment measured the value of information in a trainable memory and not a defect of the receiver of a record.

## What exactly to do next

1. **To establish the actual writer.** To find the code that forms `ContextualDictionary.DictionaryEntry` at the training of the dictionary of translations and to record on the spot what it passes into `Before`/`After`: the real parts of speech of the surroundings or empty arrays. This is a reading on the spot and not a change.
2. **If the writer passes empty arrays**, the edit belongs to it: to fill both arrays with the parts of speech of the neighbouring words from the same parse from which the example itself is taken. The receiver of a record and the reader are not to be touched.
3. **If the writer already passes the context**, there is no defect in this link, and the result of the experiment remains an assertion about the value of the data: it shows what a training turns into at a loss of the context in any part before the record. Then the source of the parse must be checked and not the dictionary.

## What justifies it

Measured by a valid A/B on one and the same copy of the mechanism: at a record of the lessons with an empty context the dictionary answers «книга» ("a book") to **all** four questions, 2 right of 4 and 1 of 3 different sets, and both right ones are obtained by the order of the storage and not by a distinction of the meaning. At a record of the set context 4 of 4 and 3 of 3. The price: 4 additional part-of-speech values in the memory, +1 024 bytes of allocations at a reading, +7 968 bytes of the managed heap. The time differences are inside the noise of the test bench (a panel with identical work diverged by 5.46 ms).

## What to check before the transfer

1. Full phrases and other words: the experiment covers one word in two meanings and feeds the reader only with arrays of parts of speech.
2. The behaviour with contradictory or noisy parts of speech: here they are set by a person and are right by construction.
3. The growth of the memory on a real dictionary and the limit on the number of examples saved.
4. A vote of nearest neighbours was not checked: the field `_k` is not used by this reader.
