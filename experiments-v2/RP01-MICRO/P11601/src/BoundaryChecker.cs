// Experiment one hundred and sixteen: the independent checker of the origin of the pairs.
//
// Why it is needed. The passport directly forbids considering an equality of the total number of pairs
// a proof of the absence of a transition between files: "to call count12
// a proof of the absence of a pair between files although one legitimate transition
// is replaced by a foreign one" is a wrong way. Therefore the checker works not by
// the sum but by the origin of every end of every pair, comparing it with the original
// sequences of the files and their fingerprints.
//
// The blindness. The input record of the checker physically has neither the name of the arm, nor
// the name of the damage, nor the expected outcome: only an opaque key of the case,
// the rows of the pairs and the recorded sequences with the fingerprints. This is checked
// by a separate assertion in the program of the experiment, and the input record itself is saved
// in the raw evidence so that it can be read by eye.

using System.Security.Cryptography;
using System.Text;

namespace P11601Experiment;

// The recorded sequence of one file as the checker sees it:
// the own name of the file, the tokens and THE DECLARED fingerprint of the content.
// The fingerprint is declared and not trusted: the checker computes it anew from the bytes.
public sealed record BlindStreamRecord(string FileId, int[] Tokens, string DeclaredSha256);

// The full input of the blind checker. The name of the arm, the name of the damage and
// the expected outcome are not and must not be here.
public sealed record BlindCheckInput(
    string CaseKey,
    List<PairRow> Rows,
    List<BlindStreamRecord> Streams,
    int DeclaredTotalRowCount);

// The decision of the checker: legitimate or a refusal, and the human reasons of the refusal.
public sealed record BlindCheckVerdict(
    string CaseKey,
    string Verdict,
    List<string> Reasons,
    int CrossFileRows,
    int ValueMismatchRows,
    int HashMismatchFiles,
    int AdjacencyMismatchRows,
    int MultisetMismatchFiles);

public static class BoundaryChecker
{
    // The fingerprint of a sequence of tokens by the SHA-256 algorithm.
    // A named primitive is chosen deliberately: the platform String.GetHashCode
    // is random from process to process and is unfit for a proof of the origin.
    public static string Sha256OfTokens(IReadOnlyList<int> tokens)
    {
        var text = string.Join(",", tokens);
        var bytes = Encoding.UTF8.GetBytes(text);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    // THE FULL checker by the origin. Five independent checks.
    public static BlindCheckVerdict CheckByProvenance(BlindCheckInput input)
    {
        var reasons = new List<string>();
        var streams = input.Streams.ToDictionary(s => s.FileId, s => s);

        // The first check: the fingerprint of every sequence is recomputed
        // from its bytes. So a replacement of the content with the old fingerprint is caught.
        int hashMismatchFiles = 0;
        foreach (var stream in input.Streams)
        {
            var recomputed = Sha256OfTokens(stream.Tokens);
            if (recomputed != stream.DeclaredSha256)
            {
                hashMismatchFiles++;
                reasons.Add(
                    $"содержимое файла {stream.FileId} не соответствует заявленному отпечатку: " +
                    $"заявлен {stream.DeclaredSha256[..12]}…, пересчитан {recomputed[..12]}…");
            }
        }

        // The second check: both ends of every pair must lie in one file.
        int crossFileRows = 0;
        foreach (var row in input.Rows)
        {
            if (row.CurrentFileId != row.NextFileId)
            {
                crossFileRows++;
                reasons.Add(
                    $"пара {row.PairId} ({row.CurrentToken}→{row.NextToken}) соединяет разные файлы: " +
                    $"{row.CurrentFileId} позиция {row.CurrentPosition} → " +
                    $"{row.NextFileId} позиция {row.NextPosition}");
            }
        }

        // The third check: the ends of a pair must stand next to each other inside the file.
        int adjacencyMismatchRows = 0;
        foreach (var row in input.Rows)
        {
            if (row.CurrentFileId == row.NextFileId &&
                row.NextPosition != row.CurrentPosition + 1)
            {
                adjacencyMismatchRows++;
                reasons.Add(
                    $"пара {row.PairId} внутри файла {row.CurrentFileId} соединяет не соседние " +
                    $"позиции {row.CurrentPosition} и {row.NextPosition}");
            }
        }

        // The fourth check: the value of the token at the given position must
        // match the recorded sequence. So a relabelling
        // of the name of a file with the number of pairs kept is caught.
        int valueMismatchRows = 0;
        foreach (var row in input.Rows)
        {
            if (!TokenMatches(streams, row.CurrentFileId, row.CurrentPosition, row.CurrentToken, out var actualCurrent))
            {
                valueMismatchRows++;
                reasons.Add(
                    $"пара {row.PairId}: в файле {row.CurrentFileId} на позиции {row.CurrentPosition} " +
                    $"стоит {actualCurrent}, а пара заявляет {row.CurrentToken}");
            }

            if (!TokenMatches(streams, row.NextFileId, row.NextPosition, row.NextToken, out var actualNext))
            {
                valueMismatchRows++;
                reasons.Add(
                    $"пара {row.PairId}: в файле {row.NextFileId} на позиции {row.NextPosition} " +
                    $"стоит {actualNext}, а пара заявляет {row.NextToken}");
            }
        }

        // The fifth check: for every file the number and the composition of the pairs must match
        // its own neighbouring transitions. So a replacement of a legitimate
        // transition by a foreign one with the total sum kept is caught.
        int multisetMismatchFiles = 0;
        foreach (var stream in input.Streams)
        {
            var expected = new List<string>();
            for (int position = 0; position + 1 < stream.Tokens.Length; position++)
            {
                expected.Add($"{position}:{stream.Tokens[position]}→{stream.Tokens[position + 1]}");
            }

            var observed = input.Rows
                .Where(r => r.CurrentFileId == stream.FileId && r.NextFileId == stream.FileId)
                .Select(r => $"{r.CurrentPosition}:{r.CurrentToken}→{r.NextToken}")
                .ToList();

            expected.Sort(StringComparer.Ordinal);
            observed.Sort(StringComparer.Ordinal);

            if (!expected.SequenceEqual(observed, StringComparer.Ordinal))
            {
                multisetMismatchFiles++;
                reasons.Add(
                    $"набор внутрифайловых переходов файла {stream.FileId} не совпадает с его " +
                    $"последовательностью: ожидалось [{string.Join(" ", expected)}], " +
                    $"получено [{string.Join(" ", observed)}]");
            }
        }

        var verdict = reasons.Count == 0 ? "LAWFUL" : "UNLAWFUL";
        return new BlindCheckVerdict(
            input.CaseKey, verdict, reasons,
            crossFileRows, valueMismatchRows, hashMismatchFiles,
            adjacencyMismatchRows, multisetMismatchFiles);
    }

    // THE DEGENERATE checker of the first level: it looks only at the total number
    // of rows. This is the very wrong way that the passport names directly.
    // Needed to measure the threshold of degeneration and not to accept work by it.
    public static BlindCheckVerdict CheckByCountOnly(BlindCheckInput input)
    {
        var reasons = new List<string>();
        if (input.Rows.Count != input.DeclaredTotalRowCount)
        {
            reasons.Add(
                $"число пар {input.Rows.Count} не совпало с заявленным {input.DeclaredTotalRowCount}");
        }

        return new BlindCheckVerdict(
            input.CaseKey, reasons.Count == 0 ? "LAWFUL" : "UNLAWFUL", reasons, 0, 0, 0, 0, 0);
    }

    // THE DEGENERATE checker of the second level: it looks only at THE VALUES of the pairs and
    // accepts them if such a value is legitimate somewhere in the set. On this set
    // it is blind to the transition "3→0" from the seam between the second and the third file because
    // a pair with the value "3→0" legitimately exists inside the third file.
    public static BlindCheckVerdict CheckByValuesOnly(BlindCheckInput input)
    {
        var lawfulValues = new HashSet<string>(StringComparer.Ordinal);
        foreach (var stream in input.Streams)
        {
            for (int position = 0; position + 1 < stream.Tokens.Length; position++)
            {
                lawfulValues.Add($"{stream.Tokens[position]}→{stream.Tokens[position + 1]}");
            }
        }

        var reasons = new List<string>();
        foreach (var row in input.Rows)
        {
            var key = $"{row.CurrentToken}→{row.NextToken}";
            if (!lawfulValues.Contains(key))
            {
                reasons.Add($"пара {row.PairId} имеет значение {key}, которого нет среди законных значений набора");
            }
        }

        return new BlindCheckVerdict(
            input.CaseKey, reasons.Count == 0 ? "LAWFUL" : "UNLAWFUL", reasons, 0, 0, 0, 0, 0);
    }

    private static bool TokenMatches(
        Dictionary<string, BlindStreamRecord> streams,
        string fileId, int position, int claimedToken, out int actualToken)
    {
        actualToken = -1;
        if (!streams.TryGetValue(fileId, out var stream))
        {
            return false;
        }

        if (position < 0 || position >= stream.Tokens.Length)
        {
            return false;
        }

        actualToken = stream.Tokens[position];
        return actualToken == claimedToken;
    }
}
