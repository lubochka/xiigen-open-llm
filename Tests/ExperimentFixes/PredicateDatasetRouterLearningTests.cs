// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the training check of dataset routing (the work item
// "training check of dataset routing", number 50 in the file of the register of
// remaining work docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md,
// the section of the queue of training checks; the setup is the card "secure the learning of the
// choice of datasets by native features", file 27 of the same folder).
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS. The dataset router decides from
// which buckets to take material for the C# source given to it. There are six
// buckets: general, C#, TypeScript, defect fixing, orchestration and tests.
// The question is simple: does it learn this choice from six labelled sources
// well enough to answer correctly on four OTHER sources that were not
// in the training.
//
// WHAT WAS MISSING. The existing checks of this area took numbers invented
// right in the test (ten, twenty, thirty) and checked either the length of the answer
// or the refusal on an empty query. Not one of them took a C# source through
// the real path of the product "source → features → labels → training →
// prediction" and compared the answer with a separately recorded reference. So it was
// impossible to tell training from a constant answer: the mask "switch everything on" and
// the mask "the most frequent buckets" have a length of six too.
//
// HOW THIS IS PROVEN. Six training sources of two patterns are taken,
// a guard that throws an exception and a collection handler, and four
// exam sources, each of which differs both in its bytes and in its set of features
// from all six training ones. First the answers are taken from an EMPTY memory,
// then a comparator by the three most frequent buckets of the training
// labels is computed separately, then EXACTLY ONE training with six pairs is performed, and on the same
// instance the answers after training are taken. Only after all the
// answers are received does a separate panel counter open the reference file. The three
// states diverge in values: before training 0 exact rows out of 4,
// the comparator 2 out of 4, after training 4 out of 4. A constant answer of any kind cannot
// pass this threshold.
//
// THE BUDGET OF THIS CHECK. Ten syntax checks by parsing the C# tree, ten
// feature extractions, six native labellings of the training rows, one training
// with six pairs, eight readings of the answer (four before and four after). Not a single
// supervised training, not a single preference pair, not a single call to an
// external model, not a single write to disk.
//
// WHAT THIS COVERAGE DOES NOT PROVE. This is a check of learning TWO patterns on
// close neighbours and not of a general rule for choosing datasets. The panel has no
// positive examples of the TypeScript and "tests" buckets at all, so their
// recall is not checked here and must not be claimed. The Jaccard distance
// turns the sequence of features into a set, so support for
// the order of sentences or of tree nodes is not checked here. The historical set
// of 450 rows and the trained table of that run are not restored, and the native
// router has no entry for saving and loading its state; so
// a restoration of the state is impossible here, and this panel neither reproduces nor
// promises the historical number 0.5646. The consumption of processor and memory was not measured.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class PredicateDatasetRouterLearningTests
{
    // The given number of neighbours and the number of buckets are exactly those fixed by the card.
    private const int ConfiguredNeighbours = 3;

    // The number of buckets is taken from the product's list of names and not written as a number twice.
    private static readonly int ConfiguredBuckets = AgentAlgorithms.PredicateDatasetRouter.DatasetNames.Length;

    // The path of the fixtures is given RELATIVE to the repository root; there are no absolute paths in the check.
    private static readonly string[] FixtureDirectorySegments =
        ["Tests", "Fixtures", "ExperimentFixes", "v1", "PredicateDatasetRouter"];

    // The fingerprint of the passport is fixed here: the passport does not hash itself, and the fingerprints
    // of the three data files are already taken by the check from it. This gives the chain
    // "check → passport → data", and a substitution of any link is visible.
    private const string ExpectedProvenanceSha256 =
        "26b8b875a4ec84a9ac84e895ac2e7ebaa34b87ccc675a5f1645dd6b395c1c388";

    // The expected sets of active features after the native extraction. This is a manual
    // static analysis of the current extractor from the card and not a measured
    // result: it is needed so that a divergence between the sources and the extractor is visible
    // separately from a divergence of the masks.
    private static readonly Dictionary<string, int[]> ExpectedPredicateSets = new()
    {
        ["tr-b01"] = [0, 1, 5, 8, 9, 11],
        ["tr-b02"] = [0, 1, 5, 8, 9, 11],
        ["tr-b03"] = [0, 1, 5, 8, 9, 11],
        ["tr-o01"] = [0, 1, 2, 6, 7, 11, 17],
        ["tr-o02"] = [0, 1, 2, 6, 7, 11, 17],
        ["tr-o03"] = [0, 1, 2, 6, 7, 11, 17],
        ["ev-b01"] = [0, 1, 5, 6, 8, 9, 11],
        ["ev-b02"] = [0, 1, 5, 8, 9, 10, 11],
        ["ev-o01"] = [0, 1, 2, 6, 7, 10, 11, 17],
        ["ev-o02"] = [0, 1, 2, 6, 7, 9, 11, 17]
    };

    // THE MAIN CHECK OF THE TRANSFER: one native training changes the choice of datasets
    // on four independent exam sources, and changes it towards the
    // separately recorded reference and not simply "to something else".
    [Fact]
    public void NativeFitChangesIndependentHeldoutDatasetMasks()
    {
        // The repository root is found by climbing from the directory of the built assembly.
        string? repositoryRoot = FindRepositoryRoot();
        Assert.True(
            repositoryRoot is not null,
            "Корень хранилища не найден подъёмом от каталога сборки: ни один родительский каталог не содержит одновременно Tests/LlmFromScratch.Tests.csproj и 22.AgentAlgorithms/AgentAlgorithms.csproj.");

        // The directory of the fixtures is built from relative path parts.
        string fixtureDirectory = Path.Combine([repositoryRoot!, .. FixtureDirectorySegments]);

        // The passport is compared first: without it, it is unknown which fingerprints to expect from the data.
        string provenancePath = Path.Combine(fixtureDirectory, "provenance.json");
        Assert.True(File.Exists(provenancePath), "Паспорт происхождения не найден: " + provenancePath);
        Assert.Equal(ExpectedProvenanceSha256, FileSha256(provenancePath));

        // The passport is parsed, and the expected fingerprints of the three data files are taken from it.
        using JsonDocument provenance = JsonDocument.Parse(File.ReadAllText(provenancePath));
        JsonElement expectedHashes = provenance.RootElement.GetProperty("sha256");

        // Each fixture is compared by its fingerprint INSIDE the check itself.
        string trainPath = Path.Combine(fixtureDirectory, "train.json");
        string examPath = Path.Combine(fixtureDirectory, "eval-inputs.json");
        string goldPath = Path.Combine(fixtureDirectory, "panel-gold.json");
        Assert.Equal(expectedHashes.GetProperty("train.json").GetString(), FileSha256(trainPath));
        Assert.Equal(expectedHashes.GetProperty("eval-inputs.json").GetString(), FileSha256(examPath));
        Assert.Equal(expectedHashes.GetProperty("panel-gold.json").GetString(), FileSha256(goldPath));

        // It is checked that the trained object is the real product type from project 22.
        Assert.Equal(
            "AgentAlgorithms",
            typeof(AgentAlgorithms.PredicateDatasetRouter).Assembly.GetName().Name);

        // The producer of the features must be the extractor of project 12 and not of project 29.
        Assert.Equal(
            "SemanticCompiler",
            typeof(SemanticCompiler.LogicExtractor).Assembly.GetName().Name);

        // The order of the buckets belongs to the product and is compared with the passport verbatim.
        string[] expectedBucketNames = provenance.RootElement
            .GetProperty("model_identity")
            .GetProperty("dataset_names")
            .EnumerateArray()
            .Select(name => name.GetString()!)
            .ToArray();
        Assert.Equal(expectedBucketNames, AgentAlgorithms.PredicateDatasetRouter.DatasetNames);

        // The six training rows with the author's labels are read.
        var trainRows = ReadTrainRows(trainPath);
        Assert.Equal(6, trainRows.Count);

        // The four exam sources are read: there are neither labels nor the reference here.
        var examRows = ReadExamRows(examPath);
        Assert.Equal(4, examRows.Count);

        // The ten syntax checks by parsing the C# tree are performed BEFORE training:
        // any parse error is a failure of the check and not a quiet skip of the row.
        foreach (var (id, source) in trainRows.Select(r => (r.Id, r.Source)).Concat(examRows))
        {
            // Parsing the text with the native parser of the C# tree.
            var syntaxErrors = CSharpSyntaxTree.ParseText(source)
                .GetDiagnostics()
                .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
                .Select(diagnostic => diagnostic.ToString())
                .ToArray();

            // There must be no parse errors in any of the ten rows.
            Assert.True(
                syntaxErrors.Length == 0,
                "Ошибка разбора исходника " + id + ": " + string.Join(" | ", syntaxErrors));
        }

        // Ten native extractions of features. The full array is passed, including
        // the repeats and the order; the lists of the expected sets are a separate diagnostic.
        var predicatesById = new Dictionary<string, int[]>();
        foreach (var (id, source) in trainRows.Select(r => (r.Id, r.Source)).Concat(examRows))
        {
            // A real call of the product logic extractor of project 12.
            var extracted = SemanticCompiler.LogicExtractor.Extract(source);

            // The extraction must be successful and non-empty.
            Assert.True(extracted.IsSuccess, "Извлечение признаков не удалось для " + id + ": " + extracted.ErrorMessage);
            Assert.NotEmpty(extracted.Value!);

            // The full array is kept as it is: it is exactly what will go into the router.
            predicatesById[id] = extracted.Value!.ToArray();
        }

        // The diagnostic of the feature sets is assembled whole so that one divergence
        // does not hide the others: unique sorted values are compared.
        var actualSetReport = new List<string>();
        var expectedSetReport = new List<string>();
        foreach (var id in predicatesById.Keys.OrderBy(key => key, StringComparer.Ordinal))
        {
            // The actual set without repeats and in ascending order.
            actualSetReport.Add(id + " -> " + string.Join(",", predicatesById[id].Distinct().Order()));

            // The expected set from the card's manual analysis.
            expectedSetReport.Add(id + " -> " + string.Join(",", ExpectedPredicateSets[id].Distinct().Order()));
        }
        Assert.Equal(string.Join("\n", expectedSetReport), string.Join("\n", actualSetReport));

        // Not a single exam set of features matches a training one: otherwise
        // a right answer would be an exact return of what was learned and not an answer to a new input.
        foreach (var (examId, _) in examRows)
        {
            foreach (var trainRow in trainRows)
            {
                // The sets of features of two rows are compared.
                bool sameSet = predicatesById[examId].Distinct().Order()
                    .SequenceEqual(predicatesById[trainRow.Id].Distinct().Order());
                Assert.False(sameSet, "Экзаменационный набор признаков " + examId + " совпал с обучающим " + trainRow.Id + ".");
            }
        }

        // All ten sources differ byte by byte: the fingerprints of the training and
        // exam rows are disjoint.
        var sourceHashes = trainRows.Select(r => (r.Id, Hash: TextSha256(r.Source)))
            .Concat(examRows.Select(r => (Id: r.Id, Hash: TextSha256(r.Source))))
            .ToArray();
        Assert.Equal(10, sourceHashes.Select(pair => pair.Hash).Distinct().Count());

        // The six native labellings of the training rows are compared with the frozen author's
        // labels. On a divergence the check fails with BOTH versions: it is forbidden to silently
        // replace the labels and retrain.
        var autoLabelReport = new List<string>();
        var authorLabelReport = new List<string>();
        foreach (var row in trainRows)
        {
            // The real product labelling of the source.
            bool[] nativeLabel = AgentAlgorithms.PredicateDatasetRouter.AutoLabel(row.Source);

            // Both versions are converted into a readable mask of the form "110100".
            autoLabelReport.Add(row.Id + " родная=" + MaskText(nativeLabel));
            authorLabelReport.Add(row.Id + " родная=" + MaskText(row.AuthorLabel));
        }
        Assert.Equal(string.Join("\n", authorLabelReport), string.Join("\n", autoLabelReport));

        // ONE instance of the router is created with the given three neighbours and six buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(k: ConfiguredNeighbours, datasetCount: ConfiguredBuckets);

        // Four answers BEFORE training: an empty memory is really used,
        // the mask "switch everything on" is not put in by hand.
        var answersBefore = new Dictionary<string, bool[]>();
        foreach (var (examId, _) in examRows)
            answersBefore[examId] = router.Predict(predicatesById[examId]);

        // The fingerprint of the actually received arrays is taken BEFORE training in order to
        // prove later that nobody changed the passed arrays.
        string derivedMaterialDigestBefore = DerivedMaterialDigest(trainRows, examRows, predicatesById);

        // The comparator by the three most frequent buckets is computed ONLY from the six
        // training labels. This is a comparator, it is not training, and it must not be
        // passed off as training.
        bool[] comparatorMask = TopThreeFrequencyComparatorMask(trainRows.Select(r => r.AuthorLabel).ToArray());

        // One native training with the full six pairs. There is no second training in this check.
        router.Train(trainRows
            .Select(row => (Predicates: predicatesById[row.Id], Datasets: row.AuthorLabel))
            .ToArray());

        // Four answers AFTER training on the same instance and with the same input arrays.
        var answersAfter = new Dictionary<string, bool[]>();
        foreach (var (examId, _) in examRows)
            answersAfter[examId] = router.Predict(predicatesById[examId]);

        // The passed arrays did not change during the training and the readings of the answers.
        Assert.Equal(derivedMaterialDigestBefore, DerivedMaterialDigest(trainRows, examRows, predicatesById));

        // ALL the answers are received and saved: only now does the panel counter open the reference.
        var gold = ReadGoldRows(goldPath);
        Assert.Equal(4, gold.Count);

        // The three states are counted by one and the same counter by one receipt.
        string[] examIds = examRows.Select(row => row.Id).ToArray();
        var scoreBefore = PredicateDatasetRouterPanelScorer.Score(examIds, examIds.Select(id => answersBefore[id]).ToArray(), gold, ConfiguredBuckets);
        var scoreComparator = PredicateDatasetRouterPanelScorer.Score(examIds, examIds.Select(_ => comparatorMask).ToArray(), gold, ConfiguredBuckets);
        var scoreAfter = PredicateDatasetRouterPanelScorer.Score(examIds, examIds.Select(id => answersAfter[id]).ToArray(), gold, ConfiguredBuckets);

        // A human-readable summary of the panel is assembled: by rows, by states and by buckets.
        var actual = new List<string>();
        foreach (var id in examIds)
        {
            actual.Add("строка=" + id
                + " | эталон=" + MaskText(gold[id])
                + " | до обучения=" + MaskText(answersBefore[id])
                + " | сравнитель=" + MaskText(comparatorMask)
                + " | после обучения=" + MaskText(answersAfter[id]));
        }
        actual.Add(StateLine("до обучения (пустая память)", scoreBefore));
        actual.Add(StateLine("сравнитель по трём самым частым (обучением не является)", scoreComparator));
        actual.Add(StateLine("после одного обучения шести пар", scoreAfter));
        for (int bucket = 0; bucket < ConfiguredBuckets; bucket++)
        {
            actual.Add("корзина=" + AgentAlgorithms.PredicateDatasetRouter.DatasetNames[bucket]
                + " | поддержка=" + scoreAfter.Support[bucket]
                + " | верных=" + scoreAfter.TruePositives[bucket]
                + " | ложных включений=" + scoreAfter.FalsePositives[bucket]
                + " | ложных пропусков=" + scoreAfter.FalseNegatives[bucket]
                + " | мера согласия=" + Number(scoreAfter.F1[bucket]));
        }

        // The expected summary is written out in values: the thresholds of the card set in advance.
        var expected = new List<string>
        {
            "строка=ev-b01 | эталон=110100 | до обучения=111111 | сравнитель=110100 | после обучения=110100",
            "строка=ev-b02 | эталон=110100 | до обучения=111111 | сравнитель=110100 | после обучения=110100",
            "строка=ev-o01 | эталон=110010 | до обучения=111111 | сравнитель=110100 | после обучения=110010",
            "строка=ev-o02 | эталон=110010 | до обучения=111111 | сравнитель=110100 | после обучения=110010",
            "состояние=до обучения (пустая память) | точных строк=0/4 | верных значений=12/24 | мера согласия по шести корзинам=0.555556 | ложных включений=12 | ложных пропусков=0",
            "состояние=сравнитель по трём самым частым (обучением не является) | точных строк=2/4 | верных значений=20/24 | мера согласия по шести корзинам=0.444444 | ложных включений=2 | ложных пропусков=2",
            "состояние=после одного обучения шести пар | точных строк=4/4 | верных значений=24/24 | мера согласия по шести корзинам=0.666667 | ложных включений=0 | ложных пропусков=0",
            "корзина=Generic | поддержка=4 | верных=4 | ложных включений=0 | ложных пропусков=0 | мера согласия=1.000000",
            "корзина=CSharp | поддержка=4 | верных=4 | ложных включений=0 | ложных пропусков=0 | мера согласия=1.000000",
            "корзина=TypeScript | поддержка=0 | верных=0 | ложных включений=0 | ложных пропусков=0 | мера согласия=0.000000",
            "корзина=BugFix | поддержка=2 | верных=2 | ложных включений=0 | ложных пропусков=0 | мера согласия=1.000000",
            "корзина=Orchestration | поддержка=2 | верных=2 | ложных включений=0 | ложных пропусков=0 | мера согласия=1.000000",
            "корзина=Tests | поддержка=0 | верных=0 | ложных включений=0 | ложных пропусков=0 | мера согласия=0.000000"
        };

        // One comparison of values: a mismatch message shows at once the expected and the actual ones.
        Assert.Equal(string.Join("\n", expected), string.Join("\n", actual));

        // The training must give a substantive gain against ITS OWN state before
        // training and against the independent comparator; otherwise this is not learning.
        Assert.True(scoreAfter.ExactRows > scoreBefore.ExactRows, "После обучения точных строк не стало больше, чем до обучения.");
        Assert.True(scoreAfter.ExactRows > scoreComparator.ExactRows, "После обучения точных строк не стало больше, чем у независимого сравнителя.");
    }

    // Assembles the line of a panel state in human-readable form.
    private static string StateLine(string stateName, PredicateDatasetRouterPanelScorer.PanelScore score) =>
        "состояние=" + stateName
        + " | точных строк=" + score.ExactRows + "/" + score.TotalRows
        + " | верных значений=" + score.CorrectBits + "/" + score.TotalBits
        + " | мера согласия по шести корзинам=" + Number(score.MacroF1)
        + " | ложных включений=" + score.FalsePositives.Sum()
        + " | ложных пропусков=" + score.FalseNegatives.Sum();

    // Prints a number the same way regardless of the machine's language settings.
    private static string Number(double value) => value.ToString("0.000000", CultureInfo.InvariantCulture);

    // Converts the router's answer into a readable mask of the form "110100".
    private static string MaskText(bool[] mask) => string.Concat(mask.Select(selected => selected ? '1' : '0'));

    // Climbs from the directory of the built assembly to the first repository root.
    private static string? FindRepositoryRoot()
    {
        // The starting point is the directory from which the test assembly is launched.
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        // The climb continues until a directory with two identifying project files is found.
        while (current is not null)
        {
            // The sign of the root: the test project file and the router project file side by side.
            if (File.Exists(Path.Combine(current.FullName, "Tests", "LlmFromScratch.Tests.csproj")) &&
                File.Exists(Path.Combine(current.FullName, "22.AgentAlgorithms", "AgentAlgorithms.csproj")))
                return current.FullName;

            // Otherwise a step to the parent directory.
            current = current.Parent;
        }

        // The root is not found: this is a concrete refusal and not a search over the whole disk.
        return null;
    }

    // Computes the fingerprint of the actual bytes of a fixture file.
    private static string FileSha256(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // Computes the fingerprint of a source text in UTF-8 encoding.
    private static string TextSha256(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // Computes one fingerprint over ALL the received arrays of features and labels:
    // equality before and after proves that the passed arrays did not change.
    private static string DerivedMaterialDigest(
        List<TrainRow> trainRows,
        List<(string Id, string Source)> examRows,
        Dictionary<string, int[]> predicatesById)
    {
        // The canonical text is assembled in the given order of the rows.
        var builder = new StringBuilder();

        // First the training rows: the features and the labels of each.
        foreach (var row in trainRows)
            builder.Append(row.Id).Append('|').Append(string.Join(",", predicatesById[row.Id])).Append('|').Append(MaskText(row.AuthorLabel)).Append('\n');

        // Then the exam rows: only the features, they have no labels.
        foreach (var (id, _) in examRows)
            builder.Append(id).Append('|').Append(string.Join(",", predicatesById[id])).Append('\n');

        return TextSha256(builder.ToString());
    }

    // Builds the mask of the comparator by the three most frequent buckets of the training labels.
    private static bool[] TopThreeFrequencyComparatorMask(bool[][] trainLabels)
    {
        // The frequency of each bucket among the six training labels.
        var frequencies = new int[ConfiguredBuckets];
        foreach (var label in trainLabels)
            for (int bucket = 0; bucket < ConfiguredBuckets; bucket++)
                if (bucket < label.Length && label[bucket]) frequencies[bucket]++;

        // The three most frequent buckets are chosen; on a tie the smaller number is taken.
        var selected = Enumerable.Range(0, ConfiguredBuckets)
            .OrderByDescending(bucket => frequencies[bucket])
            .ThenBy(bucket => bucket)
            .Take(3)
            .ToHashSet();

        // A mask of the same length as the product's: only the chosen buckets are true.
        var mask = new bool[ConfiguredBuckets];
        for (int bucket = 0; bucket < ConfiguredBuckets; bucket++) mask[bucket] = selected.Contains(bucket);
        return mask;
    }

    // One training row of the panel: the number, the source and the author's labels.
    private sealed record TrainRow(string Id, string Source, bool[] AuthorLabel);

    // Reads the six training rows from the fixture.
    private static List<TrainRow> ReadTrainRows(string path)
    {
        // The file is parsed as data; its sources do not need to be compiled into a new host.
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        // Each row gives the number, the source text and the six Boolean values of the labels.
        return document.RootElement.GetProperty("rows").EnumerateArray()
            .Select(row => new TrainRow(
                row.GetProperty("id").GetString()!,
                row.GetProperty("source").GetString()!,
                row.GetProperty("author_label").EnumerateArray().Select(value => value.GetBoolean()).ToArray()))
            .ToList();
    }

    // Reads the four exam sources: only the number and the text, without labels.
    private static List<(string Id, string Source)> ReadExamRows(string path)
    {
        // The file is parsed as data.
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        // The pairs "row number, source text" are returned.
        return document.RootElement.GetProperty("rows").EnumerateArray()
            .Select(row => (row.GetProperty("id").GetString()!, row.GetProperty("source").GetString()!))
            .ToList();
    }

    // Reads the reference of the panel. In the check this call stands AFTER all the answers are received.
    private static Dictionary<string, bool[]> ReadGoldRows(string path)
    {
        // The reference file is parsed as data.
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        // Each row of the reference gives the number and six right Boolean values.
        return document.RootElement.GetProperty("rows").EnumerateArray()
            .ToDictionary(
                row => row.GetProperty("id").GetString()!,
                row => row.GetProperty("gold").EnumerateArray().Select(value => value.GetBoolean()).ToArray());
    }
}

// THE PANEL COUNTER. A separate type: it only counts the metrics and trains nothing.
// The path of the training rows is not known to it at all: it compares the already received
// answers with a separate reference.
internal static class PredicateDatasetRouterPanelScorer
{
    // The metrics of one state of the panel.
    internal sealed record PanelScore(
        int TotalRows,
        int ExactRows,
        int TotalBits,
        int CorrectBits,
        int[] Support,
        int[] TruePositives,
        int[] FalsePositives,
        int[] FalseNegatives,
        double[] F1,
        double MacroF1);

    // Counts the exact rows, the right values and the metrics for each bucket.
    internal static PanelScore Score(string[] examIds, bool[][] answers, Dictionary<string, bool[]> gold, int buckets)
    {
        // The counters by buckets: the support, the right ones, the false inclusions, the false omissions.
        var support = new int[buckets];
        var truePositives = new int[buckets];
        var falsePositives = new int[buckets];
        var falseNegatives = new int[buckets];

        // The exact rows are those where ALL six values are right.
        int exactRows = 0;

        // The right values are counted over all twenty-four positions of the panel.
        int correctBits = 0;

        // A pass over each panel row in the given order.
        for (int row = 0; row < examIds.Length; row++)
        {
            // The reference mask and the actual mask of this row.
            bool[] expected = gold[examIds[row]];
            bool[] actual = answers[row];

            // The flag that the row is completely right.
            bool wholeRowCorrect = true;

            // A pass over each bucket of this row.
            for (int bucket = 0; bucket < buckets; bucket++)
            {
                // The values of the reference and of the answer in this bucket.
                bool goldValue = bucket < expected.Length && expected[bucket];
                bool answerValue = bucket < actual.Length && actual[bucket];

                // The support is the number of rows where the reference includes the bucket.
                if (goldValue) support[bucket]++;

                // A right value increases the total count of right positions.
                if (goldValue == answerValue) correctBits++;
                else wholeRowCorrect = false;

                // The breakdown by the kinds of match and of error.
                if (goldValue && answerValue) truePositives[bucket]++;
                else if (!goldValue && answerValue) falsePositives[bucket]++;
                else if (goldValue && !answerValue) falseNegatives[bucket]++;
            }

            // A row counts as exact only with all six right values.
            if (wholeRowCorrect) exactRows++;
        }

        // The measure of agreement between precision and recall is computed for each bucket.
        var f1 = new double[buckets];
        for (int bucket = 0; bucket < buckets; bucket++)
        {
            // With a zero denominator precision and recall equal zero.
            double precision = truePositives[bucket] + falsePositives[bucket] == 0
                ? 0.0
                : (double)truePositives[bucket] / (truePositives[bucket] + falsePositives[bucket]);
            double recall = truePositives[bucket] + falseNegatives[bucket] == 0
                ? 0.0
                : (double)truePositives[bucket] / (truePositives[bucket] + falseNegatives[bucket]);

            // The measure of agreement equals zero with a zero sum of precision and recall.
            f1[bucket] = precision + recall == 0.0 ? 0.0 : 2.0 * precision * recall / (precision + recall);
        }

        // The average measure is computed over ALL six buckets, including the two with zero
        // support: they must not be removed from the denominator for the sake of a prettier number.
        double macroF1 = f1.Sum() / buckets;

        return new PanelScore(
            examIds.Length,
            exactRows,
            examIds.Length * buckets,
            correctBits,
            support,
            truePositives,
            falsePositives,
            falseNegatives,
            f1,
            macroF1);
    }
}