namespace P11301;

using Tokenizer;

// One finding of the independent comparison: a code and a human explanation.
public sealed record ReceiptFinding(string Code, string Human);

// The decision of the independent comparison over one receipt of the channels.
public sealed record ReceiptVerdict(
    string ReceiptName,
    bool Accepted,
    ReceiptFinding[] Findings);

// The independent comparison of a receipt of the channels. The comparison receives ONLY the receipt,
// the trained word-piece vocabulary and the dimension of the vector. It receives neither the name of the corruption, nor
// the name of the arm as an expectation, nor the expected outcome: it simply
// recomputes everything that is declared in the receipt from the input of the task itself and
// rejects any incompleteness or inconsistency.
//
// The comparison does not train and does not query the trained unit.
public static class ChannelReceiptVerifier
{
    // The tolerance for a relative comparison of the energies: the numbers of a long text
    // are large, so the comparison is relative and not absolute.
    private const double RelativeTolerance = 1e-3;

    // The tolerance for the lengths after the normalization: they are close to one.
    private const double AbsoluteTolerance = 1e-3;

    // The check of one receipt.
    public static ReceiptVerdict Verify(string receiptName, ChannelReceipt receipt, BpeTokenizer tokenizer, int dimensions)
    {
        // The accumulator of the findings: an empty list means an accepted receipt.
        var findings = new List<ReceiptFinding>();

        // 1. All numbers of the receipt must be finite. A non-number and
        // an infinity cannot be given out as a confident measurement.
        var numbers = new[]
        {
            receipt.RawTextEnergy, receipt.RawPredicateEnergy, receipt.RawTextNorm, receipt.RawPredicateNorm,
            receipt.RawPredicateEnergyFraction, receipt.NormalizedTextNorm, receipt.NormalizedPredicateNorm,
            receipt.NormalizedPredicateEnergyFraction, receipt.FinalNorm
        };
        if (numbers.Any(value => !double.IsFinite(value)))
            findings.Add(new ReceiptFinding("NON_FINITE_NUMBER_IN_RECEIPT", "в расписке есть не конечное число: такое значение нельзя выдавать как измеренную энергию канала"));

        // The halves of the vector are checked component by component.
        if (receipt.NormalizedTextHalf.Any(value => !float.IsFinite(value)) || receipt.NormalizedPredicateHalf.Any(value => !float.IsFinite(value)))
            findings.Add(new ReceiptFinding("NON_FINITE_COMPONENT_IN_HALF", "в половине вектора есть не конечная составляющая: уверенный ответ на таком векторе недопустим"));

        // The receipt must declare the mark of finiteness honestly.
        var actuallyFinite = numbers.All(double.IsFinite)
            && receipt.NormalizedTextHalf.All(float.IsFinite)
            && receipt.NormalizedPredicateHalf.All(float.IsFinite);
        if (receipt.AllComponentsFinite != actuallyFinite)
            findings.Add(new ReceiptFinding("FINITENESS_FLAG_DISAGREES", "заявленный признак конечности чисел не совпадает с фактическим содержимым расписки"));

        // 2. The origin of the features: the declared features must come
        // from the input of the task itself by the same permitted extractor. A feature
        // that the input does not give is a feature not from the input.
        var allowed = ChannelReducer.Normalize(UOrCorpus.PredicatesFromInput(receipt.Input));
        var claimed = ChannelReducer.Normalize(receipt.ClaimedPredicates);
        if (!allowed.OrderBy(name => name, StringComparer.Ordinal).SequenceEqual(claimed.OrderBy(name => name, StringComparer.Ordinal), StringComparer.Ordinal))
            findings.Add(new ReceiptFinding(
                "PREDICATE_NOT_DERIVABLE_FROM_INPUT",
                "заявленные признаки не совпадают с теми, которые даёт сам вход задачи: " +
                $"из входа следует [{string.Join(", ", allowed)}], в расписке заявлено [{string.Join(", ", claimed)}]"));

        // 3. The slots of the features must match the arithmetic of the mechanism.
        var expectedSlots = claimed.Select(name => ChannelReducer.SlotOf(name, dimensions)).OrderBy(slot => slot).ToArray();
        if (!expectedSlots.SequenceEqual(receipt.PredicateSlots.OrderBy(slot => slot)))
            findings.Add(new ReceiptFinding("PREDICATE_SLOT_DISAGREES", "номера слотов признаков в расписке не совпадают с пересчётом по тем же именам признаков"));

        // 4. An independent recomputation of the raw energies of the channels from the input of the task.
        // A replacement of a raw value by an already normalized one is caught exactly here.
        var recomputed = ChannelReducer.Build(receipt.RowId, receipt.Split, receipt.Arm, receipt.Policy, tokenizer, receipt.Input, allowed, dimensions);

        // The raw energy of the text.
        if (!CloseRelative(receipt.RawTextEnergy, recomputed.RawTextEnergy))
            findings.Add(new ReceiptFinding("RAW_TEXT_ENERGY_DISAGREES", $"сырая энергия канала текста не воспроизводится: в расписке {receipt.RawTextEnergy}, пересчёт даёт {recomputed.RawTextEnergy}"));

        // The raw energy of the features.
        if (!CloseRelative(receipt.RawPredicateEnergy, recomputed.RawPredicateEnergy))
            findings.Add(new ReceiptFinding("RAW_PREDICATE_ENERGY_DISAGREES", $"сырая энергия канала признаков не воспроизводится: в расписке {receipt.RawPredicateEnergy}, пересчёт даёт {recomputed.RawPredicateEnergy}"));

        // The number of the word pieces of the text.
        if (receipt.TokenCount != recomputed.TokenCount)
            findings.Add(new ReceiptFinding("TOKEN_COUNT_DISAGREES", $"число кусочков слов не воспроизводится: в расписке {receipt.TokenCount}, пересчёт даёт {recomputed.TokenCount}"));

        // 5. The lengths of the halves after the normalization must answer the declared policy.
        if (!CloseAbsolute(receipt.NormalizedTextNorm, recomputed.NormalizedTextNorm))
            findings.Add(new ReceiptFinding("NORMALIZED_TEXT_NORM_DISAGREES", $"длина половины текста после нормировки не воспроизводится: в расписке {receipt.NormalizedTextNorm}, пересчёт даёт {recomputed.NormalizedTextNorm}"));
        if (!CloseAbsolute(receipt.NormalizedPredicateNorm, recomputed.NormalizedPredicateNorm))
            findings.Add(new ReceiptFinding("NORMALIZED_PREDICATE_NORM_DISAGREES", $"длина половины признаков после нормировки не воспроизводится: в расписке {receipt.NormalizedPredicateNorm}, пересчёт даёт {recomputed.NormalizedPredicateNorm}"));

        // 6. An empty half must stay zero and not receive energy.
        if (receipt.PredicateHalfZero && receipt.NormalizedPredicateNorm > AbsoluteTolerance)
            findings.Add(new ReceiptFinding("EMPTY_HALF_GAINED_ENERGY", "половина объявлена пустой, но после нормировки у неё есть длина: пустой канал не может приобрести энергию"));

        // 7. The final length of the vector: either one or an honestly declared zero.
        var bothEmpty = receipt.TextHalfZero && receipt.PredicateHalfZero;
        if (bothEmpty)
        {
            // Both channels are empty: the vector must be zero and not confident.
            if (receipt.FinalNorm > AbsoluteTolerance)
                findings.Add(new ReceiptFinding("ZERO_VECTOR_CLAIMS_LENGTH", "оба канала пусты, но итоговая длина не нулевая: различающих признаков нет, уверенный ответ недопустим"));
        }
        else if (Math.Abs(receipt.FinalNorm - 1.0) > AbsoluteTolerance)
        {
            // A non-empty vector must be normalized to one.
            findings.Add(new ReceiptFinding("FINAL_NORM_NOT_UNIT", $"итоговая длина вектора не равна единице: {receipt.FinalNorm}"));
        }

        // 8. The shares of the energy must lie within the bounds from zero to one.
        if (receipt.RawPredicateEnergyFraction < -AbsoluteTolerance || receipt.RawPredicateEnergyFraction > 1 + AbsoluteTolerance)
            findings.Add(new ReceiptFinding("RAW_FRACTION_OUT_OF_RANGE", "доля сырой энергии признаков вне границ от нуля до единицы"));
        if (receipt.NormalizedPredicateEnergyFraction < -AbsoluteTolerance || receipt.NormalizedPredicateEnergyFraction > 1 + AbsoluteTolerance)
            findings.Add(new ReceiptFinding("NORMALIZED_FRACTION_OUT_OF_RANGE", "доля энергии признаков после нормировки вне границ от нуля до единицы"));

        // The receipt is accepted only if not a single incompleteness is found.
        return new ReceiptVerdict(receiptName, findings.Count == 0, [.. findings]);
    }

    // A relative comparison of large numbers.
    private static bool CloseRelative(double claimed, double recomputed)
    {
        // A non-finite number cannot be close to anything.
        if (!double.IsFinite(claimed) || !double.IsFinite(recomputed))
            return false;

        // The scale is taken from the larger of the two numbers.
        var scale = Math.Max(1.0, Math.Max(Math.Abs(claimed), Math.Abs(recomputed)));
        return Math.Abs(claimed - recomputed) <= RelativeTolerance * scale;
    }

    // An absolute comparison of numbers near one.
    private static bool CloseAbsolute(double claimed, double recomputed)
    {
        // A non-finite number cannot be close to anything.
        if (!double.IsFinite(claimed) || !double.IsFinite(recomputed))
            return false;

        // The difference is compared with an absolute tolerance.
        return Math.Abs(claimed - recomputed) <= AbsoluteTolerance;
    }
}
