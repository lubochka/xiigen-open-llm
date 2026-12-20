# The candidate: to recognise the frame of a remark as a whole, so that an apostrophe does not cut a training term

**The axes and the profile of the gain.** The accuracy of the preservation of a training term is 2 of 2 instead of 1 of 2. A false acceptance 0 of 3 instead of 2 of 3: both rows with an omitted possessive form are rejected. On the subgroup of possessive forms 4 right verdicts of 4 instead of 2 of 4.

**All the regressions next to it.** A false rejection 2 of 5 instead of 0 of 5: the admissible paraphrase `the book of your brother` and the admissible typographic apostrophe `brother’s` (U+2019) are rejected. The overall accuracy did not change: 6 of 8 in both arms. Two training calls took 5.4 ms longer with a difference of the bytes allocated of −384 of 77 thousand; this is one cold start per arm, no causality is declared.

**The source method.** `27.TranslationDomain/TranslationTrainedUnits.cs::QualityVerifierUnit.TryParseRequiredTerm` (the commit `66947785d1`): the term is taken as the second piece of a division by the single quote, therefore from `expected 'brother's' for translated quality marker` what gets into the memory is `brother`.

**The exact change.** After the line `required = string.Empty;` and before the former division to add a recognition of the exact frame: the beginning `expected '`, the end `' for translated quality marker`, the term is everything between them, with a check of the length `issue.Length >= prefix.Length + suffix.Length`. The former division and the return are kept as a reserve path; the branch of the parsing by the names of concepts, the choice of the feature of the source, the comparison without regard to letter case and the builder of the batch do not change.

**What it is proved by.** From the same remark the arm without the change recorded `brother`, the arm with the change `brother's` (`A/after-state.json`, `B/after-state.json`); the input of both arms is the same byte for byte (`comparison.json`, `same_exam_input` = true).

**The limitation.** The learned rule remains a requirement of a substring without a normalisation of the apostrophe and without regard to paraphrases, therefore an exact term by itself narrows the admission. It is useful only on the named axes; this is not a universally best translator and not a correction of the checking unit as a whole. Measured on one attempt, two training pairs and eight check rows.

**The decision about a transfer to the product is made by Luba.** There is no automatic transfer. The details are in the neighbouring [report.md](report.md).
