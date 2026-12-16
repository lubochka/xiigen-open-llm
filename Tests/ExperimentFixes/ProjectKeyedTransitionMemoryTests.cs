// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer of experiment 72 "the project condition in the transition memory"
// (the report experiments-v2/RP01-MICRO/P7201/results/attempt-0001/report.md,
// the top entry in docs/plans/replanning-possible-diffs/required-changes.md).
//
// What is checked here, in human terms. The transition memory learns from lessons
// "current action -> next action" and then answers with the most frequent
// continuation. The lessons come from files of different projects. While the key of the memory is
// only the current action, the lessons of two projects are added into one key, and for a
// request of one project the memory has to choose one continuation out of two
// legitimate ones, that is, in half of the cases it returns the law of a foreign project.
// The measured trace of this defect: for the request "second project, saving" the shared
// table returned "loading", while loading does not occur in the second project
// even once.
//
// Three invariants, one for each change of the work order:
//   1) each extracted pair carries the identifier of its own project;
//   2) on data with a deliberate conflict each project gets ITS OWN law;
//   3) in the absence of a record the answer is distinguishable from the legitimate label 0.
//
// Why the check is written through reflection and not by a direct call. It must
// build and fail ON VALUES both before the change and after it. A direct call of the
// new composite key would not build on the old code, and a red run
// would prove only the absence of the method and not the behaviour of the mechanism. So
// the check finds the product methods by name, reads their actual form and
// fills in the arguments by the types of the parameters. It does not prescribe the form:
// what is accepted as the sign of "there is no record" is a separate output parameter, a return
// with a success flag, and a value outside the range of the labels.
//
// What this check does NOT prove: it does not measure the quality of training, does not
// work on long sets and touches neither the choice on a tie nor the gate
// of an unknown project: these are the subjects of separate sub-cases of the experiment.
namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Collections;
using System.Reflection;

public sealed class ProjectKeyedTransitionMemoryTests
{
    // The predicate labels of the product extractor
    // (12.SemanticCompiler/Compression/LogicExtractor.cs): 0 — NULL_GUARD
    // ("null check"), 7 is ASSIGN, 9 is CALL, 11 is RETURN, 20 is LOG_OP.
    // Zero is named separately, because it is precisely the one that collides with a refusal.
    private const int NullGuard = 0;
    private const int Assign = 7;
    private const int Call = 9;
    private const int Return = 11;
    private const int LogOp = 20;

    // The two projects of the lesson. The names are arbitrary: what matters is only that they are different and that
    // one and the same current predicate has different legitimate continuations in them.
    private const string FirstProject = "project-A";
    private const string SecondProject = "project-B";

    // The product type under check. We take it by type and not by string, so that
    // a renaming of the class breaks the build of the check and does not quietly skip it.
    private static readonly Type Adaptor = typeof(ExperimentsV2.E28ProjectAdaptor);

    // The lessons with a deliberate conflict. The current predicate 0 leads to 11 in the first
    // project and to 9 in the second one; the counters are deliberately unequal (3 against 2), so that on
    // a shared key the winner is determined by the number of observations and not by the order
    // of enumerating the dictionary: otherwise a red run would depend on the order of the lessons.
    // The lesson 11 -> 0 is added so that label 0 is a legitimate ANSWER of this memory:
    // without it the third invariant would have nothing to confuse with a refusal.
    private static IReadOnlyList<(string Project, int Current, int Next)> ConflictLessons() =>
    [
        (FirstProject, NullGuard, Return),
        (FirstProject, NullGuard, Return),
        (FirstProject, NullGuard, Return),
        (FirstProject, Return, NullGuard),
        (SecondProject, NullGuard, Call),
        (SecondProject, NullGuard, Call),
        (SecondProject, Call, Assign),
    ];

    // ── Change 1: the project affiliation reaches the pairs ───────────────────────
    [Fact]
    public void ExtractedPairsCarryTheirOwnProject()
    {
        // Two separate calls, one file per project: then the expected
        // identifier of each pair is known exactly, without guesses about which
        // predicate came from which file.
        var firstPairs = Extract(("21.AgentInfrastructure/Logical/Unit.cs", SampleSource, FirstProject));
        var secondPairs = Extract(("22.AgentAlgorithms/Context/Router.cs", SampleSource, SecondProject));

        Assert.True(firstPairs.Count > 0, "извлекатель не дал ни одной пары на учебном тексте первого проекта");
        Assert.True(secondPairs.Count > 0, "извлекатель не дал ни одной пары на учебном тексте второго проекта");

        // Each pair must carry the identifier of its own and only its own project.
        var firstSeen = ProjectsOf(firstPairs);
        var secondSeen = ProjectsOf(secondPairs);

        Assert.All(firstSeen, p => Assert.Equal(FirstProject, p));
        Assert.All(secondSeen, p => Assert.Equal(SecondProject, p));
        Assert.Equal(firstPairs.Count, firstSeen.Count);
        Assert.Equal(secondPairs.Count, secondSeen.Count);
    }

    // ── Change 2: on a conflict each project gets its own law ──────────────
    [Fact]
    public void EachProjectGetsItsOwnLawOnAConflictingKey()
    {
        var memory = Train(ConflictLessons());

        // The first project: after a "null check" a return is legitimate.
        var first = Ask(memory, FirstProject, NullGuard);
        // The second project: after the same "null check" a call is legitimate.
        var second = Ask(memory, SecondProject, NullGuard);

        Assert.True(first.Found, $"память не ответила на запрос ({FirstProject}, {NullGuard}): {first.Shape}");
        Assert.True(second.Found, $"память не ответила на запрос ({SecondProject}, {NullGuard}): {second.Shape}");

        Assert.Equal(Return, first.Label);

        // The main line of the red run: on the old shared key what is returned
        // here is the law of the first project (11), because it has more
        // observations, although the continuation 11 does not occur in the second project even once.
        Assert.True(
            second.Label == Call,
            $"на запрос ({SecondProject}, {NullGuard}) память вернула {second.Label}, " +
            $"ожидался {Call}; значение {Return} — это дословно закон проекта {FirstProject}, " +
            $"которого во втором проекте нет ни в одном уроке. Ключ памяти не разделён по проекту.");
    }

    // ── Change 3: a refusal is distinguishable from the legitimate label "null check" ────────
    [Fact]
    public void MissingRecordIsDistinguishableFromTheLegalZeroLabel()
    {
        var lessons = ConflictLessons();
        var memory = Train(lessons);

        // Label 0 is a legitimate ANSWER of this memory: the lesson 11 -> 0 was taught to it.
        Assert.Contains(lessons, l => l.Next == NullGuard);

        // The predicate 20 does not occur as the current one in any lesson, so
        // there is no record for it either in its own project or on the fallback path.
        Assert.DoesNotContain(lessons, l => l.Current == LogOp);

        var answer = Ask(memory, FirstProject, LogOp);

        Assert.False(
            !answer.HasFoundFlag && answer.Label == NullGuard,
            $"при отсутствии записи механизм вернул {answer.Label} и не вернул признака «записи нет» " +
            $"({answer.Shape}); {NullGuard} — законная метка «проверка на пустое», которой эта же память " +
            "отвечает на урок 11 -> 0, поэтому отказ неотличим от предсказания.");

        Assert.False(answer.Found, $"записи нет, но механизм сообщил, что ответ найден: {answer.Shape}");
    }

    // ── The support of the check: calling the product methods by their actual form ─────

    // A training text of one file. It contains "== null" and ".Fail(", for which the
    // product extractor has direct text rules, so there are guaranteed to be no fewer than
    // two predicates, and at least one pair exists.
    private const string SampleSource =
        "public OperationResult<int> Handle(string input)\n" +
        "{\n" +
        "    if (input == null) return OperationResult<int>.Fail(\"empty\");\n" +
        "    var value = Convert(input);\n" +
        "    return OperationResult<int>.Ok(value);\n" +
        "}\n";

    // We look for the product method by a part of its name. A part of the name and not the exact name
    // is needed because a local function compiles into a method with a mangled
    // name of the form "<Run>g__Predict|0_0", and the check must find it too.
    private static (MethodInfo Method, object? Target) Find(string nameFragment)
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        var found = Adaptor.GetMethods(Any)
            .Where(m => m.Name.Contains(nameFragment, StringComparison.Ordinal))
            .OrderBy(m => m.Name.Length)
            .ToList();

        Assert.True(
            found.Count > 0,
            $"в типе {Adaptor.FullName} нет метода с именем, содержащим «{nameFragment}»");

        var method = found[0];
        // A static method is called without a receiver; an instance one on a new
        // object: the mechanism holds no state between calls.
        return (method, method.IsStatic ? null : Activator.CreateInstance(Adaptor));
    }

    // Assembles a tuple of the needed form: the values are filled in by the number of fields, while
    // the form is set by the product method itself and not by this check.
    private static object MakeTuple(Type tupleType, params object[] values)
    {
        int arity = tupleType.GetGenericArguments().Length;
        Assert.True(
            arity == values.Length,
            $"кортеж {tupleType} ожидает {arity} полей, а проверка подготовила {values.Length}");
        return Activator.CreateInstance(tupleType, values)!;
    }

    // Calls the product extraction of pairs on the given files.
    private static List<object> Extract(params (string Path, string Text, string Project)[] files)
    {
        var (method, target) = Find("ExtractPredPairs");
        var parameters = method.GetParameters();
        Assert.True(parameters.Length == 1, $"извлечение пар ожидалось с одним параметром, а их {parameters.Length}");

        var fileTuple = parameters[0].ParameterType.GetGenericArguments()[0];
        int arity = fileTuple.GetGenericArguments().Length;
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(fileTuple))!;

        foreach (var file in files)
        {
            // The old form of a file is (path, text); the new one is (path, text, project).
            list.Add(arity >= 3
                ? MakeTuple(fileTuple, file.Path, file.Text, file.Project)
                : MakeTuple(fileTuple, file.Path, file.Text));
        }

        var result = method.Invoke(target, [list]);
        Assert.NotNull(result);
        return ((IEnumerable)result!).Cast<object>().ToList();
    }

    // Reads the project identifier from each extracted pair. If the pair has not
    // a single string field, the project affiliation did not reach the pairs, and
    // the message names the actual form of the pair and not an absent method.
    private static List<string> ProjectsOf(List<object> pairs)
    {
        var projects = new List<string>();
        foreach (var pair in pairs)
        {
            var fields = pair.GetType().GetFields();
            var text = fields.FirstOrDefault(f => f.FieldType == typeof(string));
            Assert.True(
                text is not null,
                "в извлечённой паре нет строкового поля с идентификатором проекта — принадлежность файла " +
                "к проекту потеряна до построения памяти; фактические поля пары: " +
                string.Join(", ", fields.Select(f => $"{f.Name}:{f.FieldType.Name}")));
            projects.Add((string)text!.GetValue(pair)!);
        }
        return projects;
    }

    // Trains the product memory on the lessons. If the product key does not yet carry
    // the project, the project is discarded: exactly the same loss that happens
    // today on the product path, and the training goes on the same lessons.
    private static (object Model, Type ModelType) Train(
        IReadOnlyList<(string Project, int Current, int Next)> lessons)
    {
        var (method, target) = Find("BuildBigram");
        var pairTuple = method.GetParameters()[0].ParameterType.GetGenericArguments()[0];
        int arity = pairTuple.GetGenericArguments().Length;

        if (arity >= 3)
        {
            Assert.Equal(typeof(string), pairTuple.GetGenericArguments()[0]);
        }

        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(pairTuple))!;
        foreach (var lesson in lessons)
        {
            list.Add(arity >= 3
                ? MakeTuple(pairTuple, lesson.Project, lesson.Current, lesson.Next)
                : MakeTuple(pairTuple, lesson.Current, lesson.Next));
        }

        var model = method.Invoke(target, [list]);
        Assert.NotNull(model);
        return (model!, method.ReturnType);
    }

    // One answer of the memory: the label, the flag "a record is found" and the actual form
    // of the answer; the form gets into the failure message as evidence.
    private readonly record struct Answer(bool HasFoundFlag, bool Found, int Label, string Shape);

    // Queries the product prediction. The arguments are filled in by the types
    // of the parameters: the memory and the fallback path receive one and the same memory (this is how
    // the product baseline pass calls it too), the string is the project, the number is the current
    // predicate. The flag "there is no record" is read from any of the three permitted
    // forms: an output parameter, a return with a success flag, a tuple.
    private static Answer Ask((object Model, Type ModelType) memory, string project, int current)
    {
        var (method, target) = Find("Predict");
        var parameters = method.GetParameters();
        var args = new object?[parameters.Length];
        var byRef = new List<int>();

        for (int i = 0; i < parameters.Length; i++)
        {
            var type = parameters[i].ParameterType;
            if (type.IsByRef) { byRef.Add(i); args[i] = null; continue; }
            if (type == memory.ModelType) { args[i] = memory.Model; continue; }
            if (type == typeof(string)) { args[i] = project; continue; }
            if (type == typeof(int)) { args[i] = current; continue; }

            Assert.Fail($"у предсказания параметр {parameters[i].Name}:{type} — проверка не умеет его заполнить");
        }

        var returned = method.Invoke(target, args);

        bool hasFlag = false;
        bool found = true;
        int label = int.MinValue;
        bool labelRead = false;
        var shape = new List<string>();

        // The output parameters: the Boolean one is the "found" flag, the numeric one is the label.
        foreach (int i in byRef)
        {
            var element = parameters[i].ParameterType.GetElementType()!;
            if (element == typeof(bool))
            {
                hasFlag = true;
                found = (bool)args[i]!;
                shape.Add($"выходной признак {parameters[i].Name}={found}");
            }
            else if (element == typeof(int))
            {
                label = (int)args[i]!;
                labelRead = true;
                shape.Add($"выходная метка {parameters[i].Name}={label}");
            }
        }

        if (method.ReturnType == typeof(bool))
        {
            hasFlag = true;
            found = (bool)returned!;
            shape.Add($"возврат признака успеха={found}");
        }
        else if (method.ReturnType == typeof(int))
        {
            if (!labelRead) { label = (int)returned!; labelRead = true; }
            shape.Add($"возврат метки={label}");
        }
        else
        {
            // The tuple: the Boolean field is the flag, the numeric one is the label.
            foreach (var field in method.ReturnType.GetFields())
            {
                var value = field.GetValue(returned);
                if (field.FieldType == typeof(bool))
                {
                    hasFlag = true;
                    found = (bool)value!;
                    shape.Add($"поле возврата {field.Name}={found}");
                }
                else if (field.FieldType == typeof(int))
                {
                    label = (int)value!;
                    labelRead = true;
                    shape.Add($"поле возврата {field.Name}={label}");
                }
            }
        }

        Assert.True(labelRead, $"из ответа предсказания не удалось прочитать метку; форма: {method}");

        // A value outside the range of the extractor's labels (0..21) is also a legitimate
        // sign of "there is no record", and then no separate flag is required.
        if (!hasFlag && (label < 0 || label > 21))
        {
            hasFlag = true;
            found = false;
            shape.Add("метка вне области 0..21 — это признак «записи нет»");
        }

        return new Answer(hasFlag, found, label, string.Join("; ", shape));
    }
}
