// The host of experiment one hundred and ten (passport P110-PRIMARY-01, subcase P110.1).
//
// This file is responsible for writing the evidence to disk in a form fit for
// publication from the first writing: the UTF-8 encoding without a byte order mark,
// line breaks only "\n", no extra spaces at the ends of the lines.
// The basis of the requirement is the contract on the formatting of evidence in the code
// execution skill (the section "Evidence Text Formatting Gate").

using System.Text;
using System.Text.Json;
using System.Security.Cryptography;

namespace P11001;

// Writing the evidence: one owner of the format, so that not a single stage of the experiment
// writes a file in a form of its own.
internal static class Evidence
{
    // The settings of writing JSON: with indents, Cyrillic stays Cyrillic
    // and does not turn into \uXXXX sequences.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // Bring any text to a form fit for publication.
    private static string Normalize(string text)
    {
        // The carriage returns are removed: the executor of the past experiment got caught on this.
        var unified = text.Replace("\r\n", "\n").Replace("\r", "\n");
        // Each line loses the spaces and tabs at its end.
        var lines = unified.Split('\n');
        for (int i = 0; i < lines.Length; i++) lines[i] = lines[i].TrimEnd(' ', '\t');
        // The lines are joined back exactly by a line feed.
        var joined = string.Join("\n", lines);
        // The extra empty lines at the end of the file are removed, exactly one stays.
        joined = joined.TrimEnd('\n');
        return joined + "\n";
    }

    // Write an arbitrary text (a report, a journal) in a fit form.
    public static void WriteText(string path, string text)
    {
        // The directory for the file is created if it does not exist yet.
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // The bytes are written in the UTF-8 encoding without a byte order mark.
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(Normalize(text)));
    }

    // Write an evidence object as JSON and check at once that it can be parsed.
    public static void WriteJson(string path, object value)
    {
        // The object is turned into JSON text.
        var json = JsonSerializer.Serialize(value, JsonOptions);
        // The text is parsed back at once: unfit JSON must not get to disk.
        using (JsonDocument.Parse(json)) { }
        // The writing goes through the common format normaliser.
        WriteText(path, json);
    }

    // The fingerprint of a set of single-precision numbers: it is needed for the signature of the state of the weights.
    public static string Fingerprint(params float[][] arrays)
    {
        // The accumulator of the bytes of all the passed sets.
        using var stream = new MemoryStream();
        // Each set is written in the order of passing, so that the fingerprint is reproducible.
        foreach (var array in arrays)
        {
            // The length of the set is part of the fingerprint: otherwise two different splits would give one number.
            stream.Write(BitConverter.GetBytes(array.Length));
            // Each number is written by its four bytes without a conversion.
            foreach (var value in array) stream.Write(BitConverter.GetBytes(value));
        }
        // The final fingerprint is SHA256 of the collected bytes.
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    // The fingerprint of a set of double-precision numbers: it is needed for the signature of the independent reference.
    public static string FingerprintDouble(double[] array)
    {
        // The accumulator of the bytes of the reference.
        using var stream = new MemoryStream();
        // The length is part of the fingerprint in the same way as for the single-precision numbers.
        stream.Write(BitConverter.GetBytes(array.Length));
        // Each number of the reference is written by its eight bytes.
        foreach (var value in array) stream.Write(BitConverter.GetBytes(value));
        // The final fingerprint is SHA256 of the collected bytes.
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    // The fingerprint of a file on disk: it is needed for the signature of the product sources.
    public static string FileSha256(string path)
    {
        // The file is read as bytes, without recoding.
        using var file = File.OpenRead(path);
        // The final fingerprint is SHA256 of the content of the file.
        return Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant();
    }
}
