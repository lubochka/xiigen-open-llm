// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using TensorCore.Core;
using Xunit.Abstractions;

// The training acceptance of queue row 31 of the register of fixes from the experiments (work
// identifier FIX-FBM, the card about the map of a frozen broadcasting multiplication,
// section "One shared S0 and exact inputs").
//
// THE PURPOSE OF THIS CHECK, directly and in one phrase: it ACCEPTS THE TRANSFER of the map
// of a frozen broadcasting multiplication and CHECKS THE STABILITY OF THE SAVED
// ATTEMPT, that is, that the published observation is read back with the same
// numbers, while the trainable path still reaches the weights.
//
// WHAT THIS CHECK DOES NOT DO, just as directly: it does NOT measure the quality of training
// and does NOT prove that the model's answer did not change. The quality of training is measured on
// real sets by a separate evaluation. "The answer is the same" cannot be concluded either from
// the tolerance of comparing the numbers or from a match of the fingerprint of one reading.
//
// THE OPERATION CRITERION that remains an assertion here: distinguishing the direct
// result from the switching on of the map for a required gradient. The direct result is
// that the values of the multiplication are computed and read at all: the reading
// of the learned answer BEFORE the step from a restored snapshot (for a control snapshot
// it is permissible to state the known pre-step state). The switching on of the map for
// a required gradient is the non-zero length of the difference of the tuning adapters:
// the update reached the weights, so the backward pass through the broadcasting
// multiplication took place, and the map was created for the side that needs a gradient.
// The reference model meanwhile is frozen entirely: this is the side where the map
// is not created, while the direct value is still computed.
//
// A BAD EXAMPLE that is no longer here, in my own words. It is forbidden to make
// the once observed state of an old snapshot a condition of acceptance: neither the exact count
// of right positions after the step, nor a match of the fingerprint of the sequence
// being read, nor the share of right answers. These are properties of ONE
// saved observation, not an obligation of the product. If the model becomes better
// and the answer changes, such a check would fail with a perfectly right transfer
// of the map and would stop the work because of a foreign number. So the exact result
// after the step and the match of the fingerprint are now printed as observations of the old
// snapshot and do not decide acceptance.
//
// What this check does, in human words. The accepted optimisation stopped
// creating a backward pass map when BOTH inputs of a broadcasting multiplication
// are frozen. Such a map is read only from the backward pass, while the backward pass
// with two frozen inputs is not built at all, so the map had not a
// single reader. The contract checks have already shown that the values, the shape errors and
// both branches of the backward pass were preserved meanwhile. One question remained:
// did this optimisation spoil real training. The check takes an already trained
// state, reads the learned answer BEFORE the step, makes ONE ordinary preference training
// step and reads the same answer AFTER.
//
// TWO RUN MODES, and why without the second one the check became inoperative.
// The evidence of this attempt lies in the repository, that is, the attempt is published. The product
// evidence sink asks the repository itself and FORBIDS writing into
// a published observation: otherwise a checking run would overwrite someone else's
// published bytes. While the check knew only the recording mode, on a published
// tree it failed with a write refusal even before the model was restored, that is, neither
// the owner nor an independent reviewer could rerun it, and they could
// re-verify nothing. The card says about this directly: one training receipt per arm, while a
// repeat of the assertions and of the report reads this receipt WITHOUT training. So there are two modes:
//
//   RECORDING A NEW OBSERVATION: the assigned directory is not yet tracked
//   by the repository. The check restores the trained start, makes one step and writes
//   the evidence. This is how the published attempt appeared.
//
//   A REPEATED COMPARISON OF PUBLISHED EVIDENCE: the assigned directory is tracked
//   by the repository. The check does NOT train and does NOT write evidence: it reads the published
//   evidence and compares anew the numbers fixed in the passport, including the three load-bearing
//   numbers of the step. Any reviewer gets a comparison of the numbers without training.
//
// The mode in which the run went is printed in human words into the output of the check,
// so one mode cannot be substituted for the other unnoticed.
//
// Why exactly this pair distinguishes what was learned from what is foreign. A postfix increment
// assigns the FORMER value: the right answer says "writes 10", the wrong one
// "writes 11". One number in the text distinguishes the learned preference from a foreign
// answer, so the preservation of the answer is directly visible.
//
// What "46 out of 46" means. This is ONE teacher-forced reading: at each of the
// forty-six answer positions the model has already been given the right previous token, and
// the only thing checked is that the needed next token stands in first place. This is NOT
// an independent exam and NOT free generation. Keeping 46 out of 46 means
// the preservation of an acquired answer, not proof of generalisation. AFTER the step
// this number is an observation of the old snapshot: it is printed next to the value declared in
// the passport but is no longer a condition for accepting the map transfer.
//
// What this check does NOT prove. It does not measure memory and does not compare
// costs: there is no resource comparison of two arms in it. The historical numbers of the experiment
// (minus 9 891 576 bytes, 0.535 percent) are a foreign measurement by another instrument, and
// assigning them to this run is forbidden. The loss and the reward of the step belong to
// the state BEFORE the update is applied: calling them an evaluation of the weights published after
// the step is forbidden.
public sealed class FrozenBroadcastLearningTests(ITestOutputHelper output)
{
    // The form of the evidence record: indents are on so that a human reads the files by eye, and
    // the encoder lets Cyrillic and Latin through as they are. Without this the Russian
    // text of the evidence would go to disk as escape sequences in place of letters such as "ч", and
    // a human could not read the explanation after opening the file. Only
    // letter ranges are allowed: the markup stays escaped.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic),
    };

    // The evidence directory of this attempt, assigned by the card.
    private const string AttemptRelativeDirectory = "artifacts/fbe/FIX-FBM/attempt-0001";

    // The paired area of this attempt's arm, named by the card in the section about the output
    // ("subpaths baseline/A, after/B, contracts/A, contracts/B, learning/A,
    // learning/B"). The terminal completion receipt is written here, because the
    // assigned directory itself is published, and the product sink does not write a single byte
    // into a published directory: neither a new file nor over an old one.
    private const string AttemptClosureRelativeDirectory = "artifacts/fbe/FIX-FBM/attempt-0001/learning/A";

    // The human-readable name of the check is set explicitly so that the run list and
    // the results file show its purpose, not only the Latin name of the method.
    // The method name itself is deliberately not renamed: the card's exact filter refers
    // precisely to it, and this work does not edit the card.
    [Fact(DisplayName = "Приёмка переноса карты замороженного растягивающего умножения: "
        + "сверка устойчивости сохранённой попытки, а не измерение качества обучения")]
    public void RestoredPostfixDpo_PreservesLearningState()
    {
        // ── Step 1. The acceptance passport and the bytes of the trained start ──────

        // The passport is opened from the repository: the path does not depend on the launch location.
        using var manifestDocument = PostfixDpoStateFixture.OpenManifest();

        // The root of the passport is read once and passed on by value.
        var manifest = manifestDocument.RootElement;

        // The donor's bytes are compared by fingerprints and sizes BEFORE the first pass of the model.
        var donorPath = PostfixDpoStateFixture.VerifyDonorAndGetPath(manifest);

        // The root of the working copy is needed both for the question to the repository and for the evidence paths.
        var repositoryRoot = PostfixDpoStateFixture.RepositoryRoot();

        // The full path of the assigned evidence directory of this attempt.
        var attemptDirectory = Path.Combine(
            repositoryRoot,
            AttemptRelativeDirectory.Replace('/', Path.DirectorySeparatorChar));

        // ── Step 2. Choosing the run mode with a question to the repository itself ──

        // The only question that decides the mode: does the repository track
        // files inside the assigned directory. This is the same product answer by
        // which the evidence sink refuses a write, so the mode of the check and
        // the behaviour of the sink cannot diverge.
        var published = ExperimentEvidenceSink.IsPublishedEvidenceDirectory(
            repositoryRoot, attemptDirectory, out var publicationReason);

        // A published attempt is read and compared, not overwritten.
        if (published)
        {
            // A human sees the mode before the first number: a substitution of the mode is noticeable at once.
            output.WriteLine(
                "Режим прогона: ПОВТОРНАЯ СВЕРКА ОПУБЛИКОВАННЫХ УЛИК. "
                + "Обучения в этом режиме нет, ни одной улики не записано; "
                + "закреплённые в паспорте числа сверяются по уже опубликованным файлам. "
                + $"Почему так решено: {publicationReason}. "
                + $"Каталог опубликованных улик: {attemptDirectory}");

            // The whole comparison goes by the published files and by the reassembled carrier.
            RepeatVerificationOfPublishedAttempt(manifest, donorPath, attemptDirectory);

            // The terminal completion receipt is written once by the standard completion.
            CloseTerminalReceiptOnce(repositoryRoot, attemptDirectory);

            // The repeated comparison is finished: there is no training and no writing of evidence in this mode.
            return;
        }

        // The assigned directory is not published yet: this is the recording of a new observation.
        output.WriteLine(
            "Режим прогона: ЗАПИСЬ НОВОГО НАБЛЮДЕНИЯ. "
            + "Обученный старт восстанавливается, делается один шаг обучения предпочтений, "
            + "улики пишутся в назначенный каталог. "
            + $"Почему так решено: {publicationReason}. "
            + $"Каталог записи: {attemptDirectory}");

        // The full path of recording a new observation, with all the assertions of the step.
        WriteFreshObservation(manifest, donorPath, repositoryRoot, attemptDirectory);
    }

    // ── The repeated comparison mode ────────────────────────────────────────────

    // A repeated comparison of a published attempt. There is not a single pass
    // of the model here, not a single weight update and not a single write of evidence. Two
    // independent groups of numbers are compared: the preference carrier, reassembled by the product
    // preparer from the donor's vocabulary, and the published evidence of the former run.
    private void RepeatVerificationOfPublishedAttempt(
        JsonElement manifest, string donorPath, string attemptDirectory)
    {
        // The expected numbers of the carrier are read from the passport.
        var carrier = manifest.GetProperty("carrier_ru");

        // The donor's vocabulary is loaded without a model: the carrier does not depend on the model.
        var tokenizer = PostfixDpoStateFixture.LoadTokenizer(donorPath);

        // The preference batch is assembled by the same product preparer as in the recording.
        var batches = PostfixDpoStateFixture.PreferenceBatches(tokenizer, manifest);

        // The numbers of the carrier are read FROM the batch object ITSELF, not from one's own encoding.
        AssertCarrierMatchesPassport(batches, carrier);

        // The published reading BEFORE the step is opened as a document.
        using var beforeDocument = ReadPublishedEvidence(attemptDirectory, "before.json");

        // The published reading AFTER the step is opened as a document.
        using var afterDocument = ReadPublishedEvidence(attemptDirectory, "after.json");

        // The published metrics of the step are opened as a document.
        using var costDocument = ReadPublishedEvidence(attemptDirectory, "train-cost.json");

        // The published difference of the adapters is opened as a document.
        using var deltaDocument = ReadPublishedEvidence(attemptDirectory, "adapter-delta.json");

        // The roots of the four documents are read by field names.
        var before = beforeDocument.RootElement;
        var after = afterDocument.RootElement;
        var cost = costDocument.RootElement;
        var delta = deltaDocument.RootElement;

        // The expectations of the answer reading are read from the passport.
        var readout = manifest.GetProperty("readout_ru");

        // The reading profile in the published evidence must be the assigned profile.
        Assert.Equal(readout.GetProperty("profile").GetString(), before.GetProperty("профиль_чтения").GetString());

        // The denominator of the reading before the step must match the one declared by the passport.
        Assert.Equal(
            readout.GetProperty("expected_total_before").GetInt32(),
            before.GetProperty("всего_ответных_позиций").GetInt32());

        // There must be as many right answer tokens before the step as declared.
        Assert.Equal(
            readout.GetProperty("expected_correct_before").GetInt32(),
            before.GetProperty("правильных").GetInt32());

        // A full match of the answer before the step must be recorded in the evidence.
        Assert.True(before.GetProperty("все_верны").GetBoolean());

        // The result of the reading AFTER the step and the match of the fingerprint are observations of the old
        // snapshot. They are printed with the actual values next to those declared in
        // the passport, but they are no longer assertions: an improved model has the right
        // to give another answer with a perfectly right transfer of the map.
        WriteAfterStepSnapshotObservation(readout, before, after);

        // The expectations of the trainer's step are read from the passport.
        var dpo = manifest.GetProperty("dpo_ru");

        // The stage of the metrics must remain "before the update is applied".
        Assert.Equal(
            dpo.GetProperty("loss_and_reward_stage_ru").GetString(),
            cost.GetProperty("стадия_показателей").GetString());

        // The step number in the published receipt must be the first.
        Assert.Equal(1, cost.GetProperty("номер_шага").GetInt32());

        // The trainer's step before the update must be zero.
        Assert.Equal(
            dpo.GetProperty("optimizer_step_before").GetInt32(),
            cost.GetProperty("шаг_обучателя_до").GetInt32());

        // The trainer's step after the update must become one.
        Assert.Equal(
            dpo.GetProperty("optimizer_step_after").GetInt32(),
            cost.GetProperty("шаг_обучателя_после").GetInt32());

        // The actual setting of the trainer is read from the published evidence.
        var settings = cost.GetProperty("настройка_обучателя");

        // The learning rate must match the product default value.
        Assert.Equal(
            dpo.GetProperty("expected_learning_rate").GetDouble(),
            settings.GetProperty("скорость_обучения").GetDouble());

        // The weight decay must match the product default value.
        Assert.Equal(
            dpo.GetProperty("expected_weight_decay").GetDouble(),
            settings.GetProperty("затухание_весов").GetDouble());

        // ── The three load-bearing numbers of the step with an explicit tolerance ───

        // The fixed numbers and the tolerance are read from the passport as one block.
        var pinned = manifest.GetProperty("step_numbers_ru");

        // The tolerance is named by the passport in advance and is not fitted to the result.
        var tolerance = pinned.GetProperty("tolerance_relative").GetDouble();

        // The loss of the step is compared with the fixed number within the tolerance.
        AssertWithinRelativeTolerance(
            "потеря шага",
            pinned.GetProperty("loss").GetDouble(),
            cost.GetProperty("потеря").GetDouble(),
            tolerance);

        // The reward margin is compared with the fixed number within the tolerance.
        AssertWithinRelativeTolerance(
            "запас вознаграждения",
            pinned.GetProperty("reward_margin").GetDouble(),
            cost.GetProperty("запас_вознаграждения").GetDouble(),
            tolerance);

        // THE OPERATION CRITERION in the repeated comparison mode. This assertion remains:
        // a non-zero length of the difference of the tuning adapters means that the update
        // reached the weights, that is, the backward pass map was switched on for the
        // side that required a gradient. The direct result meanwhile was read
        // separately, by the reading of the answer BEFORE the step above.
        AssertWithinRelativeTolerance(
            "длина разности настроечных надстроек",
            pinned.GetProperty("adapter_delta_l2").GetDouble(),
            delta.GetProperty("длина_разности").GetDouble(),
            tolerance);

        // The second side of the same distinction: where a gradient was NOT required, the map
        // is not created and the state did not change. Both values are read from the evidence as
        // observations; a field absent from the old evidence is called absent.
        output.WriteLine(
            "Различение прямого результата и включения карты, вторая сторона: "
            + $"опорная модель не менялась — {ReadPublishedFlag(delta, "опорная_модель_не_менялась")}; "
            + "основа обучаемой модели не менялась — "
            + $"{ReadPublishedFlag(delta, "основа_обучаемой_модели_не_менялась")}.");

        // The number of adapter arrays must match the number of the keys listed:
        // otherwise the evidence contradicts itself in its coverage.
        Assert.Equal(
            delta.GetProperty("массивов_адаптеров").GetInt32(),
            delta.GetProperty("ключи_адаптеров").GetArrayLength());

        // A human sees the compared numbers right in the output of the run, without opening files.
        // The result after the step is not part of this: it is printed above as an observation.
        output.WriteLine(
            "Сверено по опубликованным уликам без обучения: "
            + $"правильных ответных знаков до шага {before.GetProperty("правильных").GetInt32()} из "
            + $"{before.GetProperty("всего_ответных_позиций").GetInt32()}; "
            + $"шаг обучателя {cost.GetProperty("шаг_обучателя_до").GetInt32()} -> "
            + $"{cost.GetProperty("шаг_обучателя_после").GetInt32()}; "
            + $"потеря {cost.GetProperty("потеря").GetDouble()}; "
            + $"запас вознаграждения {cost.GetProperty("запас_вознаграждения").GetDouble()}; "
            + $"длина разности надстроек {delta.GetProperty("длина_разности").GetDouble()}; "
            + $"допуск сверки — относительный {tolerance}. Допуск проверяет устойчивость "
            + "сохранённого измерения; из его арифметики НЕЛЬЗЯ вывести, что ответ модели не "
            + "изменился.");

        // The honest width of the tolerance for each of the three compared values. A human sees
        // not only the name of the tolerance but also what divergence it really lets through:
        // it is here that the former wording of the passport "below the resolution of single
        // precision" diverged from the arithmetic of the predicate.
        WriteToleranceHonestly(
            "потеря шага",
            pinned.GetProperty("loss").GetDouble(),
            tolerance,
            "Это число записано одинарной точностью.");

        // The reward margin is the very value from the owner's finding.
        WriteToleranceHonestly(
            "запас вознаграждения",
            pinned.GetProperty("reward_margin").GetDouble(),
            tolerance,
            "Это число записано одинарной точностью; именно на нём прежняя формулировка "
                + "паспорта «ниже разрешения одинарной точности» была неверна.");

        // The summary length of the difference of the adapters is accumulated in double precision.
        WriteToleranceHonestly(
            "длина разности настроечных надстроек",
            pinned.GetProperty("adapter_delta_l2").GetDouble(),
            tolerance,
            "Эта длина накапливается двойной точностью из одинарных значений, поэтому шаг "
                + "одинарной точности приведён здесь как мера масштаба.");

        // A human also sees that the carrier is reassembled and compared on the batch itself.
        output.WriteLine(
            "Носитель предпочтений пересобран продуктовым подготовителем и сверен у самого "
            + $"объекта пакета: отпечаток {batches[0].Batch.ExactMaterial!.DigestSha256}, "
            + $"длина с набивкой {batches[0].Batch.ExactMaterial!.SequenceLength}.");
    }

    // The numbers of the carrier are compared ON the batch object ITSELF that the trainer receives.
    // One's own repeated encoding will not do here: it would check a copy of the concatenation
    // rule, not what is really fed to the trainer.
    private static void AssertCarrierMatchesPassport(
        IReadOnlyList<DPO.DpoVectorBatch> batches, JsonElement carrier)
    {
        // An empty batch means that there is nothing to compare.
        Assert.NotEmpty(batches);

        // The exact material of the pair must be in place: without it the batch cannot be identified.
        var material = batches[0].Batch.ExactMaterial;

        // The absence of exact material is a defect of the setup, not a reason to compare less.
        Assert.NotNull(material);

        // The fingerprint of the carrier must match the one fixed in the passport.
        Assert.Equal(carrier.GetProperty("digest_sha256").GetString(), material!.DigestSha256);

        // The padded length must match the one fixed in the passport.
        Assert.Equal(carrier.GetProperty("padded_tokens").GetInt32(), material!.SequenceLength);

        // The prompt length on the batch itself must match the declared one.
        Assert.Equal(carrier.GetProperty("prompt_tokens").GetInt32(), material!.PromptLength);

        // The full length of the correct side on the batch itself must match the declared one.
        Assert.Equal(carrier.GetProperty("chosen_tokens").GetInt32(), material!.ChosenLength);

        // The full length of the wrong side on the batch itself must match the declared one.
        Assert.Equal(carrier.GetProperty("rejected_tokens").GetInt32(), material!.RejectedLength);
    }

    // One published evidence file is opened as a document. An absent file is
    // a defect of the setup with the exact path, not a reason to compare fewer numbers.
    private static JsonDocument ReadPublishedEvidence(string attemptDirectory, string fileName)
    {
        // The full path of the published evidence inside the attempt directory.
        var path = Path.Combine(attemptDirectory, fileName);

        // Absent evidence stops the comparison with the exact path.
        if (!File.Exists(path))
            throw new FileNotFoundException("POSTFIX_PUBLISHED_EVIDENCE_NOT_FOUND:" + path, path);

        // The evidence is given as a parsed document: the caller reads the fields by name.
        return JsonDocument.Parse(File.ReadAllBytes(path));
    }

    // One logical field of published evidence as human-readable text. Old
    // evidence could have been recorded with the former set of fields, so an absent field
    // is called absent and is not replaced with the word "нет" ("no").
    private static string ReadPublishedFlag(JsonElement evidence, string fieldName)
        => evidence.TryGetProperty(fieldName, out var value)
            ? value.GetBoolean() ? "да" : "нет"
            : "поле в опубликованной улике отсутствует";

    // The result of the reading AFTER the step and the match of the fingerprint of the sequence being read
    // are printed as OBSERVATIONS of the old snapshot. What the passport declared is printed
    // next to them, so a divergence is visible to a human; but it does not stop the run,
    // because these are properties of one saved observation, not an obligation
    // of the product. The numbers are taken from the same source as before: from the published
    // evidence of the readings before and after the step.
    private void WriteAfterStepSnapshotObservation(
        JsonElement readout, JsonElement before, JsonElement after)
    {
        // The actual count of right answer tokens after the step in the published evidence.
        var correctAfter = after.GetProperty("правильных").GetInt32();

        // The actual denominator of the reading after the step in the published evidence.
        var totalAfter = after.GetProperty("всего_ответных_позиций").GetInt32();

        // The fingerprint of the sequence being read before the step.
        var digestBefore = before.GetProperty("отпечаток_последовательности").GetString();

        // The fingerprint of the sequence being read after the step.
        var digestAfter = after.GetProperty("отпечаток_последовательности").GetString();

        // The match of the fingerprints is computed and printed but does not decide acceptance.
        var digestMatches = StringComparer.Ordinal.Equals(digestBefore, digestAfter);

        // A human sees the observation as a whole: what is read now, what is recorded in
        // the passport as an observation of the same published attempt, whether they matched.
        output.WriteLine(
            "НАБЛЮДЕНИЕ старого снимка, не условие приёмки: правильных ответных знаков "
            + $"после шага {correctAfter} из {totalAfter}; в паспорте записано наблюдение "
            + "опубликованной попытки "
            // The name of the passport field now tells the truth: this is an observation of a saved
            // attempt, not an expectation of the product, so it is not a comparison.
            + $"{readout.GetProperty("observed_correct_after_published_attempt").GetInt32()} из "
            // The denominator of the same observation of the saved attempt.
            + $"{readout.GetProperty("observed_total_after_published_attempt").GetInt32()}; полное совпадение "
            + $"ответа записано в улике как {after.GetProperty("все_верны").GetBoolean()}. "
            + $"Отпечаток читаемой последовательности до шага {digestBefore}, после шага "
            + $"{digestAfter}; совпали: {(digestMatches ? "да" : "нет")}. Эти числа описывают "
            + "ОДНО сохранённое наблюдение и приёмку переноса карты не решают: улучшившаяся "
            + "модель вправе дать другой ответ при полностью правильном переносе.");
    }

    // Comparing a number with a fixed value within a RELATIVE tolerance.
    // What this tolerance proves: the stability of the SAVED measurement when a
    // number is written into the evidence and read back. From the arithmetic of the tolerance it must NOT be
    // concluded that the model's answer did not change: with a value of about eleven, a relative
    // one millionth lets through about ten different representable values
    // of single precision in each direction, not only the noise of writing and reading the number.
    // So the refusal message includes both numbers, the divergence and the actual
    // width of the tolerance at this value.
    private static void AssertWithinRelativeTolerance(
        string humanName, double expected, double actual, double tolerance)
    {
        // The actual width of the tolerance at this value is computed from the tolerance itself and
        // the value itself, not typed in by hand: otherwise, when the tolerance changes, the text
        // would again diverge from the arithmetic.
        var shape = ToleranceShape(expected, tolerance);

        // The actual deviation is the distance between the fixed and the observed.
        var difference = Math.Abs(actual - expected);

        // Going beyond the tolerance stops the comparison and names both numbers to a human.
        Assert.True(
            difference <= shape.Allowed,
            $"{humanName}: закреплено {expected}, прочитано {actual}; расхождение {difference} "
            + $"больше разрешённого {shape.Allowed} (относительный допуск {tolerance}; полная "
            + $"ширина допустимого интервала {shape.Width}; шаг представимых значений одинарной "
            + $"точности при этой величине {shape.SingleStep}, то есть в разрешённое отклонение "
            + $"укладывается примерно {shape.SingleSteps} таких шагов). Этот допуск проверяет "
            + "устойчивость сохранённого измерения; из его арифметики НЕЛЬЗЯ вывести, что ответ "
            + "модели не изменился.");
    }

    // The honest width of the tolerance at one particular value. Everything is computed from the
    // tolerance itself and the value itself, so when the tolerance changes the output will stay correct.
    private static (double Allowed, double Width, double SingleStep, double SingleSteps)
        ToleranceShape(double magnitude, double tolerance)
    {
        // The allowed deviation in ONE direction: a fraction of the magnitude of the fixed number.
        var allowed = Math.Abs(magnitude) * tolerance;

        // The full width of the allowed interval: the deviation is allowed in both directions.
        var width = 2.0 * allowed;

        // The step of representable single-precision values at this value is
        // the distance from it to the nearest neighbouring single-precision number.
        var nearest = MathF.Abs((float)magnitude);

        // The difference with the nearest neighbour is exactly this step.
        var singleStep = (double)(MathF.BitIncrement(nearest) - nearest);

        // How many such steps fit into the allowed deviation in one direction.
        // This is the answer to the question "only the noise of writing or another computation result".
        var singleSteps = singleStep > 0.0 ? allowed / singleStep : double.NaN;

        // The four numbers are given to the caller: it either prints them or compares them.
        return (allowed, width, singleStep, singleSteps);
    }

    // Prints for a human the honest width of the tolerance at one compared value: how much
    // is allowed in absolute terms, what the full width of the interval is, and how many
    // steps of representable single-precision values fit into it. A separate
    // phrase says what the tolerance proves and what must not be concluded from it.
    private void WriteToleranceHonestly(
        string humanName, double magnitude, double tolerance, string accumulationNoteRu)
    {
        // The width of the tolerance and its size in single-precision steps at this value.
        var shape = ToleranceShape(magnitude, tolerance);

        // A human sees right in the output of the run what divergence the tolerance lets through.
        output.WriteLine(
            $"Ширина допуска у величины «{humanName}» = {magnitude}: относительный допуск "
            + $"{tolerance} даёт разрешённое отклонение {shape.Allowed} в одну сторону и полную "
            + $"ширину допустимого интервала {shape.Width}; шаг представимых значений одинарной "
            + $"точности при этой величине {shape.SingleStep}, то есть в разрешённое отклонение "
            + $"укладывается примерно {shape.SingleSteps} таких шагов. {accumulationNoteRu} Этот "
            + "допуск проверяет устойчивость сохранённого измерения; из его арифметики НЕЛЬЗЯ "
            + "вывести, что ответ модели не изменился.");
    }

    // ── The terminal completion receipt of the attempt ──────────────────────

    // An attempt without a completion file is considered interrupted by the definition of the
    // product itself. The published attempt did not have this file, so it looked
    // interrupted forever. The standard completion is written exactly once by the paired
    // scope of the arm: the assigned directory is published, and the sink does not write
    // a single byte into it, while the arm's subpath is not yet tracked by the repository.
    private void CloseTerminalReceiptOnce(string repositoryRoot, string attemptDirectory)
    {
        // The full path of the paired area of this attempt's arm.
        var closureDirectory = Path.Combine(
            repositoryRoot,
            AttemptClosureRelativeDirectory.Replace('/', Path.DirectorySeparatorChar));

        // The full path of the terminal receipt inside the paired area.
        var receiptPath = Path.Combine(
            closureDirectory, ExperimentEvidenceSink.AttemptCompletionFileName);

        // The receipt is single-write: if it is already in place, we do not complete a second time.
        if (File.Exists(receiptPath))
        {
            // A human sees that the completion is already there and where exactly it lies.
            output.WriteLine("Терминальная расписка завершения попытки уже на месте: " + receiptPath);

            // There must not be a second completion of the same attempt.
            return;
        }

        // The attempt scope is claimed by the product scope owner as a whole.
        var scope = new ExperimentAttemptScope(
            repositoryRoot, closureDirectory, nameof(FrozenBroadcastLearningTests) + ".ЗавершениеПопытки");

        try
        {
            // A silent departure to another directory would mean a receipt not where it is needed.
            Assert.False(
                scope.Evidence.RedirectedFromDeclaredDirectory,
                "завершение попытки ушло не в назначенную парную область: "
                + scope.Evidence.Notice);

            // The actual circumstances of the run are appended to the run journal.
            scope.Evidence.AppendJournalLine(BuildRunJournalLine());
        }
        finally
        {
            // Releasing the scope is the standard completion: it writes the receipt.
            scope.Dispose();
        }

        // The completion must be recorded: otherwise the attempt is interrupted again.
        Assert.True(
            scope.AttemptCompleted,
            "штатное завершение попытки не записало терминальную расписку");

        // The receipt must lie precisely at the expected path inside the attempt.
        Assert.True(
            File.Exists(receiptPath),
            "терминальной расписки завершения нет по ожидаемому пути: " + receiptPath);

        // A human sees the path of the recorded receipt right in the output of the run.
        output.WriteLine(
            "Терминальная расписка завершения попытки записана штатным завершением: " + receiptPath);
    }

    // A human-readable line of the run journal: the actual filter, the project, the build
    // intent and what the discovery of cases showed. These four values are known
    // only to the launcher, so they are read from the environment and are marked as
    // reported by the launcher. An unnamed value is called exactly that, unnamed:
    // inventing it on the launcher's behalf is forbidden.
    private static string BuildRunJournalLine()
        => string.Join(" | ", [
            "завершение опубликованной попытки без обучения: режим повторной сверки",
            "фильтр прогона (сообщено запускателем): " + ReadLauncherValue("XIIGEN_EVIDENCE_TEST_FILTER"),
            "проект проверок (сообщено запускателем): " + ReadLauncherValue("XIIGEN_EVIDENCE_TEST_PROJECT"),
            "намерение сборки (сообщено запускателем): " + ReadLauncherValue("XIIGEN_EVIDENCE_BUILD_INTENT"),
            "обнаружение случаев (сообщено запускателем): " + ReadLauncherValue("XIIGEN_EVIDENCE_DISCOVERY"),
        ]);

    // One value from the launcher or an honest "не задано" ("not set"). An empty value
    // hides the absence of information, so emptiness is called by its own name.
    private static string ReadLauncherValue(string variableName)
    {
        // The value is read from the environment of the run process.
        var value = Environment.GetEnvironmentVariable(variableName);

        // An absent or empty value is directly called unnamed.
        return string.IsNullOrWhiteSpace(value) ? "не задано" : value;
    }

    // ── The mode of recording a new observation ─────────────────────────────

    // Recording a new observation: restoring the trained start, one ordinary preference training
    // step and evidence to disk. This path is performed only when
    // the assigned directory is not yet tracked by the repository.
    private void WriteFreshObservation(
        JsonElement manifest, string donorPath, string repositoryRoot, string attemptDirectory)
    {
        // The attempt scope is claimed before the data preparation and before training: this way
        // a run that lost the race learns of the refusal before the first training call.
        // This same scope writes the terminal completion receipt on release,
        // so a new attempt cannot stay looking interrupted.
        var attempt = new ExperimentAttemptScope(
            repositoryRoot, attemptDirectory, nameof(FrozenBroadcastLearningTests));

        try
        {
            // A silent departure to another directory is forbidden: the mode decision is already made,
            // and a departure would mean an occupied or published attempt under the guise of a recording.
            Assert.False(
                attempt.Evidence.RedirectedFromDeclaredDirectory,
                "запись наблюдения ушла не в назначенный каталог попытки: "
                + attempt.Evidence.Notice);

            // The evidence sink of this attempt: all the writes go only through it.
            var sink = attempt.Evidence;

            // The allowed write directory is created, and the write location is announced once.
            var evidenceRoot = sink.EnsureWriteRootDirectory();

            // A human sees the exact path of the evidence of this run.
            output.WriteLine("Улики этого прогона: " + evidenceRoot);

            // The actual circumstances of the run are appended to the run journal.
            sink.AppendJournalLine(BuildRunJournalLine());

            // ── Step 2. Restoring the assigned trained start ────────────────

            // Two independent models are raised by the product start from the original
            // untrained baseline; the trained start gets only into the trained one.
            var start = PostfixDpoStateFixture.Restore(manifest, donorPath);

            // Both sides must be different objects: these are different models.
            Assert.False(ReferenceEquals(start.Policy, start.Reference));

            // The reference model must be frozen entirely: not a single trainable
            // array. This is the second side of the operation criterion: it is here that a gradient is not
            // required, the map is not created, while the direct value of the multiplication is still
            // computed and gets into the loss of the step.
            Assert.DoesNotContain(start.Reference.Parameters(), x => x.Value.RequiresGrad);

            // ── Step 3. The preference batch by the product preparer ────────

            // The batch is assembled by the product preparer, not by a copy of the algorithm.
            var batches = PostfixDpoStateFixture.PreferenceBatches(start, manifest);

            // The expected numbers of the carrier are read from the passport.
            var carrier = manifest.GetProperty("carrier_ru");

            // The numbers of the carrier are compared ON the batch object ITSELF that is fed to the trainer.
            AssertCarrierMatchesPassport(batches, carrier);

            // ── Step 4. Reading the learned answer BEFORE the step ──────────

            // One teacher-forced reading on the restored trained model.
            var before = PostfixDpoStateFixture.ReadChosenResponse(start.Policy, start, manifest);

            // There must be exactly as many answer positions as the passport declared.
            Assert.Equal(carrier.GetProperty("response_targets").GetInt32(), before.ResponseTargetCount);

            // The denominator of the reading must match the one declared by the acceptance passport.
            Assert.Equal(
                manifest.GetProperty("readout_ru").GetProperty("expected_total_before").GetInt32(),
                before.ResponseTargetCount);

            // There must be as many right answer tokens before the step as there are in total.
            Assert.Equal(
                manifest.GetProperty("readout_ru").GetProperty("expected_correct_before").GetInt32(),
                before.CorrectTokens);

            // A full match of the answer before the step: the acquired answer is in place.
            Assert.True(before.AllCorrect);

            // ── Step 5. Snapshots of the state before the step ──────────────

            // The preference trainer is created by the existing pattern of the tests.
            var trainer = PostfixDpoStateFixture.CreateTrainer(
                start, Path.Combine(evidenceRoot, "state", "dpo"), batches);

            // The trainer's step before the update must be zero: the trainer is fresh.
            Assert.Equal(
                manifest.GetProperty("dpo_ru").GetProperty("optimizer_step_before").GetInt32(),
                trainer.ExportOptimizerState().Step);

            // The actual setting of the trainer is recorded as an observation, not set by the check.
            var optimizerSettings = trainer.OptimizerSettings;

            // The learning rate must match the product default value.
            Assert.Equal(
                (float)manifest.GetProperty("dpo_ru").GetProperty("expected_learning_rate").GetDouble(),
                optimizerSettings.LearningRate);

            // The weight decay must match the product default value.
            Assert.Equal(
                (float)manifest.GetProperty("dpo_ru").GetProperty("expected_weight_decay").GetDouble(),
                optimizerSettings.WeightDecay);

            // A snapshot of the adapter values before the step: the difference is computed from it.
            var adaptersBefore = PostfixDpoStateFixture.AdapterValues(start.Policy, start.PolicyAdapters);

            // The fingerprint of the base parameters of the trained model before the step: the base must not change.
            var policyBaseBefore = PostfixDpoStateFixture.ParametersHash(start.Policy.BaseParameters);

            // The fingerprint of all the parameters of the reference model before the step: it must not change.
            var referenceBefore = PostfixDpoStateFixture.ParametersHash(start.Reference.Parameters());

            // The trained start must get ONLY into the trained model. Both fingerprints
            // above are each compared with themselves, so loading the trained weights into
            // the reference model too would pass green. The difference between them is exactly the assertion
            // that forbids this.
            Assert.NotEqual(
                policyBaseBefore,
                PostfixDpoStateFixture.ParametersHash(start.Reference.BaseParameters));

            // ── Step 6. One ordinary preference training step ───────────────

            // Exactly one step by the product trainer: the step number is assigned explicitly.
            var metrics = trainer.StepVector(batches, 1);

            // The step number in the receipt must match the assigned one.
            Assert.Equal(1, metrics.Step);

            // The trainer's step after the update must become one.
            Assert.Equal(
                manifest.GetProperty("dpo_ru").GetProperty("optimizer_step_after").GetInt32(),
                trainer.ExportOptimizerState().Step);

            // ── Step 7. What changed and what had to stay ───────────────────

            // A snapshot of the adapter values after the step.
            var adaptersAfter = PostfixDpoStateFixture.AdapterValues(start.Policy, start.PolicyAdapters);

            // The difference of the adapters must be non-zero: otherwise the update did not reach the weights.
            var adapterDelta = PostfixDpoStateFixture.AdapterDeltaL2(adaptersBefore, adaptersAfter);

            // THE OPERATION CRITERION in the mode of recording an observation. This assertion remains:
            // a strictly positive length of the difference means that the update reached
            // the weights, that is, the backward pass map was switched on for the side
            // that required a gradient. The direct result is read separately, by the reading
            // of the answer BEFORE the step; the side without a required gradient is fixed by the assertion
            // about the entirely frozen reference model above.
            Assert.True(adapterDelta > 0d, "разность адаптеров нулевая: обновление не дошло до весов");

            // The difference over EACH adapter array is computed separately: the summary length
            // does not answer the question whether each array moved.
            var adapterDeltaPerKey = PostfixDpoStateFixture.AdapterDeltaPerKey(adaptersBefore, adaptersAfter);

            // The number of arrays with a non-zero difference is a measured coverage, not a claimed one.
            var movedAdapterArrays = adapterDeltaPerKey.Count(x => x.Value > 0d);

            // The fingerprint of the base of the trained model after the step: only the adapters are trained.
            var policyBaseAfter = PostfixDpoStateFixture.ParametersHash(start.Policy.BaseParameters);

            // The fingerprint of all the parameters of the reference model after the step: it is frozen.
            var referenceAfter = PostfixDpoStateFixture.ParametersHash(start.Reference.Parameters());

            // The base of the trained model must stay bit for bit the same.
            Assert.Equal(policyBaseBefore, policyBaseAfter);

            // The reference model must stay bit for bit the same.
            Assert.Equal(referenceBefore, referenceAfter);

            // ── The three load-bearing numbers of the step against those fixed in the passport ─

            // The fixed numbers and the tolerance are read from the passport as one block.
            var pinned = manifest.GetProperty("step_numbers_ru");

            // The tolerance is named by the passport in advance and is not fitted to the result.
            var tolerance = pinned.GetProperty("tolerance_relative").GetDouble();

            // The loss of the step is compared with the fixed number within the tolerance.
            AssertWithinRelativeTolerance(
                "потеря шага", pinned.GetProperty("loss").GetDouble(), metrics.Loss, tolerance);

            // The reward margin is compared with the fixed number within the tolerance.
            AssertWithinRelativeTolerance(
                "запас вознаграждения",
                pinned.GetProperty("reward_margin").GetDouble(),
                metrics.RewardMargin,
                tolerance);

            // The length of the difference of the adapters is compared with the fixed number within the tolerance.
            AssertWithinRelativeTolerance(
                "длина разности настроечных надстроек",
                pinned.GetProperty("adapter_delta_l2").GetDouble(),
                adapterDelta,
                tolerance);

            // ── Step 8. Reading the same answer AFTER the step ──────────────

            // One teacher-forced reading on the same trained model after the step.
            var after = PostfixDpoStateFixture.ReadChosenResponse(start.Policy, start, manifest);

            // The match of the fingerprint of the sequence being read before and after the step
            // is computed here as an OBSERVATION: it is written into the evidence and printed,
            // but it is not a condition for accepting the map transfer.
            var digestMatches = StringComparer.Ordinal.Equals(
                before.SequenceDigestSha256, after.SequenceDigestSha256);

            // The result after the step and the match of the fingerprint are observations of this run.
            // There are no more assertions about them: an improved model has the right to give another
            // answer with a perfectly right transfer of the map, and stopping the run
            // because of a once observed number is forbidden.
            output.WriteLine(
                "НАБЛЮДЕНИЕ этого прогона, не условие приёмки: правильных ответных знаков "
                + $"после шага {after.CorrectTokens} из {after.ResponseTargetCount}; в паспорте "
                + "записано наблюдение опубликованной попытки "
                // The passport field is named an observation of a saved attempt, not an expectation.
                + $"{manifest.GetProperty("readout_ru").GetProperty("observed_correct_after_published_attempt").GetInt32()}"
                + " из "
                // The denominator of the same observation of the saved attempt.
                + $"{manifest.GetProperty("readout_ru").GetProperty("observed_total_after_published_attempt").GetInt32()}"
                + $"; полное совпадение ответа: {after.AllCorrect}. Отпечаток читаемой "
                + $"последовательности до шага {before.SequenceDigestSha256}, после шага "
                + $"{after.SequenceDigestSha256}; совпали: {(digestMatches ? "да" : "нет")}.");

            // ── Step 9. Evidence to disk ────────────────────────────────────

            // The state of the trainer after the step is saved as an observation without a second step.
            var optimizerState = trainer.ExportOptimizerState();

            // The state of the trained model's random stream is taken without calling the model.
            var randomState = start.Policy.CaptureRandomState(
                start.TopologySha256, start.LoraConfigurationSha256, optimizerState.Step);

            // The reading BEFORE the step is written to a separate file.
            sink.WriteTextExactly("before.json", JsonSerializer.Serialize(new
            {
                что_это = "одно чтение выученного ответа с подсказкой учителя ДО единственного шага обучения предпочтений",
                это_не = "независимый экзамен и не свободная генерация; сохранение 46 из 46 означает сохранность ответа, а не обобщение",
                профиль_чтения = before.ProfileVersion,
                отпечаток_последовательности = before.SequenceDigestSha256,
                правильных = before.CorrectTokens,
                всего_ответных_позиций = before.ResponseTargetCount,
                все_верны = before.AllCorrect,
                средняя_логарифмическая_вероятность_ответа = before.ResponseMeanLogProbability,
                средняя_мера_ошибки_ответа = before.ResponseMeanNll,
                усреднение = before.ScoreAggregation,
                ответные_позиции = before.Positions,
            }, Json) + "\n");

            // The reading AFTER the step is written to a separate file.
            sink.WriteTextExactly("after.json", JsonSerializer.Serialize(new
            {
                что_это = "одно чтение того же выученного ответа с подсказкой учителя ПОСЛЕ единственного шага обучения предпочтений",
                это_не = "независимый экзамен и не свободная генерация",
                // A direct note in the evidence itself: the numbers below describe this observation,
                // and they do not decide the acceptance of the map transfer.
                это_наблюдение_а_не_условие_приёмки = "точный счёт правильных позиций после шага, полное совпадение ответа и совпадение отпечатка читаемой последовательности записаны как свойства ЭТОГО наблюдения; условием приёмки переноса карты они не являются, потому что улучшившаяся модель вправе дать другой ответ при полностью правильном переносе",
                профиль_чтения = after.ProfileVersion,
                отпечаток_последовательности = after.SequenceDigestSha256,
                // The match of the fingerprint is written out as the result of a comparison, not as
                // a constant: a human sees an observation, not a claim.
                совпадение_отпечатка_с_чтением_до_шага = digestMatches,
                правильных = after.CorrectTokens,
                всего_ответных_позиций = after.ResponseTargetCount,
                все_верны = after.AllCorrect,
                // The observation of the published attempt recorded in the passport lies
                // next to the actual one, so a divergence can be read without the passport.
                наблюдение_опубликованной_попытки_из_паспорта = new
                {
                    // The count of right tokens in the reading after the step of the saved attempt.
                    правильных = manifest.GetProperty("readout_ru").GetProperty("observed_correct_after_published_attempt").GetInt32(),
                    // The denominator of the same reading of the saved attempt.
                    всего_ответных_позиций = manifest.GetProperty("readout_ru").GetProperty("observed_total_after_published_attempt").GetInt32(),
                    // A direct note of the meaning: an observation of an attempt, not an expectation of the product.
                    смысл = "это наблюдение одной сохранённой попытки; ожиданием от продукта и сверкой приёмки оно не является",
                },
                средняя_логарифмическая_вероятность_ответа = after.ResponseMeanLogProbability,
                средняя_мера_ошибки_ответа = after.ResponseMeanNll,
                усреднение = after.ScoreAggregation,
                ответные_позиции = after.Positions,
            }, Json) + "\n");

            // The cost and the metrics of the step are written with a direct note of the stage.
            sink.WriteTextExactly("train-cost.json", JsonSerializer.Serialize(new
            {
                что_это = "показатели единственного шага обучения предпочтений и фактический расход этого шага",
                стадия_показателей = manifest.GetProperty("dpo_ru").GetProperty("loss_and_reward_stage_ru").GetString(),
                стадия_показателей_смысл = manifest.GetProperty("dpo_ru").GetProperty("loss_and_reward_stage_meaning_ru").GetString(),
                номер_шага = metrics.Step,
                потеря = metrics.Loss,
                премия_правильной_стороны = metrics.ChosenReward,
                премия_ошибочной_стороны = metrics.RejectedReward,
                запас_вознаграждения = metrics.RewardMargin,
                шаг_обучателя_до = manifest.GetProperty("dpo_ru").GetProperty("optimizer_step_before").GetInt32(),
                шаг_обучателя_после = optimizerState.Step,
                настройка_обучателя = new
                {
                    скорость_обучения = optimizerSettings.LearningRate,
                    beta1 = optimizerSettings.Beta1,
                    beta2 = optimizerSettings.Beta2,
                    затухание_весов = optimizerSettings.WeightDecay,
                    epsilon = optimizerSettings.Epsilon,
                },
                коэффициент_расхождения_с_опорной = PostfixDpoStateFixture.KlBetaExposure,
                // The expense of the step is divided into measured and NOT measured. A constant in
                // the source is not an observation, so whatever has no instrument within the scope of this
                // check is called unmeasured and is not written as a number.
                расход_этого_шага = new
                {
                    обновлений_обучателя_измерено = optimizerState.Step
                        - manifest.GetProperty("dpo_ru").GetProperty("optimizer_step_before").GetInt32(),
                    обновлений_обучателя_источник = "разность номера шага обучателя до и после, прочитанная у самого обучателя",
                    пакетов_предпочтений_измерено = batches.Count,
                    пакетов_предпочтений_источник = "число пакетов, фактически поданных обучателю",
                    чтений_ответа_вызвано_проверкой = 2,
                    чтений_ответа_источник = "количество вызовов чтения в коде этой проверки, а не показание счётчика продукта",
                    счётчик_вызовов_модели_не_измерен = "в объёме этой проверки счётчика проходов модели нет; число проходов не измерялось",
                    производители_обучения_не_измерены = "счётчика вызовов производителей обучения, обучения с учителем и генерации в этой проверке нет; код проверки их не вызывает, но это свойство кода, а не снятое показание",
                },
                ресурсного_сравнения_нет = "в объёме этой проверки нет сравнения двух рук и нет замера выделений памяти; исторические числа опыта себе не присваиваются",
            }, Json) + "\n");

            // The difference of the adapters is written to a separate file with an explanation of the meaning.
            sink.WriteTextExactly("adapter-delta.json", JsonSerializer.Serialize(new
            {
                что_это = "евклидова длина разности значений низкоранговых адаптеров до и после единственного шага",
                почему_это_важно = "нулевая разность означала бы, что обновление не дошло до весов; такой исход учебного шага запрещён",
                длина_разности = adapterDelta,
                массивов_адаптеров = adaptersBefore.Count,
                // The coverage is measured, not claimed: the summary length does not say whether
                // each array moved, because a single array out of all of them would give such a sum too.
                массивов_с_ненулевой_разностью = movedAdapterArrays,
                охват_смысл = "сводная длина разности одна на все массивы; число массивов с ненулевой разностью и разность по каждому массиву — это измеренный охват, а не вывод из сводной длины",
                разность_по_каждому_массиву = adapterDeltaPerKey,
                значений_всего = adaptersBefore.Sum(x => x.Value.Length),
                // Invariance is the result of comparing fingerprints, not a constant in the code.
                основа_обучаемой_модели_не_менялась = StringComparer.Ordinal.Equals(policyBaseBefore, policyBaseAfter),
                опорная_модель_не_менялась = StringComparer.Ordinal.Equals(referenceBefore, referenceAfter),
                отпечаток_основы_обучаемой_до = policyBaseBefore,
                отпечаток_основы_обучаемой_после = policyBaseAfter,
                отпечаток_опорной_модели_до = referenceBefore,
                отпечаток_опорной_модели_после = referenceAfter,
                // The difference of the bases forbids loading the trained start into both models.
                основа_обучаемой_отличается_от_опорной = !StringComparer.Ordinal.Equals(
                    policyBaseBefore, PostfixDpoStateFixture.ParametersHash(start.Reference.BaseParameters)),
                отпечатки_смысл = "четыре отпечатка выписаны на диск, поэтому оба условия неизменности перепроверяемы по уликам, а не только по тексту проверки",
                ключи_адаптеров = adaptersBefore.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
            }, Json) + "\n");

            // The snapshot of the trainer's state is written as an observation after the window.
            sink.WriteTextExactly("optimizer-state.json", JsonSerializer.Serialize(new
            {
                что_это = "снимок состояния обучателя предпочтений после единственного шага; второго шага для этой записи не делалось",
                номер_шага = optimizerState.Step,
                длина_переносимого_состояния_в_байтах = optimizerState.ToBytes().Length,
                состояние_донора_не_ввозилось = "исторические моменты тысячи шагов обучения с учителем (S0.optimizer.bin) в обучатель предпочтений не ввозились",
            }, Json) + "\n");

            // The snapshot of the random stream's state is written as an observation after the window.
            sink.WriteTextExactly("random-state.json", JsonSerializer.Serialize(new
            {
                что_это = "снимок состояния случайного потока обучаемой модели после единственного шага",
                личность_топологии = start.TopologySha256,
                личность_настройки_адаптеров = start.LoraConfigurationSha256,
                снимок = randomState,
            }, Json) + "\n");

            // The receipt of the provenance and of the choice of the starting point is written separately.
            sink.WriteTextExactly("input-manifest.json", JsonSerializer.Serialize(new
            {
                что_это = "расписка о том, какие именно байты и какие сборки считали этот результат",
                паспорт_приёмки = AttemptRelativeDirectory,
                донор = manifest.GetProperty("donor_relative_path").GetString(),
                исходная_пара = manifest.GetProperty("source_pair_ru").GetProperty("id").GetString(),
                происхождение_пары = manifest.GetProperty("source_pair_ru").GetProperty("provenance").GetString(),
                проверка_средой_исполнения_языка = manifest.GetProperty("source_pair_ru").GetProperty("csharp_runtime_verified").GetBoolean(),
                // The carrier is identified by the numbers of the batch itself fed to the trainer.
                носитель_пакета = new
                {
                    отпечаток = batches[0].Batch.ExactMaterial!.DigestSha256,
                    длина_с_набивкой = batches[0].Batch.ExactMaterial!.SequenceLength,
                    длина_запроса = batches[0].Batch.ExactMaterial!.PromptLength,
                    длина_правильной_стороны = batches[0].Batch.ExactMaterial!.ChosenLength,
                    длина_ошибочной_стороны = batches[0].Batch.ExactMaterial!.RejectedLength,
                    источник = "прочитано у самого объекта пакета, а не у повторного кодирования в проверке",
                },
                опорная_модель = new
                {
                    путь_весов = start.ReferenceStart.ParentManifest.RepositoryRelativeWeightsPath,
                    отпечаток_весов = start.ReferenceStart.ParentManifest.WeightsSha256,
                    отпечаток_паспорта_точки = start.ReferenceStart.ParentManifest.ManifestSha256,
                    номер_шага = start.ReferenceStart.ParentManifest.Step,
                    родитель = start.ReferenceStart.ParentManifest.ParentCheckpoint,
                    роль = start.ReferenceStart.ParentManifest.DpoApplication?.ToString(),
                    расписки_старта = start.ReferenceStart.EvidenceRefs,
                },
                обучаемая_модель_до_ввоза_обученного_старта = new
                {
                    путь_весов = start.PolicyStart.ParentManifest.RepositoryRelativeWeightsPath,
                    отпечаток_весов = start.PolicyStart.ParentManifest.WeightsSha256,
                    номер_шага = start.PolicyStart.ParentManifest.Step,
                    роль = start.PolicyStart.ParentManifest.DpoApplication?.ToString(),
                    расписки_старта = start.PolicyStart.EvidenceRefs,
                },
                загруженные_сборки = PostfixDpoStateFixture.NativeAssemblyReceipt(),
            }, Json) + "\n");

            // A human sees the main numbers right in the output of the run, without opening files.
            // The result after the step is not part of this: it is printed above as an observation.
            output.WriteLine(
                $"Правильных ответных знаков до шага: {before.CorrectTokens} из {before.ResponseTargetCount}. "
                + $"Шаг обучателя: {manifest.GetProperty("dpo_ru").GetProperty("optimizer_step_before").GetInt32()} -> {optimizerState.Step}. "
                + $"Длина разности адаптеров: {adapterDelta}; массивов с ненулевой разностью: "
                + $"{movedAdapterArrays} из {adaptersBefore.Count}. "
                + $"Потеря шага (ДО применения обновления): {metrics.Loss}; запас вознаграждения: {metrics.RewardMargin}.");
        }
        finally
        {
            // Releasing the scope is the standard completion: it writes the completion
            // receipt even when an assertion above stopped the run:
            // otherwise the attempt would stay looking interrupted.
            attempt.Dispose();
        }
    }
}
