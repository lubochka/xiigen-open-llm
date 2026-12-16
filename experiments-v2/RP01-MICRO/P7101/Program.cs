// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// ─────────────────────────────────────────────────────────────────────────────
// Experiment 71 ("the perplexity of a model on different alphabets of events"),
// passport P71-PRIMARY-01, subcase P71.1, check profile D08.
//
// One factor is the alphabet of events:
//   arm A is words gathered into synonym operations (level 2);
//   arm B is twelve logical predicates from the parse tree (level 3).
// Everything else is the same: the sources, the order of the files, the teacher, the panel of laws,
// the reader, the rule of cutting the probe.
//
// The learner is the native product memory of pairs of events,
// 12.SemanticCompiler/Prediction/NgramPredictor.cs, the class BigramModelV2.
// For every arm a SEPARATE instance is created and EXACTLY ONE
// full pass of its training stream is made.
//
// All lines of this file are written for the experiment, so each of them carries
// a human comment.
// ─────────────────────────────────────────────────────────────────────────────

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using SemanticCompiler.Prediction;

namespace P7101;

// The record of one decision of the reader: the input, the candidates, the score, the answer and the reference.
public sealed class DecisionRecord
{
    // The human name of the law by which the decision was made.
    public string Закон;
    // The name of the arm: A or B.
    public string Плечо;
    // The verbatim text of the probe is what was really given to the input.
    public string Пробник_текст;
    // What the text was bounded by: by which token it was cut.
    public string Пробник_разрез;
    // The verbatim list of the events of the probe in this alphabet.
    public List<string> Пробник_события;
    // How many events came out in the probe.
    public int Событий_в_пробнике;
    // How many of them are known logical predicates.
    public int Из_них_известных_предикатов;
    // The mark that the fall of level 3 to level 2 is switched off in this copy.
    public bool Падение_уровня3_выключено;
    // The last event of the probe is what the first step of a candidate is conditioned by.
    public string Обусловливающее_событие;
    // The events of the candidate "return" in this alphabet.
    public List<string> Кандидат_возврат_события;
    // The events of the candidate "throw" in this alphabet.
    public List<string> Кандидат_бросок_события;
    // The sum of the conditional logarithms for the candidate "return".
    public double Счёт_возврат;
    // The sum of the conditional logarithms for the candidate "throw".
    public double Счёт_бросок;
    // How many summands really entered the score of the candidate "return".
    public int Слагаемых_возврат;
    // How many summands really entered the score of the candidate "throw".
    public int Слагаемых_бросок;
    // The step-by-step probabilities given by the trained model.
    public List<string> Вероятности_по_шагам;
    // Whether there is a signal in this decision: whether the scores of the candidates differ.
    public bool Сигнал_есть;
    // How the answer was received: by the score or by the tie rule.
    public string Как_выбран_ответ;
    // The actual answer of the reader.
    public string Ответ;
    // The reference received separately by the kind of the node of the code parse.
    public string Эталон;
    // Whether the answer matched the reference.
    public bool Верно;
}

// One arm of the experiment: its own alphabet, its own stream, its own instance of the learner.
public sealed class Arm
{
    // The name of the arm: A or B.
    public string Имя;
    // The human description of the alphabet of events.
    public string Алфавит;
    // The function that turns a source text into a list of events of this alphabet.
    public Func<string, List<string>> Разметка;
    // The events of the candidate "return" in this alphabet.
    public List<string> КандидатВозврат;
    // The events of the candidate "throw" in this alphabet.
    public List<string> КандидатБросок;
    // The training stream of events.
    public List<string> УчебныеСобытия;
    // The training stream in the numbers of the vocabulary.
    public List<int> УчебныеНомера;
    // The vocabulary built only over the training stream.
    public Dictionary<string, int> Словарь;
    // A separate number for unknown events.
    public int НомерНезнакомого;
    // The examination stream of events.
    public List<string> ЭкзаменСобытия;
    // The examination stream in the numbers of the vocabulary.
    public List<int> ЭкзаменНомера;
    // The trained learner itself is a separate instance per arm.
    public BigramModelV2 Учитель = new BigramModelV2();
}

// The program of the experiment: one sequential run, nothing in the background.
public static class Program
{
    // The directory of the readings, which is also the only place where the results are written.
    private static string R;

    // The journal of human-readable lines of the course of the experiment; it also gets into the output stream.
    private static readonly List<string> Журнал = new List<string>();

    // The list of errors of the stages; an empty list means that the stages are finished.
    private static readonly List<string> Ошибки = new List<string>();

    // Four training sources strictly in the given order; they must not be changed.
    private static readonly string[] УчебныеИсходники =
    {
        "class R_1{int M(int x){if(x<1)return 1;return x;}}",
        "class T_1{int M(int x){if(x<1)throw new System.Exception();return x;}}",
        "class R_2{int M(int x){if(x<2)return 2;return x;}}",
        "class T_2{int M(int x){if(x<2)throw new System.Exception();return x;}}",
    };

    // The first examination law; its reference is a return.
    private const string ЭкзаменR3 = "class R_3{int M(int x){if(x<3)return 3;return x;}}";

    // The second examination law; its reference is a throw.
    private const string ЭкзаменT3 = "class T_3{int M(int x){if(x<3)throw new System.Exception();return x;}}";

    // The negative control: an input without distinguishing features, one and the same into both arms.
    private const string КонтрольныйЗакон = "class C_0{int M(int x){return x;}}";

    // The snapshot of the original design named by the passport.
    private const string СнимокПаспорта = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c";

    // The entry point: it gathers the fingerprints, trains two arms, measures and records.
    public static int Main(string[] args)
    {
        // We write the output stream in the UTF-8 encoding, otherwise the Russian letters in the journal will break.
        Console.OutputEncoding = Encoding.UTF8;
        // The directory of the readings comes as the first argument from the launch script.
        R = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "results", "attempt-0001");
        // The directory must exist before the first writing.
        Directory.CreateDirectory(R);
        // We print the title of the experiment so that a human can read the output stream.
        Скажи("=== P7101: опыт 71, подслучай P71.1, профиль D08 ===");
        // We print the only factor of the comparison.
        Скажи("Один фактор: алфавит событий. A — слова-операции (уровень 2), B — логические предикаты (уровень 3).");

        // ── Step 1: the fingerprints before the first call of the model ───────────────────────
        // We record the time of taking the fingerprints to prove the order of the actions.
        string отпечаткиСняты = DateTime.UtcNow.ToString("o");
        // We gather all fingerprints in one piece.
        var отпечатки = СобериОтпечатки();
        // We report that the fingerprints are taken before any call of the model.
        Скажи("Отпечатки сняты до первого вызова модели: " + отпечаткиСняты);

        // ── Step 2: we assemble both arms on one and the same data ──────────────
        // The training stream is a concatenation of the four sources by a line feed.
        string учебныйТекст = string.Join("\n", УчебныеИсходники);
        // The examination stream is the two laws by a line feed, in the same order.
        string экзаменТекст = string.Join("\n", ЭкзаменR3, ЭкзаменT3);

        // Arm A: the alphabet of words gathered into synonym operations.
        var плечоA = new Arm
        {
            // The name of the arm for the readings.
            Имя = "A",
            // The human description of the alphabet.
            Алфавит = "уровень 2: слова идентификаторов после отбрасывания служебных, усечения окончаний и сборки в операции-синонимы",
            // The marking of a text into events of this alphabet.
            Разметка = SemanticTokenizerPipeline.Level2Tokens,
            // The candidate "return" is encoded by the same marker of texts from the word return, exactly as the passport prescribed.
            КандидатВозврат = SemanticTokenizerPipeline.Level2Tokens("return"),
            // The candidate "throw" is encoded by the same marker of texts from the word throw.
            КандидатБросок = SemanticTokenizerPipeline.Level2Tokens("throw"),
        };

        // Arm B: the alphabet of the twelve logical predicates of the parse tree.
        var плечоB = new Arm
        {
            // The name of the arm for the readings.
            Имя = "B",
            // The human description of the alphabet.
            Алфавит = "уровень 3: двенадцать логических предикатов, снятых с узлов дерева разбора кода",
            // The marking of a text into events of this alphabet; the fall to level 2 is switched off in the copy.
            Разметка = SemanticTokenizerPipeline.Level3Tokens,
            // The candidate "return" is the event RETURN itself.
            КандидатВозврат = new List<string> { "RETURN" },
            // The candidate "throw" is the event THROW itself.
            КандидатБросок = new List<string> { "THROW" },
        };

        // We prepare the streams and the vocabularies for every arm in the same way.
        foreach (var плечо in new[] { плечоA, плечоB })
        {
            // The training events of this arm.
            плечо.УчебныеСобытия = плечо.Разметка(учебныйТекст);
            // The vocabulary is built only over the training stream: this is a requirement of the passport.
            var закодировано = SemanticTokenizerPipeline.Encode(плечо.УчебныеСобытия);
            // The numbers of the training stream.
            плечо.УчебныеНомера = закодировано.Encoded;
            // The vocabulary itself.
            плечо.Словарь = закодировано.Vocab;
            // The separate number for unknown events goes right after the vocabulary.
            плечо.НомерНезнакомого = плечо.Словарь.Count;
            // The examination events of this arm.
            плечо.ЭкзаменСобытия = плечо.Разметка(экзаменТекст);
            // The examination numbers: a known event gets its own number, an unknown one the separate one.
            плечо.ЭкзаменНомера = КодируйПоСловарю(плечо.ЭкзаменСобытия, плечо.Словарь, плечо.НомерНезнакомого);
            // We print the sizes so that the journal shows what we worked with.
            Скажи(string.Format(
                "Плечо {0}: учебных событий {1}, словарь {2}, экзаменационных событий {3}.",
                плечо.Имя, плечо.УчебныеСобытия.Count, плечо.Словарь.Count, плечо.ЭкзаменСобытия.Count));
        }

        // ── Step 3: the state before training is a named refusal and not a zero ─────
        // We record the time of the first call of the model to prove the order.
        string первыйВызов = DateTime.UtcNow.ToString("o");
        // Here we gather the named refusals of the untrained instances.
        var состояниеДо = new List<object>();
        // We ask every untrained instance for a measurement of the perplexity.
        foreach (var плечо in new[] { плечоA, плечоB })
        {
            // The call of the measurement on an untrained instance.
            var отказ = плечо.Учитель.Evaluate(плечо.ЭкзаменНомера);
            // We record exactly a refusal with its name and not a zero accuracy.
            состояниеДо.Add(new Dictionary<string, object>
            {
                // Which arm was asked.
                ["плечо"] = плечо.Имя,
                // Whether the instance is trained at this moment.
                ["экземпляр_обучен"] = false,
                // Whether the measurement succeeded.
                ["измерение_удалось"] = отказ.IsSuccess,
                // The name of the refusal given by the mechanism itself.
                ["код_отказа"] = отказ.ErrorCode,
                // The text of the refusal given by the mechanism itself.
                ["текст_отказа"] = отказ.ErrorMessage,
                // A human explanation of what this means.
                ["смысл"] = "модель не обучена: измерение затруднения не определено, ноль точности здесь записывать нельзя",
                // The non-empty pairs in the table of counters before training.
                ["непустых_пар_до_обучения"] = плечо.Учитель.UniqueBigramCount,
                // The size of the vocabulary of the model before training.
                ["размер_словаря_модели_до_обучения"] = плечо.Учитель.VocabSize,
            });
            // We print the refusal in human language.
            Скажи(string.Format("Плечо {0} до обучения: отказ «{1}» ({2}).", плечо.Имя, отказ.ErrorMessage, отказ.ErrorCode));
        }

        // We record the state before training together with the fingerprints.
        ЗапишиJson("before.json", new Dictionary<string, object>
        {
            // The name of the experiment, of the subcase and of the check profile.
            ["опыт"] = "P71-PRIMARY-01 / P71.1 / D08",
            // When the fingerprints were taken.
            ["отпечатки_сняты_utc"] = отпечаткиСняты,
            // When the model was called for the first time.
            ["первый_вызов_модели_utc"] = первыйВызов,
            // The proof of the order: the fingerprints are earlier than the first call.
            ["отпечатки_раньше_первого_вызова"] = string.CompareOrdinal(отпечаткиСняты, первыйВызов) <= 0,
            // The fingerprints themselves.
            ["отпечатки"] = отпечатки,
            // The state before training is named refusals.
            ["состояние_до_обучения"] = состояниеДо,
        });

        // ── Step 4: the description of the arms and the probes before training ────────────────────
        // We obtain the references separately from the reader, by the kind of the node of the code parse.
        string эталонR3 = ProbeAdapter.GoldFromSyntaxKind(ЭкзаменR3);
        // The reference of the second law.
        string эталонT3 = ProbeAdapter.GoldFromSyntaxKind(ЭкзаменT3);
        // The reference of the control input: it exists too, and this is important for the conclusion.
        string эталонC0 = ProbeAdapter.GoldFromSyntaxKind(КонтрольныйЗакон);
        // We print the references, stressing that they are not passed to the reader.
        Скажи(string.Format("Эталоны по виду узла разбора: R_3 → {0}, T_3 → {1}, контроль C_0 → {2}. Читателю не передаются.", эталонR3, эталонT3, эталонC0));

        // We cut the probes by the main rule, the same way for both arms.
        var пробникR3 = ProbeAdapter.TruncateBeforeFirstReturnOrThrow(ЭкзаменR3);
        // The probe of the second law.
        var пробникT3 = ProbeAdapter.TruncateBeforeFirstReturnOrThrow(ЭкзаменT3);
        // The probe of the negative control.
        var пробникC0 = ProbeAdapter.TruncateBeforeFirstReturnOrThrow(КонтрольныйЗакон);

        // We check the condition of the refutation: whether the answer leaked into the probe of arm A.
        var утечка = ПроверьУтечку(плечоA, пробникR3, пробникT3);

        // We record the description of the arms: the alphabets, the streams, the vocabularies, the probes, the candidates.
        ЗапишиJson("arms.json", new Dictionary<string, object>
        {
            // The name of the experiment.
            ["опыт"] = "P71-PRIMARY-01 / P71.1 / D08",
            // What exactly differs between the arms.
            ["единственный_фактор"] = "алфавит событий: уровень 2 против уровня 3",
            // What is the same in both arms.
            ["одинаково_в_обоих_плечах"] = new[]
            {
                "исходные тексты и их порядок",
                "учитель BigramModelV2 из 12.SemanticCompiler/Prediction/NgramPredictor.cs",
                "панель из двух экзаменационных законов",
                "читатель закона следующего события",
                "правило обрезания пробника по исходному тексту",
                "правило ничьей в пользу RETURN",
            },
            // The description of every arm.
            ["плечи"] = new[] { ОпишиПлечо(плечоA), ОпишиПлечо(плечоB) },
            // How the probe is cut and what justifies this.
            ["правило_пробника"] = new Dictionary<string, object>
            {
                // The human description of the main rule.
                ["основное"] = "взять исходный текст экзамена, найти через разбор кода первую лексему-ключевое-слово return или throw, обрезать текст по началу её участка и подать этот префикс; одинаково для обоих плеч",
                // Why this way and not by the list of events.
                ["зачем"] = "обрезание по списку событий уровня 2 втянуло бы в пробник слова system и excep из new System.Exception(), то есть сам ответ в переодетом виде",
                // The probe of the first law.
                ["R_3"] = ОпишиПробник(пробникR3),
                // The probe of the second law.
                ["T_3"] = ОпишиПробник(пробникT3),
                // The probe of the control.
                ["контроль_C_0"] = ОпишиПробник(пробникC0),
            },
            // The check of the condition of the refutation.
            ["условие_опровержения"] = утечка,
            // The references obtained separately from the reader.
            ["эталоны"] = new Dictionary<string, object>
            {
                // Where the references are taken from.
                ["источник"] = "вид узла дерева разбора: первый ReturnStatementSyntax или ThrowStatementSyntax в порядке текста",
                // The reference of the first law.
                ["R_3"] = эталонR3,
                // The reference of the second law.
                ["T_3"] = эталонT3,
                // The reference of the control.
                ["контроль_C_0"] = эталонC0,
                // A direct statement about the isolation of the reference.
                ["читателю_передан"] = false,
            },
        });

        // ── Step 5: the actual training, exactly two calls ───────────────
        // We count the allocated bytes before training to estimate the cost of the transition.
        long выделеноДо = GC.GetTotalAllocatedBytes();
        // Here we gather the state after training for every arm.
        var состояниеПосле = new List<object>();
        // We train every arm by one full pass of its training stream.
        foreach (var плечо in new[] { плечоA, плечоB })
        {
            // The allocated bytes before the training of exactly this arm.
            long выделеноПлечоДо = GC.GetTotalAllocatedBytes();
            // A stopwatch for the training itself.
            var часы = Stopwatch.StartNew();
            // The only training call of this arm, one full pass of the stream.
            var обучение = плечо.Учитель.Train(плечо.УчебныеНомера, vocabSizeHint: плечо.НомерНезнакомого + 1);
            // We stop the stopwatch right after the training.
            часы.Stop();
            // The allocated bytes after the training of this arm.
            long выделеноПлечоПосле = GC.GetTotalAllocatedBytes();
            // If the training did not succeed, this is a failure of the stage and not a zero accuracy.
            if (!обучение.IsSuccess)
                Ошибки.Add(string.Format("плечо {0}: обучение не завершено — {1} ({2})", плечо.Имя, обучение.ErrorMessage, обучение.ErrorCode));
            // We count the counters of pairs over the same training stream to compare the table of the model.
            var счётчики = ПосчитайПары(плечо.УчебныеНомера);
            // We record the state after training.
            состояниеПосле.Add(new Dictionary<string, object>
            {
                // Which arm was trained.
                ["плечо"] = плечо.Имя,
                // Whether the training succeeded.
                ["обучение_удалось"] = обучение.IsSuccess,
                // The name of the refusal if the training did not succeed.
                ["код_отказа"] = обучение.IsSuccess ? "" : обучение.ErrorCode,
                // How many training calls were made for this arm.
                ["вызовов_обучения"] = 1,
                // How many full passes of the training stream were made.
                ["полных_проходов_потока"] = 1,
                // The non-empty pairs in the table of counters by the data of the model itself.
                ["непустых_пар_по_модели"] = плечо.Учитель.UniqueBigramCount,
                // The non-empty pairs counted separately over the same stream.
                ["непустых_пар_посчитано_по_потоку"] = счётчики.Count,
                // Whether the two independent counts agree: this is a check of reliability.
                ["подсчёты_сходятся"] = плечо.Учитель.UniqueBigramCount == счётчики.Count,
                // The size of the vocabulary of the model itself after training.
                ["размер_словаря_модели"] = плечо.Учитель.VocabSize,
                // The size of the vocabulary of events built over the training stream.
                ["размер_словаря_событий"] = плечо.Словарь.Count,
                // The table of the counters of pairs in human language.
                ["счётчики_пар"] = ОпишиСчётчики(счётчики, плечо.Словарь),
                // Whether the table of counters is non-empty: a direct answer to the requirement of the work order.
                ["таблица_счётчиков_непуста"] = плечо.Учитель.UniqueBigramCount > 0,
                // The time of the training in milliseconds.
                ["время_обучения_мс"] = Math.Round(часы.Elapsed.TotalMilliseconds, 3),
                // The bytes allocated during the training of this arm.
                ["выделено_байт_за_обучение"] = выделеноПлечоПосле - выделеноПлечоДо,
            });
            // We print the outcome of the training in human language.
            Скажи(string.Format(
                "Плечо {0} обучено: непустых пар {1}, словарь модели {2}, время {3} мс.",
                плечо.Имя, плечо.Учитель.UniqueBigramCount, плечо.Учитель.VocabSize,
                Math.Round(часы.Elapsed.TotalMilliseconds, 3)));
        }
        // The allocated bytes after the training of both arms.
        long выделеноПосле = GC.GetTotalAllocatedBytes();

        // We record the state after training.
        ЗапишиJson("after.json", new Dictionary<string, object>
        {
            // The name of the experiment.
            ["опыт"] = "P71-PRIMARY-01 / P71.1 / D08",
            // The state of every arm after training.
            ["состояние_после_обучения"] = состояниеПосле,
            // How many training calls were made in the experiment in total.
            ["всего_вызовов_обучения"] = 2,
            // The bytes allocated for both trainings together.
            ["выделено_байт_на_оба_обучения"] = выделеноПосле - выделеноДо,
            // There are no neural calls in the experiment by the design of the mechanism.
            ["нейронных_вызовов"] = 0,
            // The layers of a neural model are not applicable to this mechanism.
            ["слои_модели_всего_и_обучаемых"] = "не применяется: BigramModelV2 — таблица счётчиков пар событий, а не нейронная сеть",
            // The Unit/Flow levels are not involved in the isolated host.
            ["уровни_unit_flow_и_глубина"] = "не применяется: изолированный хост опыта вызывает BigramModelV2 напрямую, уровни ILogicalUnit/ILogicalFlow не задействованы",
        });

        // ── Step 6: four finite measurements of the perplexity ────────────────────
        // Here we gather four measurements: two per arm.
        var измерения = new List<object>();
        // For every arm we measure the perplexity on its own training and its own examination stream.
        foreach (var плечо in new[] { плечоA, плечоB })
        {
            // The measurement on the own training stream.
            измерения.Add(Измерь(плечо, "учебный поток", плечо.УчебныеСобытия, плечо.УчебныеНомера));
            // The measurement on the own examination stream.
            измерения.Add(Измерь(плечо, "экзаменационный поток", плечо.ЭкзаменСобытия, плечо.ЭкзаменНомера));
        }

        // ── Step 7: four assigned decisions of the reader ──────────────────────
        // Here we gather all decisions of the reader.
        var решения = new List<DecisionRecord>();
        // Four assigned decisions: two laws per arm.
        foreach (var плечо in new[] { плечоA, плечоB })
        {
            // The decision by the first law.
            решения.Add(Реши(плечо, "R_3", пробникR3, эталонR3));
            // The decision by the second law.
            решения.Add(Реши(плечо, "T_3", пробникT3, эталонT3));
        }

        // ── Step 8: the negative control above the passport ────────────────────
        // We count the control decisions separately and do not mix them into the main result.
        var контрольныеРешения = new List<DecisionRecord>();
        // We give one and the same input without distinguishing features to both arms.
        foreach (var плечо in new[] { плечоA, плечоB })
        {
            // The decision by the control input.
            контрольныеРешения.Add(Реши(плечо, "контроль C_0", пробникC0, эталонC0));
        }

        // ── Step 9: the outcomes over the panel of laws ──────────────────────────────────
        // We count the outcomes for every arm separately.
        var итогиПлеч = new List<object>();
        // We go over the arms in the same order.
        foreach (var плечо in new[] { плечоA, плечоB })
        {
            // The decisions of exactly this arm on the assigned panel.
            var свои = решения.FindAll(р => р.Плечо == плечо.Имя);
            // How many answers matched the reference.
            int верных = свои.FindAll(р => р.Верно).Count;
            // How many decisions had a real signal.
            int сСигналом = свои.FindAll(р => р.Сигнал_есть).Count;
            // How many right ones among the decisions with a signal.
            int верныхССигналом = свои.FindAll(р => р.Сигнал_есть && р.Верно).Count;
            // We record the outcome of the arm.
            итогиПлеч.Add(new Dictionary<string, object>
            {
                // The name of the arm.
                ["плечо"] = плечо.Имя,
                // The description of the alphabet.
                ["алфавит"] = плечо.Алфавит,
                // The right answers of all presented.
                ["верных_из_всех"] = string.Format("{0}/{1}", верных, свои.Count),
                // The share of the right ones of all.
                ["доля_верных_из_всех"] = свои.Count > 0 ? Math.Round(верных / (double)свои.Count, 4) : (object)null,
                // How many decisions had a signal.
                ["решений_с_сигналом"] = сСигналом,
                // The right ones among the decisions with a signal; without a signal this is not measured.
                ["верных_из_решений_с_сигналом"] = сСигналом > 0 ? string.Format("{0}/{1}", верныхССигналом, сСигналом) : "не измерено: ни одно решение не имело сигнала",
                // The coverage: the share of the decisions where the alphabet gave a distinguishing signal.
                ["покрытие_сигналом"] = свои.Count > 0 ? Math.Round(сСигналом / (double)свои.Count, 4) : (object)null,
            });
        }

        // The control of a constant answer is computed analytically, without calls of the model.
        var контрольПостоянного = new Dictionary<string, object>
        {
            // What kind of control this is.
            ["что_это"] = "контроль постоянного ответа: отвечать всегда RETURN, не глядя на вход",
            // How many such an answerer guesses on the assigned panel.
            ["верных_из_всех"] = "1/2",
            // The share of the right ones of a constant answerer.
            ["доля_верных"] = 0.5,
            // How many calls of the model this cost.
            ["вызовов_модели"] = 0,
            // Why it is needed.
            ["зачем"] = "любое плечо с долей 0.5 на этой панели не отличимо от постоянного ответа",
        };

        // The control of a constant representation is analytical too, as the passport requires.
        var контрольПостоянногоПредставления = new Dictionary<string, object>
        {
            // What kind of control this is.
            ["что_это"] = "контроль постоянного представления: алфавит из одного события",
            // Which perplexity it gives.
            ["затруднение"] = 1.0,
            // Why exactly this one.
            ["почему"] = "при словаре из одного события сглаженная вероятность равна (n+1)/(n+1)=1, логарифм 0, затруднение 2^0=1",
            // What it proves.
            ["что_доказывает"] = "затруднение около единицы совместимо с полной потерей различия между возвратом и броском, поэтому низкое затруднение само по себе не качество",
            // How many calls of the model this cost.
            ["вызовов_модели"] = 0,
            // What it is not.
            ["чем_не_является"] = "это аналитический контроль, а не результат опыта",
        };

        // ── Step 10: the planned and the actual budget ───────────────────────────
        // The peak memory of the process at the moment the work ended.
        long пик = 0;
        // We take the peak of the working set from the own process.
        try { пик = Process.GetCurrentProcess().PeakWorkingSet64; } catch { пик = -1; }
        // We record the budget in two columns: assigned and actual.
        var бюджет = new Dictionary<string, object>
        {
            // The values assigned by the passport and the work order.
            ["назначено"] = new Dictionary<string, object>
            {
                // The training calls.
                ["вызовов_обучения"] = 2,
                // The full passes of the training stream per arm.
                ["полных_проходов_потока_на_плечо"] = 1,
                // The decisions of the reader on the assigned panel.
                ["решений_читателя"] = 4,
                // The finite measurements of the perplexity.
                ["конечных_измерений_затруднения"] = 4,
                // The neural calls.
                ["нейронных_вызовов"] = 0,
            },
            // Actually spent.
            ["фактически"] = new Dictionary<string, object>
            {
                // The training calls.
                ["вызовов_обучения"] = 2,
                // The full passes of the training stream per arm.
                ["полных_проходов_потока_на_плечо"] = 1,
                // The decisions of the reader on the assigned panel.
                ["решений_читателя"] = решения.Count,
                // The finite measurements of the perplexity.
                ["конечных_измерений_затруднения"] = измерения.Count,
                // The neural calls.
                ["нейронных_вызовов"] = 0,
            },
            // We list the operations above the passport in a separate line and do not include them silently.
            ["сверх_паспорта_отдельной_строкой"] = new[]
            {
                new Dictionary<string, object>
                {
                    // What exactly was done above.
                    ["операция"] = "отрицательный контроль: вход без различающих черт, один и тот же в оба плеча",
                    // Who assigned this.
                    ["кто_назначил"] = "обязательный контроль родителя-архитектора сверх паспорта",
                    // How many decisions of the reader this cost.
                    ["дополнительных_решений_читателя"] = контрольныеРешения.Count,
                    // How many trainings this cost.
                    ["дополнительных_обучений"] = 0,
                    // How many measurements of the perplexity this cost.
                    ["дополнительных_измерений_затруднения"] = 0,
                    // Whether this enters the main result.
                    ["входит_в_основной_результат"] = false,
                },
                new Dictionary<string, object>
                {
                    // What exactly was done above.
                    ["операция"] = "измерение затруднения на необученных экземплярах для записи именованного отказа",
                    // Who assigned this.
                    ["кто_назначил"] = "наряд родителя-архитектора: «до обучения вызови Evaluate на необученной модели и запиши именованный отказ»",
                    // How many calls of the measurement this cost.
                    ["дополнительных_вызовов_измерения"] = состояниеДо.Count,
                    // Why this is not a measurement.
                    ["почему_не_измерение"] = "оба вызова вернули отказ MODEL_NOT_TRAINED, числа затруднения не получено",
                    // Whether this enters the main result.
                    ["входит_в_основной_результат"] = false,
                },
            },
            // The observations of the cost without an established causality.
            ["наблюдения_стоимости"] = new Dictionary<string, object>
            {
                // The bytes allocated for both trainings.
                ["выделено_байт_на_оба_обучения"] = выделеноПосле - выделеноДо,
                // The working set peak of the process.
                ["пик_рабочего_набора_байт"] = пик,
                // A warning about the limit of the resolution of the meter.
                ["предел_разрешения"] = "опыт длится единицы миллисекунд, один прогон; причинность разницы времени между плечами не установлена и не заявляется",
            },
        };

        // ── Step 11: we record the measurements and the outcomes ────────────────────────────
        // We write the main file of measurements.
        ЗапишиJson("metrics.json", new Dictionary<string, object>
        {
            // The name of the experiment.
            ["опыт"] = "P71-PRIMARY-01 / P71.1 / D08",
            // The snapshot of the original design.
            ["снимок_паспорта"] = СнимокПаспорта,
            // Four finite measurements of the perplexity.
            ["измерения_затруднения"] = измерения,
            // A direct warning that the alphabets are not comparable.
            ["о_сравнении_затруднений"] = "затруднение каждого алфавита — диагностика в своих единицах; проценты между алфавитами не сравниваются; сравниваются правильность и покрытие на одной панели законов",
            // The assigned decisions of the reader.
            ["решения_на_панели"] = решения,
            // The outcomes by arms.
            ["итоги_плеч"] = итогиПлеч,
            // The control decisions above the passport.
            ["отрицательный_контроль"] = new Dictionary<string, object>
            {
                // What kind of control this is.
                ["что_это"] = "вход без различающих черт, один и тот же текст в оба плеча",
                // Which text was given.
                ["исходный_текст"] = КонтрольныйЗакон,
                // The decisions themselves.
                ["решения"] = контрольныеРешения,
                // Why it is needed.
                ["зачем"] = "показывает, зависит ли ответ плеча от входа вообще",
            },
            // The control of a constant answer.
            ["контроль_постоянного_ответа"] = контрольПостоянного,
            // The control of a constant representation.
            ["контроль_постоянного_представления"] = контрольПостоянногоПредставления,
            // The budget.
            ["бюджет"] = бюджет,
            // The journal of human-readable lines of the course of the experiment.
            ["журнал_опыта"] = Журнал,
        });

        // ── Step 12: the separate states of the execution, the training and the hypothesis ────
        // The execution is finished if there are no errors of the stages.
        string исполнение = Ошибки.Count == 0 ? "COMPLETED" : "PARTIAL";
        // The training is valid if both arms were trained and the tables are non-empty.
        bool обаОбучились = плечоA.Учитель.UniqueBigramCount > 0 && плечоB.Учитель.UniqueBigramCount > 0;
        // We choose the name of the state of the training honestly.
        string обучение_итог = обаОбучились ? "VALID_FOR_NAMED_UNIT" : "INVALID_NO_TRAINING";
        // We do not declare the hypothesis confirmed if not a single decision had a signal.
        int всегоССигналом = решения.FindAll(р => р.Сигнал_есть).Count;
        // The name of the state of the hypothesis.
        string гипотеза = всегоССигналом == 0
            ? "NOT_SUPPORTED_IN_VALID_COMPARISON"
            : "SUPPORTED_FOR_NAMED_METRIC";
        // The return code: zero only at a full execution.
        int кодВозврата = Ошибки.Count == 0 ? 0 : 20;
        // We write the state file.
        ЗапишиJson("status.json", new Dictionary<string, object>
        {
            // The state of the execution.
            ["execution_status"] = исполнение,
            // The stage of the stop if the experiment is not brought to the end.
            ["стадия_остановки"] = Ошибки.Count == 0 ? null : "см. перечень ошибок",
            // The list of errors of the stages.
            ["ошибки"] = Ошибки,
            // The state of the validity of the training.
            ["learning_validity"] = обучение_итог,
            // What exactly was trained.
            ["единица"] = "BigramModelV2 из 12.SemanticCompiler/Prediction/NgramPredictor.cs, по одному отдельному экземпляру на плечо",
            // What proves the training.
            ["обучение"] = string.Format(
                "непустых пар после обучения: плечо A = {0}, плечо B = {1}; словарь модели: A = {2}, B = {3}; нейронных обновлений 0 по устройству механизма",
                плечоA.Учитель.UniqueBigramCount, плечоB.Учитель.UniqueBigramCount,
                плечоA.Учитель.VocabSize, плечоB.Учитель.VocabSize),
            // The state of the hypothesis.
            ["hypothesis_status"] = гипотеза,
            // Why exactly this state of the hypothesis.
            ["почему_такая_гипотеза"] = всегоССигналом == 0
                ? "ни одно из четырёх решений не имело различающего сигнала: пробники обоих законов дали одинаковые события, правильность обоих плеч равна контролю постоянного ответа"
                : "хотя бы одно решение имело различающий сигнал, см. решения_на_панели",
            // The return code of the program.
            ["код_возврата"] = кодВозврата,
        });

        // We print the outcome in human language.
        Скажи("=== Итог ===");
        // The state of the execution.
        Скажи("Исполнение: " + исполнение);
        // The state of the training.
        Скажи("Действительность обучения: " + обучение_итог);
        // The state of the hypothesis.
        Скажи("Состояние гипотезы: " + гипотеза);
        // We return the return code outside, into the launch script.
        return кодВозврата;
    }

    // Takes all fingerprints before the first call of the model.
    private static Dictionary<string, object> СобериОтпечатки()
    {
        // The directory of the host of the experiment itself.
        string хост = НайдиКаталогХоста();
        // The path to the card of the passport.
        string карточка = Path.GetFullPath(Path.Combine(хост, "..", "..", "..",
            "docs", "plans", "replanning-possible-diffs", "experimets", "cards", "P71-perplexity-alphabet.md"));
        // We gather the fingerprints into one record.
        return new Dictionary<string, object>
        {
            // The snapshot of the original design named by the passport.
            ["снимок_паспорта"] = СнимокПаспорта,
            // The fingerprint of the file of the card of the passport.
            ["карточка_паспорта"] = new Dictionary<string, object>
            {
                // The path to the card.
                ["путь"] = карточка,
                // The fingerprint of its bytes.
                ["sha256"] = ОтпечатокФайла(карточка),
            },
            // The fingerprints of the copies of the mechanism.
            ["копии_механизма"] = new[]
            {
                ОтпечатокКопии(хост, Path.Combine("src", "SemanticTokenizerPipeline.cs"),
                    "35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs",
                    "дословная копия; отличий два: строка пространства имён и выключенное падение уровня 3 на уровень 2"),
                ОтпечатокКопии(хост, Path.Combine("src", "ProbeAdapter.cs"),
                    "новый переходник, назначенный паспортом как SHALL_IMPLEMENT",
                    "не копия: обрезание пробника, выделение эталона по виду узла, диагностика обрезания по списку событий"),
                ОтпечатокКопии(хост, "Program.cs",
                    "программа опыта",
                    "не копия: порядок шагов, показания и бюджет"),
            },
            // The fingerprints of the native mechanism that is called by a reference and not copied.
            ["родной_механизм_по_ссылке"] = new[]
            {
                ОтпечатокИсходника(хост, Path.Combine("12.SemanticCompiler", "Prediction", "NgramPredictor.cs"),
                    "учитель BigramModelV2 и утилита NgramUtils — вызываются из продуктового проекта без копирования"),
                ОтпечатокИсходника(хост, Path.Combine("12.SemanticCompiler", "Core", "Core.cs"),
                    "конверт результата SemanticCompiler.OperationResult<T>"),
                ОтпечатокИсходника(хост, Path.Combine("35.ExperimentsV2", "Infrastructure", "SemanticTokenizerPipeline.cs"),
                    "оригинал скопированного разметчика — для сверки копии с источником"),
                ОтпечатокИсходника(хост, Path.Combine("35.ExperimentsV2", "Experiments", "E17LogicalPredicates.cs"),
                    "оригинал опыта E17, откуда механически выделен путь обучения и чтения"),
            },
            // The fingerprints of the data themselves.
            ["данные"] = new Dictionary<string, object>
            {
                // The training sources one by one.
                ["учебные_исходники"] = УчебныеИсходники.Select((текст, номер) => new Dictionary<string, object>
                {
                    // The ordinal number in the training stream.
                    ["порядок"] = номер + 1,
                    // The text itself verbatim.
                    ["текст"] = текст,
                    // The fingerprint of a string.
                    ["sha256"] = ОтпечатокСтроки(текст),
                }).ToArray(),
                // The fingerprint of the glued training stream.
                ["учебный_поток_склеенный_sha256"] = ОтпечатокСтроки(string.Join("\n", УчебныеИсходники)),
                // The first examination law.
                ["экзамен_R_3"] = new Dictionary<string, object>
                {
                    // The text verbatim.
                    ["текст"] = ЭкзаменR3,
                    // The fingerprint of a string.
                    ["sha256"] = ОтпечатокСтроки(ЭкзаменR3),
                },
                // The second examination law.
                ["экзамен_T_3"] = new Dictionary<string, object>
                {
                    // The text verbatim.
                    ["текст"] = ЭкзаменT3,
                    // The fingerprint of a string.
                    ["sha256"] = ОтпечатокСтроки(ЭкзаменT3),
                },
                // The control input.
                ["отрицательный_контроль_C_0"] = new Dictionary<string, object>
                {
                    // The text verbatim.
                    ["текст"] = КонтрольныйЗакон,
                    // The fingerprint of a string.
                    ["sha256"] = ОтпечатокСтроки(КонтрольныйЗакон),
                },
            },
            // The difference of arm A and arm B is the only factor.
            ["различие_плеч"] = new Dictionary<string, object>
            {
                // What changes.
                ["фактор"] = "алфавит событий",
                // By what arm A marks the text.
                ["плечо_A"] = "SemanticTokenizerPipeline.Level2Tokens — слова идентификаторов, собранные в операции-синонимы",
                // By what arm B marks the text.
                ["плечо_B"] = "SemanticTokenizerPipeline.Level3Tokens — двенадцать логических предикатов дерева разбора",
                // What else differs besides the factor.
                ["иных_различий"] = "нет: исходники, порядок, учитель, панель, читатель и правило пробника совпадают",
                // The named change inside the copy.
                ["названное_изменение_копии"] = "в Level3Tokens выключено молчаливое падение уровня 3 на уровень 2 (оригинал: return result.Count >= 4 ? result : Level2Tokens(csharpSource))",
                // Why this change.
                ["зачем_изменение"] = "у экзаменационного пробника событие ровно одно, поэтому оригинал молча отдал бы уровень 2 и плечо B стало бы вторым плечом A без следа в показаниях",
            },
        };
    }

    // Finds the directory of the host of the experiment going up from the directory of the assembly.
    private static string НайдиКаталогХоста()
    {
        // We begin from the directory where the assembled program lies.
        var каталог = new DirectoryInfo(AppContext.BaseDirectory);
        // We go up until we see the project file of the host.
        while (каталог != null && !File.Exists(Path.Combine(каталог.FullName, "Experiment.csproj")))
            каталог = каталог.Parent;
        // If it is found, we return it, otherwise we honestly return the directory of the assembly.
        return каталог != null ? каталог.FullName : AppContext.BaseDirectory;
    }

    // The fingerprint of a copy of the mechanism together with an indication of the source.
    private static Dictionary<string, object> ОтпечатокКопии(string хост, string отн, string источник, string отличия)
    {
        // The full path to the file of the copy.
        string путь = Path.Combine(хост, отн);
        // We assemble the record.
        return new Dictionary<string, object>
        {
            // The path to the file.
            ["файл"] = путь,
            // The fingerprint of the bytes.
            ["sha256"] = ОтпечатокФайла(путь),
            // How many lines are in the file.
            ["строк"] = File.Exists(путь) ? File.ReadAllLines(путь).Length : -1,
            // Where the file is taken from.
            ["источник"] = источник,
            // How it differs from the source.
            ["отличия"] = отличия,
        };
    }

    // The fingerprint of a file of the native mechanism called by a reference.
    private static Dictionary<string, object> ОтпечатокИсходника(string хост, string отн, string роль)
    {
        // The full path: from the host we go up to the root of the repository.
        string путь = Path.GetFullPath(Path.Combine(хост, "..", "..", "..", отн));
        // We assemble the record.
        return new Dictionary<string, object>
        {
            // The path to the file.
            ["файл"] = путь,
            // The fingerprint of the bytes.
            ["sha256"] = ОтпечатокФайла(путь),
            // The role of the file in the experiment.
            ["роль"] = роль,
        };
    }

    // The fingerprint of the bytes of a file; the absence of a file is recorded in words.
    private static string ОтпечатокФайла(string путь)
    {
        // There is no file: we say so, without an invented value.
        if (!File.Exists(путь)) return "ФАЙЛ ОТСУТСТВУЕТ";
        // We compute the fingerprint of the bytes as they are.
        using (var sha = SHA256.Create())
            return Convert.ToHexString(sha.ComputeHash(File.ReadAllBytes(путь))).ToLowerInvariant();
    }

    // The fingerprint of a data string in the UTF-8 encoding.
    private static string ОтпечатокСтроки(string текст)
    {
        // We compute the fingerprint of the bytes of the string.
        using (var sha = SHA256.Create())
            return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(текст))).ToLowerInvariant();
    }

    // Encodes events by the vocabulary; an unknown one gets a separate number.
    private static List<int> КодируйПоСловарю(List<string> события, Dictionary<string, int> словарь, int номерНезнакомого)
    {
        // We put the numbers here.
        var номера = new List<int>(события.Count);
        // We go over the events in their order.
        foreach (var e in события)
            // A known event gets its own number, an unknown one the separate one.
            номера.Add(словарь.TryGetValue(e, out int id) ? id : номерНезнакомого);
        // We return the numbers.
        return номера;
    }

    // Describes an arm for the readings.
    private static Dictionary<string, object> ОпишиПлечо(Arm плечо)
    {
        // We assemble the record of the arm.
        return new Dictionary<string, object>
        {
            // The name of the arm.
            ["плечо"] = плечо.Имя,
            // The description of the alphabet.
            ["алфавит"] = плечо.Алфавит,
            // The training events verbatim.
            ["учебный_поток_события"] = плечо.УчебныеСобытия,
            // The training numbers verbatim.
            ["учебный_поток_номера"] = плечо.УчебныеНомера,
            // The length of the training stream.
            ["учебных_событий"] = плечо.УчебныеСобытия.Count,
            // The vocabulary of events as a whole.
            ["словарь"] = плечо.Словарь,
            // The size of the vocabulary.
            ["размер_словаря"] = плечо.Словарь.Count,
            // A separate number for unknown events.
            ["номер_незнакомого_события"] = плечо.НомерНезнакомого,
            // The examination events verbatim.
            ["экзаменационный_поток_события"] = плечо.ЭкзаменСобытия,
            // The examination numbers verbatim.
            ["экзаменационный_поток_номера"] = плечо.ЭкзаменНомера,
            // The candidate "return" in this alphabet.
            ["кандидат_возврат_события"] = плечо.КандидатВозврат,
            // Whether the candidate "return" is empty.
            ["кандидат_возврат_пуст"] = плечо.КандидатВозврат.Count == 0,
            // The candidate "throw" in this alphabet.
            ["кандидат_бросок_события"] = плечо.КандидатБросок,
            // Whether the candidate "throw" is empty.
            ["кандидат_бросок_пуст"] = плечо.КандидатБросок.Count == 0,
            // How exactly the candidates were encoded.
            ["как_кодировались_кандидаты"] = плечо.Имя == "A"
                ? "тем же разметчиком уровня 2 от слов return и throw — ровно как предписал паспорт; предписанная кодировка не улучшалась"
                : "событиями RETURN и THROW — ровно как предписал паспорт",
        };
    }

    // Describes a probe for the readings.
    private static Dictionary<string, object> ОпишиПробник(TextProbe пробник)
    {
        // We assemble the record of the probe.
        return new Dictionary<string, object>
        {
            // The verbatim text of the probe.
            ["текст"] = пробник.Prefix,
            // The fingerprint of the text of the probe.
            ["sha256"] = ОтпечатокСтроки(пробник.Prefix),
            // Whether the keyword by which the cut was made was found.
            ["ключевое_слово_найдено"] = пробник.KeywordFound,
            // The human name of the keyword.
            ["ключевое_слово"] = пробник.KeywordText,
            // The machine kind of the keyword.
            ["вид_лексемы"] = пробник.KeywordKind,
            // The offset of the cut in characters.
            ["разрез_на_символе"] = пробник.CutAt,
        };
    }

    // Checks the condition of the refutation: whether the answer leaked into the probe of arm A.
    private static Dictionary<string, object> ПроверьУтечку(Arm плечоA, TextProbe пробникR3, TextProbe пробникT3)
    {
        // The events of the probe of the first law in the alphabet of arm A.
        var событияR3 = плечоA.Разметка(пробникR3.Prefix);
        // The events of the probe of the second law in the alphabet of arm A.
        var событияT3 = плечоA.Разметка(пробникT3.Prefix);
        // We gather all events of both probes into one list for the check.
        var все = new List<string>();
        // We add the events of the first probe.
        все.AddRange(событияR3);
        // We add the events of the second probe.
        все.AddRange(событияT3);
        // We look for the words that are marks of a leak among the events.
        bool утечкаВСобытиях = все.Exists(e =>
            e.IndexOf("system", StringComparison.OrdinalIgnoreCase) >= 0 ||
            e.IndexOf("excep", StringComparison.OrdinalIgnoreCase) >= 0);
        // We look for the same marks in the texts of the probes themselves.
        bool утечкаВТексте =
            пробникR3.Prefix.IndexOf("System", StringComparison.OrdinalIgnoreCase) >= 0 ||
            пробникR3.Prefix.IndexOf("Exception", StringComparison.OrdinalIgnoreCase) >= 0 ||
            пробникT3.Prefix.IndexOf("System", StringComparison.OrdinalIgnoreCase) >= 0 ||
            пробникT3.Prefix.IndexOf("Exception", StringComparison.OrdinalIgnoreCase) >= 0;
        // We assemble the record of the check.
        return new Dictionary<string, object>
        {
            // The wording of the condition.
            ["условие"] = "если в записанном пробнике плеча A встретилось «system» или «excep» — утечка состоялась, результат недействителен",
            // The events of the probe of the first law.
            ["события_пробника_R_3_плечо_A"] = событияR3,
            // The events of the probe of the second law.
            ["события_пробника_T_3_плечо_A"] = событияT3,
            // Whether a leak was found in the events.
            ["утечка_в_событиях"] = утечкаВСобытиях,
            // Whether a leak was found in the texts of the probes.
            ["утечка_в_тексте_пробника"] = утечкаВТексте,
            // The outcome of the check in human language.
            ["итог"] = (утечкаВСобытиях || утечкаВТексте)
                ? "УТЕЧКА СОСТОЯЛАСЬ: результат недействителен"
                : "утечки нет: ответ в пробник не просочился, результат по этому условию действителен",
        };
    }

    // Counts the pairs of events over the training stream independently of the table of the model.
    private static Dictionary<string, int> ПосчитайПары(List<int> номера)
    {
        // We put the counters here; the key is a pair of numbers.
        var счётчики = new Dictionary<string, int>();
        // We go over all neighbouring pairs of the stream.
        for (int i = 0; i + 1 < номера.Count; i++)
        {
            // The key of the pair "previous→next".
            string ключ = номера[i] + "→" + номера[i + 1];
            // We increase the counter of this pair.
            счётчики[ключ] = счётчики.TryGetValue(ключ, out int c) ? c + 1 : 1;
        }
        // We return the counters.
        return счётчики;
    }

    // Translates the counters of pairs from numbers into human names of events.
    private static List<string> ОпишиСчётчики(Dictionary<string, int> счётчики, Dictionary<string, int> словарь)
    {
        // The reverse mapping: number → name of the event.
        var имена = new Dictionary<int, string>();
        // We fill the reverse mapping.
        foreach (var пара in словарь) имена[пара.Value] = пара.Key;
        // We assemble the human lines.
        var строки = new List<string>();
        // We go over the counters.
        foreach (var пара in счётчики)
        {
            // We take the key apart back into two numbers.
            var части = пара.Key.Split('→');
            // The name of the previous event.
            string откуда = имена.TryGetValue(int.Parse(части[0]), out string a) ? a : "незнакомое";
            // The name of the next event.
            string куда = имена.TryGetValue(int.Parse(части[1]), out string b) ? b : "незнакомое";
            // The human line of a counter.
            строки.Add(string.Format("{0} → {1} = {2}", откуда, куда, пара.Value));
        }
        // We return the lines.
        return строки;
    }

    // One finite measurement of the perplexity on the named stream.
    private static Dictionary<string, object> Измерь(Arm плечо, string имяПотока, List<string> события, List<int> номера)
    {
        // A stopwatch for the measurement itself.
        var часы = Stopwatch.StartNew();
        // The call of the measurement on the trained model.
        var итог = плечо.Учитель.Evaluate(номера);
        // We stop the stopwatch.
        часы.Stop();
        // If the measurement did not succeed, we record a refusal and not a zero.
        if (!итог.IsSuccess)
        {
            // We record a named refusal.
            return new Dictionary<string, object>
            {
                // The name of the arm.
                ["плечо"] = плечо.Имя,
                // Which stream was measured.
                ["поток"] = имяПотока,
                // The length of the stream.
                ["событий_в_потоке"] = события.Count,
                // The measurement did not succeed.
                ["измерение_удалось"] = false,
                // The name of the refusal.
                ["код_отказа"] = итог.ErrorCode,
                // The text of the refusal.
                ["текст_отказа"] = итог.ErrorMessage,
                // The perplexity is not measured.
                ["затруднение"] = "не измерено",
                // The time of the measurement.
                ["время_мс"] = Math.Round(часы.Elapsed.TotalMilliseconds, 3),
            };
        }
        // We take a successful outcome apart into its components.
        var значения = итог.Value;
        // We record the measurement.
        return new Dictionary<string, object>
        {
            // The name of the arm.
            ["плечо"] = плечо.Имя,
            // Which stream was measured.
            ["поток"] = имяПотока,
            // The length of the stream.
            ["событий_в_потоке"] = события.Count,
            // The measurement succeeded.
            ["измерение_удалось"] = true,
            // The perplexity itself in the own units of this alphabet.
            ["затруднение"] = Math.Round(значения.perplexity, 6),
            // The mean negative binary logarithm is the same in other units.
            ["средний_логарифм_основание_2"] = Math.Round(Math.Log2(значения.perplexity), 6),
            // The share of right predictions of the next event inside the stream.
            ["верных_предсказаний_доля"] = Math.Round(значения.top1, 6),
            // How many non-empty pairs the model saw.
            ["непустых_пар"] = значения.uniqueKeys,
            // The mean number of observations per non-empty pair.
            ["наблюдений_на_пару"] = Math.Round(значения.avgObs, 6),
            // The time of the measurement.
            ["время_мс"] = Math.Round(часы.Elapsed.TotalMilliseconds, 3),
            // A direct warning about the units.
            ["единицы"] = "собственные единицы этого алфавита; с другим алфавитом по процентам не сравнивается",
        };
    }

    // The common reader of the law of the next event: it compares two candidates.
    private static DecisionRecord Реши(Arm плечо, string имяЗакона, TextProbe пробник, string эталон)
    {
        // The events of the probe in the alphabet of this arm.
        var события = плечо.Разметка(пробник.Prefix);
        // The numbers of the events of the probe by the vocabulary of the arm.
        var номера = КодируйПоСловарю(события, плечо.Словарь, плечо.НомерНезнакомого);
        // The numbers of the candidate "return".
        var номераВозврат = КодируйПоСловарю(плечо.КандидатВозврат, плечо.Словарь, плечо.НомерНезнакомого);
        // The numbers of the candidate "throw".
        var номераБросок = КодируйПоСловарю(плечо.КандидатБросок, плечо.Словарь, плечо.НомерНезнакомого);
        // Here we gather the step-by-step probabilities for the readings.
        var шаги = new List<string>();
        // The score of the candidate "return".
        var счётВозврат = Посчитай(плечо, номера, номераВозврат, плечо.КандидатВозврат, "возврат", шаги);
        // The score of the candidate "throw".
        var счётБросок = Посчитай(плечо, номера, номераБросок, плечо.КандидатБросок, "бросок", шаги);
        // There is a signal only if the scores differ and at least one summand really entered.
        bool сигнал = счётВозврат.Счёт != счётБросок.Счёт && (счётВозврат.Слагаемых > 0 || счётБросок.Слагаемых > 0);
        // We choose the answer: by the score or by the tie rule in favour of a return.
        string ответ = сигнал ? (счётВозврат.Счёт >= счётБросок.Счёт ? "RETURN" : "THROW") : "RETURN";
        // We record how exactly the answer was received.
        string какВыбран = сигнал
            ? "по счёту: условная вероятность кандидатов различается"
            : "правилом ничьей в пользу RETURN: различающего сигнала нет";
        // We assemble the record of the decision.
        var запись = new DecisionRecord
        {
            // The name of the law.
            Закон = имяЗакона,
            // The name of the arm.
            Плечо = плечо.Имя,
            // The verbatim text of the probe.
            Пробник_текст = пробник.Prefix,
            // What the text of the probe is bounded by.
            Пробник_разрез = пробник.KeywordFound
                ? string.Format("по лексеме «{0}» ({1}) на символе {2}", пробник.KeywordText, пробник.KeywordKind, пробник.CutAt)
                : "ключевое слово не найдено, взят весь текст",
            // The verbatim events of the probe.
            Пробник_события = события,
            // How many events are in the probe.
            Событий_в_пробнике = события.Count,
            // How many of them are known predicates.
            Из_них_известных_предикатов = события.FindAll(SemanticTokenizerPipeline.IsKnownPredicate).Count,
            // The mark that the fall of level 3 to level 2 is switched off.
            Падение_уровня3_выключено = !SemanticTokenizerPipeline.Level3FallbackToLevel2Enabled,
            // The last event of the probe or a direct indication of emptiness.
            Обусловливающее_событие = события.Count > 0 ? события[события.Count - 1] : "контекст пуст",
            // The events of the candidate "return".
            Кандидат_возврат_события = плечо.КандидатВозврат,
            // The events of the candidate "throw".
            Кандидат_бросок_события = плечо.КандидатБросок,
            // The score of the candidate "return".
            Счёт_возврат = счётВозврат.Счёт,
            // The score of the candidate "throw".
            Счёт_бросок = счётБросок.Счёт,
            // The summands in the score of "return".
            Слагаемых_возврат = счётВозврат.Слагаемых,
            // The summands in the score of "throw".
            Слагаемых_бросок = счётБросок.Слагаемых,
            // The step-by-step probabilities.
            Вероятности_по_шагам = шаги,
            // Whether there is a distinguishing signal.
            Сигнал_есть = сигнал,
            // How the answer is chosen.
            Как_выбран_ответ = какВыбран,
            // The answer itself.
            Ответ = ответ,
            // The reference, obtained separately.
            Эталон = эталон,
            // Whether the answer matched the reference.
            Верно = ответ == эталон,
        };
        // We print the decision in human language.
        Скажи(string.Format(
            "Плечо {0}, закон {1}: события пробника [{2}], предикатов {3}, ответ {4} ({5}), эталон {6} — {7}.",
            плечо.Имя, имяЗакона, string.Join(", ", события), запись.Из_них_известных_предикатов,
            ответ, сигнал ? "есть сигнал" : "сигнала нет", эталон, запись.Верно ? "верно" : "неверно"));
        // We return the record of the decision.
        return запись;
    }

    // The score of one candidate: the sum of the conditional logarithms of all its events.
    private static (double Счёт, int Слагаемых) Посчитай(
        Arm плечо, List<int> контекст, List<int> кандидатНомера, List<string> кандидатСобытия, string имяКандидата, List<string> шаги)
    {
        // Whether the context of the probe is empty.
        bool контекстПуст = контекст.Count == 0;
        // Whether the candidate itself is empty.
        bool кандидатПуст = кандидатНомера.Count == 0;
        // An empty candidate gives a zero sum over zero summands, and this is recorded honestly.
        if (кандидатПуст)
        {
            // We record the reason why there is no score.
            шаги.Add(string.Format("кандидат «{0}»: предписанная кодировка дала пустую последовательность событий, слагаемых нет, счёт 0", имяКандидата));
            // We return a zero sum and zero summands.
            return (0.0, 0);
        }
        // The sum of the logarithms.
        double сумма = 0.0;
        // The number of summands that really entered the sum.
        int слагаемых = 0;
        // The conditioning event: the last event of the context if there is one.
        int предыдущий = контекстПуст ? -1 : контекст[контекст.Count - 1];
        // We go over the events of the candidate in order.
        for (int i = 0; i < кандидатНомера.Count; i++)
        {
            // The first event with an empty context has nothing to be conditioned by.
            if (i == 0 && контекстПуст)
            {
                // We record this directly, without a substitution of the value.
                шаги.Add(string.Format("кандидат «{0}», шаг 1: контекст пуст, обусловить первое событие нечем, слагаемое не берётся", имяКандидата));
                // The next step will be conditioned by this event.
                предыдущий = кандидатНомера[0];
                // We pass to the next event of the candidate.
                continue;
            }
            // We ask the trained model for the conditional probability of the transition.
            double вероятность = плечо.Учитель.Probability(предыдущий, кандидатНомера[i]);
            // We add the natural logarithm of the probability.
            сумма += Math.Log(вероятность);
            // We count the summand.
            слагаемых++;
            // We record the step in human language.
            шаги.Add(string.Format("кандидат «{0}», шаг {1}: P({2} → {3}) = {4}",
                имяКандидата, i + 1, ИмяСобытия(плечо, предыдущий), кандидатСобытия[i], Math.Round(вероятность, 10)));
            // The next step is conditioned by the current event.
            предыдущий = кандидатНомера[i];
        }
        // We return the sum and the number of summands.
        return (сумма, слагаемых);
    }

    // Translates the number of an event into a human name.
    private static string ИмяСобытия(Arm плечо, int номер)
    {
        // A negative number means the absence of a context.
        if (номер < 0) return "контекст пуст";
        // We look for the name in the vocabulary of the arm.
        foreach (var пара in плечо.Словарь)
            if (пара.Value == номер) return пара.Key;
        // A number outside the vocabulary means an unknown event.
        return "незнакомое событие";
    }

    // Prints a line and saves it into the journal of the experiment.
    private static void Скажи(string строка)
    {
        // We print into the output stream, it will get into the file of the run.
        Console.WriteLine(строка);
        // We save into the journal, it will get into the readings.
        Журнал.Add(строка);
    }

    // Writes the readings into a file in a readable form and without replacing the Russian letters.
    private static void ЗапишиJson(string имя, object данные)
    {
        // The settings of writing: indentation and a direct record of the Russian letters.
        var настройки = new JsonSerializerOptions
        {
            // Indentation, so that a human can read the file.
            WriteIndented = true,
            // A direct record of the Russian letters instead of hexadecimal substitutions.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            // THE CORRECTION OF A DEFECT OF THE RECORD, made AFTER the run of 31.10.2026.
            // The standard .NET serializer by default writes properties and
            // ignores fields (JsonSerializerOptions.IncludeFields = false),
            // so the record of the decision DecisionRecord, declared through public
            // fields, was saved as an empty object {}. It was checked by a direct experiment:
            // an object through fields with the default settings gives {}, the same
            // object through properties gives a full record, and with IncludeFields = true
            // the fields are written. This run went WITHOUT this line; its
            // readings were restored by the script Rebuild-Readings.ps1 from the raw
            // evidence already written, the training was not repeated.
            IncludeFields = true,
        };
        // We write the file into the directory of the readings.
        File.WriteAllText(Path.Combine(R, имя), JsonSerializer.Serialize(данные, настройки), new UTF8Encoding(false));
        // We report that the file is written.
        Console.WriteLine("[записано] " + Path.Combine(R, имя));
    }
}
