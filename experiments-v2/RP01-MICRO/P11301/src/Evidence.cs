namespace P11301;

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

// Writing the evidence of the experiment to the disk. One entry for all files so that the rule
// "without carriage returns, without a byte order mark, without spaces at the end of lines"
// is fulfilled by the cause (one function of writing) and not by an edit of ready files.
public static class Evidence
{
    // The settings of writing: a human-readable indent and unescaped Russian letters.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The results directory of this attempt.
    public static string ResultDirectory { get; set; } = string.Empty;

    // Writing a text: the line feeds are brought to one kind, trailing spaces
    // are removed from every line, the encoding is UTF-8 without a byte order mark.
    public static void WriteText(string relativePath, string text)
    {
        // The full path of a file inside the directory of the results.
        var path = Path.Combine(ResultDirectory, relativePath);

        // The directory of a file may not exist yet (for example raw or state).
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Carriage returns are removed before the split into lines.
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");

        // Every line loses trailing spaces and tabs.
        var lines = normalized.Split('\n').Select(line => line.TrimEnd(' ', '\t'));

        // A file always ends with one line feed.
        var body = string.Join("\n", lines).TrimEnd('\n') + "\n";

        // The bytes are written in the UTF-8 encoding without a byte order mark.
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(body));
    }

    // Writing an object to JSON by the same safe path.
    public static void WriteJson(string relativePath, object value)
    {
        // A serialization into a string, then the common writing of a text.
        WriteText(relativePath, JsonSerializer.Serialize(value, JsonOptions));
    }

    // The fingerprint of the content of a file: the hexadecimal SHA256 over its bytes.
    public static string FileSha256(string path)
    {
        // The file is read by bytes, without bringing the line feeds to one kind.
        var bytes = File.ReadAllBytes(path);

        // The fingerprint is taken from these very bytes.
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
    }

    // The fingerprint of a string: the hexadecimal SHA256 over its bytes in UTF-8.
    public static string TextSha256(string text)
    {
        // The encoding is fixed, otherwise the fingerprint would depend on the environment.
        var bytes = new UTF8Encoding(false).GetBytes(text);

        // The fingerprint is returned in lower case for a comparison of strings.
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
    }
}
