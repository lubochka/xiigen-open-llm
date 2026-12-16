// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Coverage of a prepared ("warm") start of the training: card 107 in the folder
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments.
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS. A network is taught to predict the next step
// of a method from the current one: it is shown the pair "the current step → the next step", and one
// training step moves the weights towards the right answer. First it is shown
// the old lesson (the files of project A), then the new lesson (the files of project B). The acceptance
// has one question: does the new training continue THE VERY SAME memory in which
// the old lesson already lies, or are these just two separate, newly created runs.
// The card says directly: a comparison of two newly created models does NOT confirm the continuation
// of one memory. Therefore one instance of the network lives here: it
// is prepared with the old lesson, the former right answer is read in it before the new dose,
// and in the same instance after it.
//
// WHAT THIS ACCEPTANCE DOES NOT ASSERT. It does not promise a full retention of the old
// skill: the formerly right transition is only READ after the new dose, a hit on
// it is not required. It does not call an improvement on a repeatedly presented
// input a generalisation. It does not require that the wrong answers stay unchanged.
// It says nothing about a gain on unknown inputs.
//
// WHY THERE IS NO LOADING OF A SAVED STATE HERE. The chosen interface
// (35.ExperimentsV2/Core/ProbeNeuralNetwork.cs) has exactly three public members:
// the constructor (line 56), TrainStep (line 71) and Evaluate (line 173).
// It has no loader, no export and no access to the state. A portable state and
// the saving on a repeated preparation belong to card 101 and not to this acceptance,
// so the trained "before" is created right here, in the process, on one instance, and
// it is precisely its continuation that is checked.
//
// THE READER OF THE ANSWER. One labelled transition is read by the public Evaluate on a window
// of two steps, the same way as the live code
// 35.ExperimentsV2/Experiments/E31ContinuousLoopV2.cs:50 already does it. Such a reading gives
// exactly a hit or a miss; the specific predicted class is not restored from one zero
// of accuracy, and the private Predict is not exposed.
namespace LlmFromScratch.Tests;

using System.Globalization;
using System.Text;
using System.Text.Json;
using ExperimentsV2;
using Xunit;

// The acceptance of a prepared start: the continuation of one memory plus two readings.
public sealed class ProbeWarmStartLearningTests
{
    // The size of the model's vocabulary pinned by the card: six used places out of twenty-two.
    private const int VocabSize = 22;
    // The size of the hidden layer pinned by the card.
    private const int HiddenSize = 32;
    // The learning rate pinned by the card for this set.
    private const float LearningRate = 0.05f;
    // The seed of the random initial state pinned by the card.
    private const int Seed = 42;

    // CORRUPTION POINT (a). True means the continuation of ONE memory; false creates
    // a second fresh instance instead of the continuation: the check of the memory's identity
    // must turn red.
    private static readonly bool ContinueTheSameMemory = true;

    // CORRUPTION POINT (b). True means that the formerly right transition is read
    // after the dose; false leaves the retention unchecked: the acceptance must
    // turn red, because it is defined as TWO readings.
    private static readonly bool ReadTheRetainedTransition = true;

    // CORRUPTION POINT (c). The limit of the search for the minimal dose of the new lesson; zero
    // means that there is no new training at all: the requirement of non-zero training
    // must turn red.
    private const int MinimalNewLessonPassCap = 20;

    // The limit of the search for the minimal preparation: beyond this number of passes we do not look for a start.
    private const int SetupPassCap = 400;

    // A training file of the set: the file name, the project and the strict sequence of the method's steps.
    private sealed record TrainFile(string FileId, string ProjectId, int[] Tokens);

    // One training transition: a stable row name, the file, the project, the input and the target.
    private sealed record Transition(string RowId, string FileId, string ProjectId, int Input, int Target);

    // The closed dictionary of the set: six steps of a method, carried over from the experiment unchanged.
    private static readonly string[] PredicateNames =
        { "NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT" };

    // The preparation is only the files f1 and f2 of project A; carried over from the experiment unchanged.
    private static readonly TrainFile[] WarmFiles =
    {
        new("f1", "A", new[] { 0, 1, 0, 1 }),
        new("f2", "A", new[] { 2, 3, 2, 3 }),
    };

    // The new training is only the files f3 and f4 of project B; carried over from the experiment unchanged.
    private static readonly TrainFile[] NewFiles =
    {
        new("f3", "B", new[] { 0, 3, 0, 3 }),
        new("f4", "B", new[] { 4, 5, 4, 5 }),
    };

    // The independent exam of the set: four rows that do not take part in the training.
    private static readonly (string RowId, string SourceId, string ProjectId, int Input, int Gold)[] ExamSpecs =
    {
        ("e-t1", "t1", "A", 0, 1),
        ("e-t2", "t2", "A", 2, 3),
        ("e-t3", "t3", "B", 0, 3),
        ("e-t4", "t4", "B", 4, 5),
    };

    // The training transitions of a file are neighbouring elements, strictly in the order they follow.
    private static Transition[] BuildTransitions(TrainFile[] files)
    {
        // The accumulator of rows: the name of a row stays stable between runs.
        var rows = new List<Transition>();
        // Each file of the set gives its own transitions.
        foreach (var file in files)
            // A pair is taken from neighbouring steps of a method, the last step has no target.
            for (int position = 0; position < file.Tokens.Length - 1; position++)
                // The name of a row is made up of the file and the number of the pair: this is how it is visible in the evidence.
                rows.Add(new Transition(
                    file.FileId + "-p" + (position + 1).ToString(CultureInfo.InvariantCulture),
                    file.FileId,
                    file.ProjectId,
                    file.Tokens[position],
                    file.Tokens[position + 1]));
        // The ready list of transitions is given to the caller.
        return rows.ToArray();
    }

    // Reading ONE labelled transition by the ordinary reader of the result.
    private static bool TransitionIsHit(ProbeNeuralNetwork network, Transition row)
        // A window of two steps gives exactly one comparison: one is a hit, zero is a miss.
        => network.Evaluate(new[] { row.Input, row.Target }) > 0.0;

    // The inputs for which the old and the new lesson require different targets.
    private static Dictionary<int, (int OldTarget, int NewTarget)> FindConflictingInputs(
        Transition[] oldLesson,
        Transition[] newLesson)
    {
        // The accumulator of the conflicts found, by input.
        var conflicts = new Dictionary<int, (int OldTarget, int NewTarget)>();
        // Each old transition is compared with the new lesson.
        foreach (var oldRow in oldLesson)
            // Among the new transitions the same input with another target is looked for.
            foreach (var newRow in newLesson)
                // The input matched and the target diverged: this is precisely a conflict of how the context is posed.
                if (oldRow.Input == newRow.Input && oldRow.Target != newRow.Target)
                    // The record is kept by input: repeated pairs of the same input change nothing.
                    conflicts[oldRow.Input] = (oldRow.Target, newRow.Target);
        // The ready map of conflicts is given to the caller.
        return conflicts;
    }

    // The root of the repository is looked for from the bottom up by the presence of the solution file.
    private static string? FindRepositoryRoot()
    {
        // The search starts from the directory of the built test.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        // The climb continues while there is somewhere to climb.
        while (directory is not null)
        {
            // The solution file marks the root of the project's working directory.
            if (File.Exists(Path.Combine(directory.FullName, "LlmFromScratch.sln")))
                // The root found is returned to the caller.
                return directory.FullName;
            // Otherwise the parent directory is checked.
            directory = directory.Parent;
        }
        // The root is not found: the evidence is simply not written, the acceptance does not depend on this.
        return null;
    }

    // The evidence of a step is written next to the other evidence of this work.
    private static void WriteStepEvidence(string fileName, string text)
    {
        // The root of the repository is needed in order to get into the evidence directory named by the work order.
        var root = FindRepositoryRoot();
        // Without the root the evidence is skipped: the acceptance must not fail because of the file system.
        if (root is null) return;
        // The evidence directory of this work is named whole by the work order.
        var folder = Path.Combine(root, "artifacts", "fbe", "TEST-P49-WARM", "warm-start-coverage", "steps");
        // The write is done when possible: a refusal of the file system does not change the verdict of the test.
        try
        {
            // The directory is created if it does not exist yet.
            Directory.CreateDirectory(folder);
            // The text is written in the UTF-8 encoding without a byte order mark and with a line break at the end.
            File.WriteAllText(Path.Combine(folder, fileName), text.TrimEnd('\n') + "\n", new UTF8Encoding(false));
        }
        catch (IOException)
        {
            // A refusal of writing the evidence deliberately does not affect the result of the acceptance.
        }
        catch (UnauthorizedAccessException)
        {
            // A refusal of the rights to write the evidence deliberately does not affect the result of the acceptance.
        }
    }

    [Fact]
    // The prepared start continues ONE memory, and after the minimal dose two
    // transitions are read: one new and one formerly right.
    public void WarmStartContinuesOneMemoryAndIsReadOnANewAndOnAPreviouslyCorrectTransition()
    {
        // The old lesson: six transitions from the files of project A.
        var oldLesson = BuildTransitions(WarmFiles);
        // The new lesson: six transitions from the files of project B.
        var newLesson = BuildTransitions(NewFiles);
        // The conflicting inputs are computed in advance: they are not fit as a retention anchor.
        var conflicts = FindConflictingInputs(oldLesson, newLesson);

        // The count of transitions is named directly: six in each lesson.
        Assert.Equal(6, oldLesson.Length);
        // The second lesson also has exactly six transitions.
        Assert.Equal(6, newLesson.Length);

        // A NEGATIVE CONTROL. A fresh UNtrained network does not receive a single
        // training step: it is needed only in order to prove that the future
        // "formerly right" answer is not a piece of luck of the initial seed.
        var networkAtBirth = new ProbeNeuralNetwork(VocabSize, HiddenSize, LearningRate, Seed);
        // An old transition with a non-conflicting input that misses at birth is fit as the anchor.
        var anchorCandidates = oldLesson
            .Where(row => !conflicts.ContainsKey(row.Input))
            .Where(row => !TransitionIsHit(networkAtBirth, row))
            .ToArray();
        // Without such a candidate the retention check would be a check of the seed and not of the memory.
        Assert.True(
            anchorCandidates.Length > 0,
            "ОПОРА УДЕРЖАНИЯ НЕ ДОКАЗУЕМА: у свежей необученной сети нет промаха на старом "
                + "переходе с неконфликтующим входом, поэтому правильный ответ после подготовки "
                + "нельзя отнести к обучению.");

        // THE PREPARATION. One instance of the network is that very memory whose continuation is checked.
        var memory = new ProbeNeuralNetwork(VocabSize, HiddenSize, LearningRate, Seed);
        // The counter of the preparation's updates: it also proves that the memory is not created anew.
        int setupUpdates = 0;
        // The counter of the preparation's passes: the minimal preparation is measured and not guessed.
        int setupPasses = 0;
        // A presentation in the preparation is recorded BEFORE the new step: the input, the target and the number of showings.
        var exposureBeforeNewStep = new Dictionary<string, int>();
        // The retention anchor: the first old transition that began to read correctly.
        Transition? anchorFound = null;
        // The passes are added one by one until a former right answer appears.
        while (anchorFound is null && setupPasses < SetupPassCap)
        {
            // One pass presents all six old transitions in their order.
            foreach (var row in oldLesson)
            {
                // The training step of the work's owner moves the weights of this very memory.
                memory.TrainStep(row.Input, row.Target);
                // The update is counted in the total expense of the preparation.
                setupUpdates++;
                // The presentation of the input and of the target is counted by the name of the row.
                exposureBeforeNewStep[row.RowId + " (" + PredicateNames[row.Input] + " -> " + PredicateNames[row.Target] + ")"] =
                    exposureBeforeNewStep.TryGetValue(
                        row.RowId + " (" + PredicateNames[row.Input] + " -> " + PredicateNames[row.Target] + ")",
                        out int already) ? already + 1 : 1;
            }
            // The pass is completed and counted.
            setupPasses++;
            // After a pass it is checked whether a former right answer has appeared.
            anchorFound = anchorCandidates.FirstOrDefault(row => TransitionIsHit(memory, row));
        }

        // Without a fit trained start the acceptance must turn red and must not weaken the requirement.
        Assert.True(
            anchorFound is not null,
            "ПРИГОДНОГО ОБУЧЕННОГО СТАРТА НЕТ: за " + SetupPassCap.ToString(CultureInfo.InvariantCulture)
                + " проходов подготовки ни один старый переход с неконфликтующим входом не стал "
                + "читаться правильно, поэтому продолжать нечего.");
        // Further on the anchor is used as a non-empty value.
        var anchor = anchorFound!;

        // A SNAPSHOT BEFORE THE NEW STEP. All the transitions of both lessons are read before the dose.
        var readingsBeforeDose = oldLesson
            .Concat(newLesson)
            .ToDictionary(row => row.RowId, row => TransitionIsHit(memory, row));
        // The former right answer exists precisely in THIS memory and precisely before the dose.
        bool anchorWasCorrectBeforeDose = readingsBeforeDose[anchor.RowId];
        // This is precisely the precondition of a continuation: only what was already known can be continued.
        Assert.True(
            anchorWasCorrectBeforeDose,
            "ПРЕЖНИЙ ПРАВИЛЬНЫЙ ОТВЕТ НЕ ЗАФИКСИРОВАН ДО ДОЗЫ: опора выбрана, но чтение до "
                + "нового шага не подтверждает её правильность.");

        // The new transition for reading: preferably with a non-conflicting input and a miss before the dose.
        var newRow = newLesson.FirstOrDefault(row => !conflicts.ContainsKey(row.Input) && !readingsBeforeDose[row.RowId])
            ?? newLesson.FirstOrDefault(row => !readingsBeforeDose[row.RowId]);
        // Without a miss before the dose no subsequent hit would be new knowledge.
        Assert.True(
            newRow is not null,
            "НОВЫЙ ПЕРЕХОД ДЛЯ ЧТЕНИЯ НЕ НАЙДЕН: все новые переходы уже читаются правильно до "
                + "дозы, поэтому ненулевое обучение на них не измеримо.");
        // Further on the new transition is used as a non-empty value.
        var newTransition = newRow!;

        // A CONTINUATION OR A SUBSTITUTION. True continues the same memory; false creates a second fresh run.
        var learner = ContinueTheSameMemory
            ? memory
            : new ProbeNeuralNetwork(VocabSize, HiddenSize, LearningRate, Seed);

        // THE MINIMAL DOSE. The passes of the new lesson are added one by one until the new transition is mastered.
        int newUpdates = 0;
        // The counter of the new dose's passes: the minimal dose is measured and not taken from a past experiment.
        int newPasses = 0;
        // Whether the new transition is mastered is checked after each pass.
        bool newTransitionLearned = false;
        // The growth of the dose is bounded by a limit: zero in the limit means the absence of new training.
        while (!newTransitionLearned && newPasses < MinimalNewLessonPassCap)
        {
            // One pass presents all six new transitions in their order.
            foreach (var row in newLesson)
            {
                // The same training step of the work's owner, but now on the new lesson.
                learner.TrainStep(row.Input, row.Target);
                // The update is counted in the expense of the new dose separately from the preparation.
                newUpdates++;
            }
            // The pass of the new dose is completed and counted.
            newPasses++;
            // Reading the new transition decides whether one more dose is needed.
            newTransitionLearned = TransitionIsHit(learner, newTransition);
        }

        // THE CONTINUATION OF ONE MEMORY. The new lesson must go into the same instance as the preparation.
        Assert.True(
            ReferenceEquals(memory, learner),
            "ПРОДОЛЖЕНИЯ ОДНОЙ ПАМЯТИ НЕТ: новый урок ушёл в другой экземпляр сети. Сравнение двух "
                + "заново созданных моделей продолжение одной памяти не подтверждает.");
        // The preparation must be non-empty, otherwise there would be nothing to continue.
        Assert.True(
            setupUpdates > 0,
            "ПОДГОТОВКИ НЕ БЫЛО: расход обновлений подготовки равен нулю, значит обученного старта нет.");
        // The expense on this memory is made up of the preparation and the new dose: a fresh run has no preparation.
        Assert.True(
            setupUpdates + newUpdates > newUpdates,
            "РАСХОД НЕ ПОДТВЕРЖДАЕТ ПРОДОЛЖЕНИЕ: обновления подготовки не входят в расход этой памяти.");

        // THE FIRST READING: the new transition. Non-zero training is required and is not weakened.
        Assert.True(
            newTransitionLearned,
            "НОВЫЙ ПЕРЕХОД НЕ ОСВОЕН: за " + newPasses.ToString(CultureInfo.InvariantCulture)
                + " проходов новой дозы (" + newUpdates.ToString(CultureInfo.InvariantCulture)
                + " обновлений) строка " + newTransition.RowId
                + " по-прежнему читается промахом. Сдвиг весов обучение не заменяет.");

        // THE SECOND READING: the formerly right transition. Its value is recorded, a hit is not required.
        double? retainedReadingAfterDose = ReadTheRetainedTransition
            ? learner.Evaluate(new[] { anchor.Input, anchor.Target })
            : null;
        // The acceptance is defined as TWO readings: the absence of the second means an unchecked retention.
        Assert.True(
            retainedReadingAfterDose.HasValue,
            "УДЕРЖАНИЕ НЕ ПРОВЕРЕНО: прежде правильный переход " + anchor.RowId
                + " после дозы не прочитан, поэтому цена нового обучения для старого навыка неизвестна.");
        // A hit or a miss on the former transition is recorded as an observation and not as a requirement.
        bool retainedStillHit = retainedReadingAfterDose!.Value > 0.0;

        // The evidence of the acceptance: a human-readable analysis of both readings and the whole expense by parts.
        var acceptance = new StringBuilder();
        // The header of the evidence names the work and the owner.
        acceptance.AppendLine("# Приёмка тёплого старта: продолжение одной памяти, карточка 107");
        acceptance.AppendLine();
        // The owner of the work is named by a line of live code.
        acceptance.AppendLine("Владелец работы: 35.ExperimentsV2/Core/ProbeNeuralNetwork.cs, строка 71 — TrainStep; "
            + "обычный читатель результата — строка 173, публичный Evaluate.");
        acceptance.AppendLine();
        // The preparation is described as the measured minimal dose.
        acceptance.AppendLine("Подготовка: " + setupPasses.ToString(CultureInfo.InvariantCulture)
            + " проход(ов) старого урока, " + setupUpdates.ToString(CultureInfo.InvariantCulture)
            + " обновлений. Это измеренная минимальная подготовка этой приёмки, а не доза опыта P49.");
        // The new dose is described separately from the preparation.
        acceptance.AppendLine("Новая доза: " + newPasses.ToString(CultureInfo.InvariantCulture)
            + " проход(ов) нового урока, " + newUpdates.ToString(CultureInfo.InvariantCulture)
            + " обновлений — измеренная минимальная доза.");
        acceptance.AppendLine();
        // The first reading is named by the row and by the human names of the steps.
        acceptance.AppendLine("Чтение нового перехода " + newTransition.RowId + " ("
            + PredicateNames[newTransition.Input] + " -> " + PredicateNames[newTransition.Target]
            + "): до дозы промах, после дозы попадание.");
        // The second reading is named by the row and by the actual observation.
        acceptance.AppendLine("Чтение прежде правильного перехода " + anchor.RowId + " ("
            + PredicateNames[anchor.Input] + " -> " + PredicateNames[anchor.Target]
            + "): до дозы попадание, после дозы "
            + (retainedStillHit ? "попадание" : "промах")
            + ". Полного удержания приёмка не обещает.");
        acceptance.AppendLine();
        // The boundary of the claim is written out directly in the evidence.
        acceptance.AppendLine("Что доказано: новое обучение продолжило ТУ ЖЕ память — один экземпляр, "
            + "прежний правильный ответ был в нём до дозы, расход подготовки входит в его историю.");
        acceptance.AppendLine("Что НЕ доказано: прирост на неизвестных входах, полное удержание старого "
            + "навыка, обобщение. Улучшение на повторно предъявленном входе обобщением не называется.");
        // The evidence of the acceptance is saved under its own name.
        WriteStepEvidence("01-acceptance-one-memory.md", acceptance.ToString());

        // The evidence of the presentation: what exactly was shown BEFORE the new step.
        var exposure = new StringBuilder();
        // The header names the meaning of the evidence.
        exposure.AppendLine("# Что предъявлено ДО нового шага");
        exposure.AppendLine();
        // The preparation is listed by the row and the number of showings.
        exposure.AppendLine("## Подготовка (старый урок, проект A)");
        // Each pair presented is named by the human names of the steps and the number of showings.
        foreach (var presented in exposureBeforeNewStep.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            exposure.AppendLine("- " + presented.Key + ": показов "
                + presented.Value.ToString(CultureInfo.InvariantCulture));
        exposure.AppendLine();
        // There is no repeated presentation and there are no corrections in this acceptance: this is said directly.
        exposure.AppendLine("## Повторное предъявление и исправления");
        exposure.AppendLine("Повторного предъявления отдельным набором и исправлений эта приёмка не "
            + "делает: показан только старый урок, затем только новый урок. Строки экзамена ("
            + string.Join(", ", ExamSpecs.Select(row => row.RowId))
            + ") в учебном шаге не участвуют.");
        exposure.AppendLine();
        // The readings before the dose are listed by rows.
        exposure.AppendLine("## Чтения до новой дозы");
        // Each row of both lessons is named with the result of the reading.
        foreach (var reading in readingsBeforeDose.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            exposure.AppendLine("- " + reading.Key + ": " + (reading.Value ? "попадание" : "промах"));
        // The evidence of the presentation is saved under its own name.
        WriteStepEvidence("02-exposure-before-new-step.md", exposure.ToString());
    }

    [Fact]
    // The same input with different targets is described SEPARATELY and is not corrected by a change of labels.
    public void SameInputWithDifferentTargetsIsRecordedAsAConflictAndIsNotFixedByRelabelling()
    {
        // The old lesson gives its own transitions.
        var oldLesson = BuildTransitions(WarmFiles);
        // The new lesson gives its own transitions.
        var newLesson = BuildTransitions(NewFiles);
        // The conflicts are computed by a match of the input and a divergence of the target.
        var conflicts = FindConflictingInputs(oldLesson, newLesson);

        // There are exactly two conflicting inputs: otherwise the formulation of the set has changed.
        Assert.Equal(2, conflicts.Count);
        // The input NULL_CHECK conflicts: the old continuation RETURN against the new SAVE.
        Assert.Equal((1, 3), conflicts[0]);
        // The input SAVE conflicts: the old continuation LOAD against the new NULL_CHECK.
        Assert.Equal((2, 0), conflicts[3]);

        // The labels are not renamed: the dictionary stays the same as in the set.
        Assert.Equal("NULL_CHECK", PredicateNames[0]);
        // The old target of the input NULL_CHECK stays RETURN.
        Assert.Equal("RETURN", PredicateNames[1]);
        // The new target of the input NULL_CHECK stays SAVE.
        Assert.Equal("SAVE", PredicateNames[3]);
        // The old target of the input SAVE stays LOAD.
        Assert.Equal("LOAD", PredicateNames[2]);

        // The evidence of the conflict is written to a separate file, so as not to be mixed with the result of the acceptance.
        var report = new StringBuilder();
        // The header names the meaning of the evidence.
        report.AppendLine("# Конфликт одинакового входа с разными целями — описан отдельно");
        report.AppendLine();
        // Each conflict is named by the human names of the steps.
        foreach (var conflict in conflicts.OrderBy(pair => pair.Key))
            report.AppendLine("- Вход " + PredicateNames[conflict.Key]
                + ": старый урок требует " + PredicateNames[conflict.Value.OldTarget]
                + ", новый урок требует " + PredicateNames[conflict.Value.NewTarget] + ".");
        report.AppendLine();
        // The rule of handling a conflict is written out directly.
        report.AppendLine("Такой вход требует отдельной постановки контекста. Переименование файла, "
            + "строки или смена цели нового фактического входа не создаёт, поэтому конфликт "
            + "сохраняется в отчёте, а не исправляется переменой меток.");
        // The conflicting inputs are excluded from the retention anchor: this is said directly.
        report.AppendLine("В приёмке продолжения памяти конфликтующие входы в опору удержания не "
            + "берутся: иначе цена изменения старого ответа смешалась бы с ценой конфликта.");
        // The evidence of the conflict is saved under its own name.
        WriteStepEvidence("03-conflicting-input-separate.md", report.ToString());
    }
}
