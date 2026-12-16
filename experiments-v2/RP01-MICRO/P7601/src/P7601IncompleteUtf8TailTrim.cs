// The only factor of experiment 76.1: the rule of arm B.
//
// What this rule does, in plain words. We take the bytes already given out and
// look only at their very end. If at the end stands the BEGINNING of a multi-byte
// letter that lacks continuations, we remove exactly this beginning together with
// the continuations that have come. We never touch anything else.
//
// WHAT IS DELIBERATELY ABSENT HERE. There is no loop "cut a byte off the end until
// the decoding becomes right". On the control example
// "FF 61" such a loop would first cut off 61, then FF, would give emptiness and would HIDE
// the inner corruption. This is a direct violation of the contract of preservation: a corruption
// inside an answer must stay visible. Therefore the rule looks at the tail
// once and either removes exactly one unfinished tail or removes
// nothing.
//
// The layout of the bytes of the UTF-8 encoding that is used here:
//   0x00..0x7F is an ordinary one-byte character (Latin letters, digits, signs);
//   0x80..0xBF is a continuation byte, by itself it does not begin a letter;
//   0xC2..0xDF is the beginning of a two-byte letter, it expects 1 continuation;
//   0xE0..0xEF is the beginning of a three-byte letter, it expects 2 continuations;
//   0xF0..0xF4 is the beginning of a four-byte letter (emoji get here),
//                it expects 3 continuations;
//   0xC0, 0xC1, 0xF5..0xFF in a right UTF-8 encoding cannot be the beginning of a letter
//                at all. A tail that begins with such a byte
//                is NOT subject to removal: this is not an "unfinished letter" but a corruption.
//
// The maximal length of an unfinished tail is 3 bytes (the beginning of a four-byte
// letter plus two continuations), so the viewing window equals the last three
// bytes and not a byte more.

namespace P7601Experiment.NarrowCopy;

// The outcome of applying the rule: the bytes left and how many bytes are removed.
internal sealed record Utf8TailTrimResult(byte[] KeptBytes, int RemovedByteCount, string HumanReason);

internal static class P7601IncompleteUtf8TailTrim
{
    // The viewing window: exactly the last up to three bytes of the output.
    internal const int InspectedTailWindowBytes = 3;

    // How many continuations this byte expects if it begins
    // a multi-byte letter at all. Minus one means "is not the beginning of a letter".
    private static int ExpectedContinuations(byte lead)
    {
        if (lead >= 0xC2 && lead <= 0xDF) return 1;   // a two-byte letter, for example the Russian «п» = D0 BF
        if (lead >= 0xE0 && lead <= 0xEF) return 2;   // a three-byte letter
        if (lead >= 0xF0 && lead <= 0xF4) return 3;   // a four-byte letter, for example the emoji 😀 = F0 9F 98 80
        return -1;                                     // 00..7F, 80..BF, C0, C1, F5..FF are not considered a beginning
    }

    // Whether a byte is a continuation of a multi-byte letter.
    private static bool IsContinuation(byte value) => value >= 0x80 && value <= 0xBF;

    // Apply the rule of arm B. The input bytes do not change: on a removal
    // a new array is returned, on a refusal to remove the same one.
    internal static Utf8TailTrimResult Trim(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length == 0)
            return new Utf8TailTrimResult(bytes, 0, "выдача пуста: удалять нечего");

        // The left boundary of the viewing window: not earlier than three bytes before the end.
        int windowStart = Math.Max(0, bytes.Length - InspectedTailWindowBytes);

        // We go from right to left within the window and look for the RIGHTMOST byte
        // that really begins a multi-byte letter.
        for (int index = bytes.Length - 1; index >= windowStart; index--)
        {
            int expected = ExpectedContinuations(bytes[index]);
            if (expected < 0)
                continue;   // this is not the beginning of a letter: we look further left, but only inside the window

            // The beginning of a letter is found. We count how many bytes go after it.
            int arrived = bytes.Length - index - 1;

            // All these bytes must be continuations. If there is
            // a foreign byte among them, this is not an "unfinished letter" but a corruption
            // inside the answer, and it must not be hidden.
            bool allArrivedAreContinuations = true;
            for (int tail = index + 1; tail < bytes.Length; tail++)
            {
                if (!IsContinuation(bytes[tail]))
                {
                    allArrivedAreContinuations = false;
                    break;
                }
            }

            if (allArrivedAreContinuations && arrived < expected)
            {
                // Exactly this tail is removed: the beginning of the letter plus the continuations that have come.
                int removed = bytes.Length - index;
                var kept = new byte[index];
                Array.Copy(bytes, 0, kept, 0, index);
                return new Utf8TailTrimResult(kept, removed,
                    "удалён незавершённый хвост: начало буквы 0x" + bytes[index].ToString("X2")
                    + " ждало продолжений " + expected.ToString()
                    + ", пришло " + arrived.ToString() + "; удалено байтов " + removed.ToString());
            }

            // The letter is either finished completely or a foreign byte stands after
            // its beginning. In both cases we do not remove a single byte.
            return new Utf8TailTrimResult(bytes, 0, allArrivedAreContinuations
                ? "последняя буква завершена полностью: удалено 0 байтов"
                : "после начала буквы 0x" + bytes[index].ToString("X2")
                  + " стоит посторонний байт: это повреждение внутри ответа, удалено 0 байтов");
        }

        // In the window of the last three bytes there is no beginning of a multi-byte letter: the tail
        // is either an ordinary one-byte character or a byte that cannot be the beginning of a letter
        // (0xC0, 0xC1, 0xF5..0xFF). There is nothing to remove.
        return new Utf8TailTrimResult(bytes, 0,
            "в последних " + InspectedTailWindowBytes.ToString()
            + " байтах нет начала многобайтовой буквы: удалено 0 байтов");
    }
}
