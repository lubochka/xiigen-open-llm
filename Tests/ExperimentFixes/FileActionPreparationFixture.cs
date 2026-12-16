// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// The data set harness for the transfer "the feature and the label of a lesson use one
// parse" (transfer queue row 40, work identifier FIX-KHC, the card
// on a single parse for the feature and the file action, the section on fixed
// data).
//
// What it does, in human words. It reads from disk six training rows,
// four exam rows with an independent right answer and the passport of the
// set; it compares the fingerprints of what was read with the passport, so that the check never
// trains on substituted data. It computes nothing and trains nothing.
//
// Where the data came from. From the saved original observation of the experiment
// `experiments-v2/RP01-MICRO/KHC/results/arm-A.json`, the fields `inputs.train`,
// `inputs.exam` and `prepared`. These bytes are published and are only read; the data
// set is an extract from them at the addresses assigned by the card.
//
// What it does NOT do. It does not compute the right answer with the product's labeller: the answer
// lies in the set next to the exam row and came from the original
// observation. Otherwise the check would be asking the defendant for his own verdict.
public static class FileActionPreparationFixture
{
    // One row of the training or exam set.
    public sealed record Row(string Id, string Source, string? Gold);

    // One historical prepared row: the label and the feature vector.
    public sealed record HistoricalRow(string Id, int Label, string LabelName, float[] Features);

    // The whole set as read, plus the contract numbers from the passport.
    public sealed record Loaded(
        IReadOnlyList<Row> Train,
        IReadOnlyList<Row> Exam,
        IReadOnlyList<HistoricalRow> Historical,
        int ExpectedTrainingSizeAfterFit,
        int ExpectedCorrectAfterTraining,
        int ExpectedLoopFamilyCorrect,
        int ExpectedNoLoopFamilyCorrect,
        int ConstantBaseline,
        int FeatureVectorLength,
        int ParseSitesBeforeTransfer,
        string ManifestSha256);

    // The repository root is looked for by the project rules file, upwards from the build directory.
    public static string RepositoryRoot()
    {
        // The search starts from the directory from which the test assembly is launched.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        // Climbing up to the directory where the agent rules file lies.
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        // Without the repository root the data set cannot be found.
        Assert.NotNull(directory);

        // The full path of the root is returned to the calling side.
        return directory!.FullName;
    }

    // The data set directory of this work is exactly the one that the card assigns.
    public static string FixtureDirectory() => Path.Combine(
        RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1", "Khc01");

    // The fingerprint of the text of a file: the same instrument with which the passport was computed.
    private static string Sha256OfText(string text)
    {
        // The bytes are taken in the same encoding in which the file is written.
        var bytes = Encoding.UTF8.GetBytes(text);

        // Hexadecimal notation without separators, in lower case.
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    // Reads a file of the set and compares its fingerprint with what the passport promises.
    private static JsonDocument ReadVerified(string directory, string name, string expectedSha256)
    {
        // The full path of the file inside the set directory.
        var path = Path.Combine(directory, name);

        // The absence of the file is a concrete incompatible set, not a reason
        // to invent other data.
        Assert.True(File.Exists(path), $"файл набора данных не найден: {path}");

        // The text is read as a whole: the files of the set are small.
        var text = File.ReadAllText(path);

        // The fingerprint of what was read must match the passport.
        Assert.Equal(expectedSha256, Sha256OfText(text));

        // The parsed document is given to the calling side.
        return JsonDocument.Parse(text);
    }

    // Loads the whole set: the passport, the training rows, the exam rows.
    public static Loaded Load()
    {
        // The data set directory of this work.
        var directory = FixtureDirectory();

        // The passport is read first: it holds the fingerprints of the other files.
        var manifestPath = Path.Combine(directory, "manifest.json");

        // Without the passport there is nothing to compare the fingerprints with.
        Assert.True(File.Exists(manifestPath), $"паспорт набора не найден: {manifestPath}");

        // The text of the passport is needed both for parsing and for its own fingerprint.
        var manifestText = File.ReadAllText(manifestPath);

        // The parsed passport.
        using var manifest = JsonDocument.Parse(manifestText);

        // The node with the fingerprints of the set's files.
        var digests = manifest.RootElement.GetProperty("sha256");

        // The node with the numbers of the expected contract.
        var contract = manifest.RootElement.GetProperty("expectedContract");

        // The training rows: only the identifier and the source text, without labels.
        using var trainDoc = ReadVerified(directory, "train.json", digests.GetProperty("train.json").GetString()!);

        // The exam rows: the source text and the independent right answer.
        using var examDoc = ReadVerified(directory, "exam.json", digests.GetProperty("exam.json").GetString()!);

        // The accumulator of the training rows in file order.
        var train = new List<Row>();

        // Each training row is taken as it is, the order is kept.
        foreach (var row in trainDoc.RootElement.GetProperty("rows").EnumerateArray())
            train.Add(new Row(row.GetProperty("id").GetString()!, row.GetProperty("source").GetString()!, null));

        // The historical prepared table: labels and vectors from the observation.
        using var histDoc = ReadVerified(
            directory, "historical-prepared.json", digests.GetProperty("historical-prepared.json").GetString()!);

        // The accumulator of the historical rows in file order.
        var historical = new List<HistoricalRow>();

        // Each historical row carries its own label and its own feature vector.
        foreach (var row in histDoc.RootElement.GetProperty("rows").EnumerateArray())
        {
            // The features are read one at a time and put into an array of the same length.
            var features = row.GetProperty("features").EnumerateArray()
                .Select(value => (float)value.GetDouble()).ToArray();

            // The row is put together as a whole, the file order is kept.
            historical.Add(new HistoricalRow(
                row.GetProperty("id").GetString()!,
                row.GetProperty("label").GetInt32(),
                row.GetProperty("labelName").GetString()!,
                features));
        }

        // The accumulator of the exam rows in file order.
        var exam = new List<Row>();

        // Each exam row carries its own independent right answer.
        foreach (var row in examDoc.RootElement.GetProperty("rows").EnumerateArray())
            exam.Add(new Row(
                row.GetProperty("id").GetString()!,
                row.GetProperty("source").GetString()!,
                row.GetProperty("gold").GetString()!));

        // The contract numbers are read from the passport, not set in the test code.
        return new Loaded(
            train,
            exam,
            historical,
            contract.GetProperty("trainingSizeAfterFit").GetInt32(),
            contract.GetProperty("correctAfterTraining").GetInt32(),
            contract.GetProperty("loopFamilyCorrect").GetInt32(),
            contract.GetProperty("noLoopFamilyCorrect").GetInt32(),
            contract.GetProperty("constantAddLoopBaseline").GetInt32(),
            contract.GetProperty("featureVectorLength").GetInt32(),
            contract.GetProperty("parseSitesExpectedFromSourceBeforeTransfer").GetInt32(),
            Sha256OfText(manifestText));
    }

    // Reads the whole trained table: pairs "features and label" in the order of training.
    // This is a reading, not a substitution: not a single line here writes anything. It is needed
    // because keeping the pair "features and label of one lesson" together is exactly
    // the property that the transfer must not violate.
    public static IReadOnlyList<(float[] Features, int Label)> TrainedRows(object facade)
    {
        // The private field of the file action predictor inside the facade.
        var field = facade.GetType().GetField("_fileActionKnn", BindingFlags.Instance | BindingFlags.NonPublic);

        // The absence of the field means a change of the facade's contract.
        Assert.NotNull(field);

        // The predictor itself.
        var predictor = field!.GetValue(facade);

        // Without the predictor there is nothing to read.
        Assert.NotNull(predictor);

        // The private field of the trained table inside the predictor.
        var trainField = predictor!.GetType().GetField("_train", BindingFlags.Instance | BindingFlags.NonPublic);

        // The absence of the field means a change of the predictor's contract.
        Assert.NotNull(trainField);

        // The table is read as an enumeration, without casting to the exact tuple type.
        var table = (System.Collections.IEnumerable)trainField!.GetValue(predictor)!;

        // The accumulator of the pairs read, in the order of training.
        var rows = new List<(float[] Features, int Label)>();

        // Each pair is taken apart by the public fields of the tuple.
        foreach (var item in table)
        {
            // The type of a table element: a tuple of a feature array and a label.
            var itemType = item!.GetType();

            // The first field of the tuple is the feature array.
            var features = (float[])itemType.GetField("Item1")!.GetValue(item)!;

            // The second field of the tuple is the label.
            var label = (int)itemType.GetField("Item2")!.GetValue(item)!;

            // The pair is put in without a change.
            rows.Add((features, label));
        }

        // The table that was read is given to the calling side.
        return rows;
    }

    // Reads ONLY the size of the trained table from the facade's private predictor.
    // The card allows such access exactly for the size and forbids substituting
    // the state through it: not a single line here writes anything.
    public static int TrainedTableSize(object facade)
    {
        // The private field of the file action predictor inside the facade.
        var field = facade.GetType().GetField("_fileActionKnn", BindingFlags.Instance | BindingFlags.NonPublic);

        // The absence of the field means a change of the facade's contract, not a reason to work around it.
        Assert.NotNull(field);

        // The predictor itself.
        var predictor = field!.GetValue(facade);

        // Without the predictor there is nothing to read the size with.
        Assert.NotNull(predictor);

        // The public property of the size of the trained table.
        var size = predictor!.GetType().GetProperty("TrainingSize");

        // The absence of the property is a change of the contract too.
        Assert.NotNull(size);

        // The number read is returned without changing the state.
        return (int)size!.GetValue(predictor)!;
    }
}
