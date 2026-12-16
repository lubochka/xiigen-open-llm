// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of the assigned remainder "A check of type int does not become a null
// check" (the work item on narrowing the recognition of a null
// check, FIX-NG; card 39-null-guard-training-label.md).
//
// WHAT WAS WRONG, IN HUMAN TERMS. The labeller of training labels decides whether a method
// needs the advice "add a null check". It gives this advice when
// the method accesses a member of an object and is NOT protected by a null
// check. ANY pattern matching inside a condition counted as a sign of protection.
// So an ordinary check of a number's magnitude, "if the number is greater than zero" written
// through a pattern, also counted as protection against null, the advice
// disappeared, and the training label came out false. A false label gets into the student's
// memory BEFORE training, that is, the model learns from labelling that is not in the code.
//
// WHY THIS IS A LOGICAL ERROR, NOT A SETTING. For the line
// `int F(string? x, int n){ if (n is > 0) return x.Length; ... }` the values
// `n = 1, x = null` satisfy the condition and at the same time give an access to a member
// of a null object. So the conclusion "there is such a pattern, therefore the receiver
// is protected" is wrong by itself, with any thresholds and any number of neighbours.
//
// WHAT IS NARROWED AND WHAT IS KEPT. Exactly one foreseen pattern is excluded:
// a comparison of magnitude (relational pattern) by the name of a parameter whose type is written
// as a plain `int`. What is kept: the null literal branch; the type pattern
// (`x is string s`); a comparison of magnitude by a parameter of the nullable type
// `int?`, where the pattern really can protect the parameter itself; the priority
// order of all four labels; the features, the number of neighbours and the training doses.
//
// WHICH CHECKS FAILED BEFORE THE CHANGE (three): "a direct comparison of an integer is not
// protection against null", "the trained memory answers the target query
// through the product writer and reader" and "the trained memory stores twelve
// rows and changes exactly the unrelated integer family". The others passed both before
// the change and after: this is the "does not break the legitimate" side and two anchors of non-emptiness.
//
// ANCHORS OF NON-EMPTINESS THAT PASS ON BOTH STATES OF THE PRODUCT. They prove that
// the lesson IS in the data and is reachable, while what hid it was exactly the recognition of the pattern:
//   - the same comparison of magnitude written with the ordinary operator `n > 0` instead of
//     the pattern `n is > 0` already gives the null check advice both before
//     the change and after;
//   - the same body without a condition at all gives the same advice on both states;
//   - the feature vector of the target query equals bit for bit the vectors of its own
//     training family on both states, that is, the query gets precisely into
//     its own three neighbours, and a change of the label must change the answer.
//
// THE REFERENCES ARE NOT INVENTED. The twelve training rows, the four exam queries
// and the expected labels are taken word for word from the card (the section "Unchanging data",
// the tables TRAIN and EXAM). The production number of neighbours, the reader's admission threshold and the names
// of the product writer and reader are taken from the product itself
// (`12.SemanticCompiler/SemanticCompilerFacade.cs`).
//
// WHAT THIS ACCEPTANCE DOES NOT PROVE. This is the recognition of its own family with changed
// names and constants, not a generalisation to unfamiliar families. It does not claim a growth of the quality
// of translation, of parsing or of an end-to-end answer. The unit has no
// saving and loading of its state, so a cold restoration, an ablation and
// continued training are neither checked nor asserted here. No semantic
// model is used: the narrowing relies on how the parameter's type is written, not on
// name resolution, shadowing or an interprocedural nullness analysis.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using SemanticCompiler;
using SemanticCompiler.Prediction;
using Xunit.Abstractions;

public sealed class NullGuardLabelNarrowingTests
{
    // Output into the run journal: the training readings before and after are taken from it.
    private readonly ITestOutputHelper _output;

    // xUnit passes the output sink; it is needed for the training readings.
    public NullGuardLabelNarrowingTests(ITestOutputHelper output) => _output = output;

    // ── The unchanging data of the card ────────────────────────────────────

    // The unrelated integer family: a comparison of magnitude by a plain int parameter.
    // It is exactly here that the label was false: the null check advice disappeared.
    private const string T01 = "class L1{int F(string? x,int n){if(n is >0)return x.Length;return 0;}}";
    private const string T02 = "class L2{int G(string? a,int count){if(count is >1)return a.Length;return 1;}}";
    private const string T03 = "class L3{int H(string? text,int size){if(size is >2)return text.Length;return 2;}}";

    // The null literal family: real protection, the advice must disappear.
    private const string T04 = "class L4{int F(string? x){if(x==null)return 0;return x.Length;}}";
    private const string T05 = "class L5{int G(string? a){if(a==null)return 1;return a.Length;}}";
    private const string T06 = "class L6{int H(string? text){if(text==null)return 2;return text.Length;}}";

    // The type pattern family: the advice must disappear after the narrowing too.
    private const string T07 = "class L7{int F(object? x){if(x is string s)return s.Length;return 0;}}";
    private const string T08 = "class L8{int G(object? a){if(a is string b)return b.Length;return 1;}}";
    private const string T09 = "class L9{int H(object? value){if(value is string text)return text.Length;return 2;}}";

    // The nullable integer family: the pattern protects the parameter itself,
    // so the narrowing must NOT affect it. This is the main guard against over-narrowing.
    private const string T10 = "class L10{int F(int? x){if(x is >0)return x.Value;return 0;}}";
    private const string T11 = "class L11{int G(int? a){if(a is >1)return a.Value;return 1;}}";
    private const string T12 = "class L12{int H(int? value){if(value is >2)return value.Value;return 2;}}";

    // The target query: the same unrelated integer family with other names.
    private const string Q1 = "class Q1{int Read(string? item,int limit){if(limit is >3)return item.Length;return 3;}}";
    // Three control queries: one for each family that is kept.
    private const string Q2 = "class Q2{int Read(string? item){if(item==null)return 3;return item.Length;}}";
    private const string Q3 = "class Q3{int Read(object? item){if(item is string content)return content.Length;return 3;}}";
    private const string Q4 = "class Q4{int Read(int? item){if(item is >3)return item.Value;return 3;}}";

    // The twelve training rows in the same order in which the writer accepts them.
    private static readonly string[] TrainingSources =
        [T01, T02, T03, T04, T05, T06, T07, T08, T09, T10, T11, T12];

    // The independent reference of the labels: the three unrelated integer rows require the null
    // check advice, the other nine do not require it.
    private static readonly int[] GoldTrainingLabels =
    [
        ActionLabelGenerator.ADD_NULL_CHECK, ActionLabelGenerator.ADD_NULL_CHECK, ActionLabelGenerator.ADD_NULL_CHECK,
        ActionLabelGenerator.ADD_METHOD, ActionLabelGenerator.ADD_METHOD, ActionLabelGenerator.ADD_METHOD,
        ActionLabelGenerator.ADD_METHOD, ActionLabelGenerator.ADD_METHOD, ActionLabelGenerator.ADD_METHOD,
        ActionLabelGenerator.ADD_METHOD, ActionLabelGenerator.ADD_METHOD, ActionLabelGenerator.ADD_METHOD
    ];

    // The reader's production threshold: below four trained rows it stays silent (facade:383).
    private const int ReaderTrainingFloor = 4;

    // ── The decisive check: the very essence of the narrowing ──────────────

    // Failed before the change: all four rows received the advice "add a method" instead of
    // the null check advice, because a comparison of magnitude by
    // a plain integer counted as protection against null.
    [Fact]
    public void DirectIntRelationalPattern_IsNotANullGuard_SoTheLessonSurvives()
    {
        // The readings are gathered over all the rows of the family BEFORE any comparison,
        // otherwise the journal would break off at the very first false label.
        var actual = new List<string>();
        // Each row of the unrelated integer family is labelled separately.
        foreach (var (name, source) in new[] { ("T01", T01), ("T02", T02), ("T03", T03), ("Q1", Q1) })
        {
            // The labeller is called exactly once per row: it is the teacher.
            var label = ActionLabelGenerator.Label(source);
            // The actual label goes into the journal, not only the outcome of the comparison.
            _output.WriteLine($"{name}: метка={ActionLabelGenerator.Labels[label]}");
            // The reading is saved for comparing the whole panel.
            actual.Add(ActionLabelGenerator.Labels[label]);
        }

        // The expectation is independent: the member access is not protected against null,
        // so all four rows must receive the null check advice.
        var expected = Enumerable.Repeat(
            ActionLabelGenerator.Labels[ActionLabelGenerator.ADD_NULL_CHECK], actual.Count).ToList();
        // A comparison by whole panels: the failure report shows all four labels.
        Assert.Equal(expected, actual);
    }

    // ── The families that are kept: they pass on both states of the product ──

    // A null literal is real protection: the advice must disappear both before and after.
    [Fact]
    public void NullLiteralGuard_StillSuppressesTheLesson()
    {
        // The three training rows and its control query are checked in one list.
        foreach (var source in new[] { T04, T05, T06, Q2 })
            // The absence of the null check advice is expected.
            Assert.Equal(ActionLabelGenerator.ADD_METHOD, ActionLabelGenerator.Label(source));
    }

    // A type pattern is not a comparison of magnitude, so the narrowing does not take it.
    [Fact]
    public void TypePattern_StillSuppressesTheLesson()
    {
        // The three training rows and the control query of this family.
        foreach (var source in new[] { T07, T08, T09, Q3 })
            // The advice must be absent: a type pattern excludes null.
            Assert.Equal(ActionLabelGenerator.ADD_METHOD, ActionLabelGenerator.Label(source));
    }

    // The main guard against over-narrowing: for a nullable integer a comparison
    // of magnitude really does cut off null, and it must not be excluded.
    [Fact]
    public void NullableIntRelationalPattern_StillSuppressesTheLesson()
    {
        // The three training rows and the control query with the parameter type `int?`.
        foreach (var source in new[] { T10, T11, T12, Q4 })
            // The advice must be absent: otherwise the narrowing has touched a legitimate guard.
            Assert.Equal(ActionLabelGenerator.ADD_METHOD, ActionLabelGenerator.Label(source));
    }

    // ── The anchors of non-emptiness: they prove that the lesson is there and recognition hid it ──

    // The first anchor: the same comparison of magnitude written with an ordinary operator already
    // gives the advice on BOTH states of the product. So the data and the priority branch
    // are in place, while what hid the advice was exactly the recognition of the pattern notation.
    [Fact]
    public void NonPatternIntComparison_AlreadyKeepsTheLesson_OnBothProductStates()
    {
        // The same row, but the condition is written as `n>0` and not as `n is >0`.
        const string sameCheckWithoutPattern = "class L1{int F(string? x,int n){if(n>0)return x.Length;return 0;}}";
        // The advice must be there both before the change and after: there is no pattern matching here.
        Assert.Equal(ActionLabelGenerator.ADD_NULL_CHECK, ActionLabelGenerator.Label(sameCheckWithoutPattern));
    }

    // The second anchor: the same body without a condition at all gives the same advice on both
    // states. There is exactly one difference from the training row, the wrapper of the condition.
    [Fact]
    public void SameBodyWithoutAnyCondition_KeepsTheLesson_OnBothProductStates()
    {
        // The same member access but without any condition around it.
        const string sameBodyNoCondition = "class L1{int F(string? x,int n){return x.Length;}}";
        // The advice must be there on both states of the product.
        Assert.Equal(ActionLabelGenerator.ADD_NULL_CHECK, ActionLabelGenerator.Label(sameBodyNoCondition));
    }

    // The third anchor: the feature vector of the target query equals bit for bit the vectors of its
    // own training family. So the query gets precisely into its own
    // three neighbours, and correcting their labels must change its answer.
    [Fact]
    public void QueryVectorMatchesItsOwnFamily_OnBothProductStates()
    {
        // The vector of the target query is computed by the product feature builder.
        var queryVector = ActionLabelGenerator.FeatureVector(Q1);
        // It is compared with each of the three rows of its own family.
        foreach (var (name, source) in new[] { ("T01", T01), ("T02", T02), ("T03", T03) })
        {
            // The vector of a training row is computed by the same builder.
            var trainVector = ActionLabelGenerator.FeatureVector(source);
            // The equality is element by element: the label change does not affect the features.
            Assert.Equal(queryVector.Length, trainVector.Length);
            // The bit-for-bit equality of each feature proves that the query gets into its own family.
            for (var index = 0; index < queryVector.Length; index++)
                Assert.Equal(
                    BitConverter.SingleToInt32Bits(queryVector[index]),
                    BitConverter.SingleToInt32Bits(trainVector[index]));
            // The fact of a match with a particular training row goes into the journal.
            _output.WriteLine($"вектор Q1 побитово равен вектору {name}");
        }
    }

    // The other labels are not affected by the narrowing: the loop advice and the extraction advice.
    [Fact]
    public void OtherLabelFamilies_AreNotTouchedByTheNarrowing()
    {
        // A collection in the parameters without a loop in the body gives the loop advice.
        Assert.Equal(
            ActionLabelGenerator.ADD_LOOP,
            ActionLabelGenerator.Label("class C{void P(System.Collections.Generic.IEnumerable<int> items){var x=1;}}"));
        // A member access without any protection still gives the null check advice:
        // this is the word-for-word expectation of an already existing product check.
        Assert.Equal(
            ActionLabelGenerator.ADD_NULL_CHECK,
            ActionLabelGenerator.Label("public sealed class C { public void Process(string s) { var len = s.Length; } }"));
        // A row without a member access and without a collection gives the method advice.
        Assert.Equal(
            ActionLabelGenerator.ADD_METHOD,
            ActionLabelGenerator.Label("class C{int P(int n){return n;}}"));
    }

    // ── The training run: the real product writer and the real reader ───────

    // Failed before the change: the neighbours of the target query were three rows with a false label,
    // so the trained memory answered "add a method" instead of the null check advice.
    [Fact]
    public void TrainedMemoryAnswersTheTargetQueryThroughProductWriterAndReader()
    {
        // One cold facade per run: the option of reading a file's label is switched on explicitly.
        var facade = new SemanticCompilerFacade(options: new SemanticCompilerOptions
        {
            UseFileActionKnn = true,   // switches on the file label reader
            UseRegexPreprocessor = false, // extraneous transformations are off
            UseMethodKnn = false,      // a foreign unit takes no part in the run
            UseStructuralKnn = false   // a foreign unit takes no part in the run
        });

        // The real product reader is taken by the exact signature, not copied.
        var reader = typeof(SemanticCompilerFacade).GetMethod(
            "PredictFileAction",
            BindingFlags.Instance | BindingFlags.NonPublic,
            [typeof(string), typeof(StackLabel)]);
        // The absence of the reader is a setup error, not a failure of the product.
        Assert.NotNull(reader);

        // The readings before training are gathered in full, then compared.
        var beforeTraining = new List<string>();
        // Before training the reader must stay silent: there are fewer trained rows than the threshold.
        foreach (var (name, query) in new[] { ("Q1", Q1), ("Q2", Q2), ("Q3", Q3), ("Q4", Q4) })
        {
            // The same reader on the same facade, the language is set explicitly.
            var before = reader!.Invoke(facade, [query, StackLabel.CSharp]) as string;
            // The reading before training goes into the run journal.
            _output.WriteLine($"ДО обучения {name}: {before ?? "(молчит)"}");
            // The reading is saved for comparing the whole panel.
            beforeTraining.Add(before ?? "(молчит)");
        }

        // The silence before training is the facade's protection, not a trained answer.
        Assert.Equal(Enumerable.Repeat("(молчит)", 4).ToList(), beforeTraining);

        // Exactly one real training run on the twelve training rows.
        facade.TrainFileActionKnn(TrainingSources);

        // The student's memory is read only for a snapshot, without writing into it.
        var predictor = PrivateField<FileActionKnnPredictor>(facade, "_fileActionKnn");
        // Twelve rows must lie in the memory: the writer did not discard a single one.
        Assert.Equal(TrainingSources.Length, predictor.TrainingSize);
        // The reader's threshold is known to be passed, otherwise the answer would be silence.
        Assert.True(predictor.TrainingSize >= ReaderTrainingFloor);

        // The expected answers after training: the target query receives the null
        // check advice, the three controls stay with the method advice.
        var expected = new (string Name, string Query, int Label)[]
        {
            ("Q1", Q1, ActionLabelGenerator.ADD_NULL_CHECK),
            ("Q2", Q2, ActionLabelGenerator.ADD_METHOD),
            ("Q3", Q3, ActionLabelGenerator.ADD_METHOD),
            ("Q4", Q4, ActionLabelGenerator.ADD_METHOD)
        };

        // The readings after training are gathered in full, then compared.
        var afterTraining = new List<string>();
        // Each query goes through the same product reader after training.
        foreach (var (name, query, _) in expected)
        {
            // The actual answer of the trained memory through the reader's production route.
            var answer = reader!.Invoke(facade, [query, StackLabel.CSharp]) as string;
            // The reading after training goes into the run journal.
            _output.WriteLine($"ПОСЛЕ обучения {name}: {answer ?? "(молчит)"}");
            // The reading is saved for comparing the whole panel.
            afterTraining.Add(answer ?? "(молчит)");
        }

        // A comparison by whole panels: the failure report shows all four answers.
        Assert.Equal(
            expected.Select(row => ActionLabelGenerator.Labels[row.Label]).ToList(),
            afterTraining);
    }

    // Failed before the change: the memory held nine right labels out of twelve.
    [Fact]
    public void TrainedMemoryKeepsTwelveRowsAndChangesOnlyTheUnrelatedIntFamily()
    {
        // A separate cold facade: the training run of this check is independent.
        var facade = new SemanticCompilerFacade(options: new SemanticCompilerOptions { UseFileActionKnn = true });
        // Exactly one real training run on the same twelve rows.
        facade.TrainFileActionKnn(TrainingSources);

        // The memory is read only for a snapshot of the rows actually written.
        var predictor = PrivateField<FileActionKnnPredictor>(facade, "_fileActionKnn");
        // The snapshot is taken from the same private field that stores the trained pairs.
        var rows = PrivateField<List<(float[] Features, int Label)>>(predictor, "_train");
        // Twelve rows: not a single training row is lost or doubled.
        Assert.Equal(GoldTrainingLabels.Length, rows.Count);

        // The whole panel of actual labels is gathered BEFORE the comparison so that the training
        // readings get into the journal in full both on the old code and on the new.
        var actualLabels = new List<string>();
        // The actual labels are read from the memory in the training order.
        for (var index = 0; index < rows.Count; index++)
        {
            // The name of a row is restored by its place in the training order.
            var rowName = $"T{index + 1:00}";
            // The actual label of this row in the trained memory.
            var actual = rows[index].Label;
            // The reading goes into the journal: this shows which labels changed.
            _output.WriteLine($"{rowName}: метка в памяти={ActionLabelGenerator.Labels[actual]}");
            // There must be exactly thirty features: the label change does not alter them.
            Assert.Equal(30, rows[index].Features.Length);
            // The reading is saved for comparing the whole panel.
            actualLabels.Add(ActionLabelGenerator.Labels[actual]);
        }

        // A comparison by whole panels: the failure report shows all twelve labels.
        Assert.Equal(GoldTrainingLabels.Select(label => ActionLabelGenerator.Labels[label]).ToList(), actualLabels);

        // The nine rows that are kept must stay with the method advice: this is
        // the proof that the narrowing changed exactly the unrelated integer family.
        for (var index = 3; index < rows.Count; index++)
            // Not a single row of T04–T12 received the null check advice.
            Assert.NotEqual(ActionLabelGenerator.ADD_NULL_CHECK, rows[index].Label);
    }

    // Reading a private field only for a snapshot: no writing into the fields is performed.
    private static T PrivateField<T>(object owner, string fieldName)
    {
        // The field is looked up by its exact name on the actual type of the owner.
        var field = owner.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // The absence of the field is a setup error of the check, not a failure of the product.
        Assert.NotNull(field);
        // The value is cast to the expected type; a substituted type would be an error.
        return (T)field!.GetValue(owner)!;
    }
}
