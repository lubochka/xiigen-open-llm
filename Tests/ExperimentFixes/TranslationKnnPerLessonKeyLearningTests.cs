// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;
// The common evidence sink of the experiments lives in a neighbouring namespace of this same directory.
using LlmFromScratch.Tests.ExperimentFixes;

// A QUALIFICATION of row 64 of the transfer queue, work identifier FIX-P60,
// the card docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 111-post-p55-transfer-plan-2026-11-01.md, section "111-P60: one AddPair for
// each different key of one lesson".
//
// WHAT THESE CHECKS ARE AND WHAT THEY DO NOT DO. The product code is NOT changed here.
// The registry requires an order: first to qualify the preservation of the mandatory
// word "пожалуйста" ("please") and the boundary of a lesson on the available data, and only then
// to consider a change. So the second arm (the removal of identical addresses)
// is assembled right here, at the level of the neighbour memory store and not in the product.
//
// WHAT IS BROKEN, IN HUMAN TERMS. Recording one lesson calls the write into the memory three
// times: under the canonical key of the lesson, under the prefix one and under the structural one. When
// two of these three addresses match, one and the same lesson takes two places in one
// bucket. When the five nearest neighbours are given out, two places out of five
// are eaten by the duplicate, and a late lesson becomes unreachable.
//
// WHAT IS FIXED HERE AS OBSERVED AND NOT AS PRESCRIBED. The numbers of the experiment
// (12 entries against 8) were measured BEFORE the first key began to be canonicalised
// by the commit "The single key of a translation lesson". So the actual number of different
// keys of ONE lesson is counted anew here, the real keys are written into the
// evidence, and if the sum of these numbers over the panel diverges from the expectation
// of the card, this is marked with the word FIXTURE_DRIFT and not declared
// reproduced.
//
// A DISTINCTION THAT MUST NOT BE LOST: "different addresses" and "entries" are two
// different quantities. The card's expectation "twelve into eight" is about the number of
// ENTRIES: eight comes out as the sum of m over the four lessons, where m is the number
// of different addresses of ONE lesson. The different addresses themselves over the whole panel
// are fewer, because the lessons of the panel land at the same addresses. Calling
// the sum of m "the number of different addresses" is a false label, and it is forbidden here.
// The class fixture below gives this test an early claim of the attempt: the harness creates it BEFORE
// the constructor of the test class and before any training lesson, and releases it ONCE after
// the last test of the class.
public sealed class TranslationKnnPerLessonKeyLearningTests
    : IClassFixture<TranslationKnnPerLessonKeyLearningTests.AttemptScopeFixture>
{
    // The topic of the lesson: as in the panel of the card.
    private const string Topic = "general";

    // The source language: English.
    private const string SourceLang = "en";

    // The identifier of the source of the lessons of this qualification.
    private const string SourceId = "fix-p60-qualification-v1";

    // The direction: from English to Russian, as in the panel of the card.
    private static readonly TranslationDirection Direction = TranslationDirection.EN_RU;

    // The polar row of the panel: a fifth request that not one lesson teaches whole.
    private const string PolarSource = "please check yellow file";

    // The strict reference of the fifth row, assigned by the card verbatim.
    private const string PolarStrictGold = "пожалуйста, проверь жёлтый файл";

    // The mandatory word whose preservation the registry requires to be qualified.
    private const string MandatoryWord = "пожалуйста";

    // THE TWO LITERAL ADDRESSES of a panel lesson. They are written out here as strings INDEPENDENTLY of the
    // product: taken by an observation (the evidence observed-addresses.md, all four lessons
    // of the panel gave m=2), and in the expectations they are not computed by the same key builder that is
    // being checked. The comparison of the literals with the real addresses goes at the very beginning of the test,
    // so a drift of the fixture turns red at once and does not hide in the final number.
    //
    // The first literal is the address at which the lesson key and the prefix of a panel lesson MATCH.
    // It is precisely this match that puts one pair into one cell twice.
    private const string PanelCollidedAddress = "SVO";

    // The second literal is the third address of the same lesson, the form of the phrase; it differs from the first two.
    private const string PanelStructureAddress = "SVO|NOUN|NOUN|NOUN";

    // The source of a separate check, for which ALL THREE addresses are different: the full address is assigned
    // to it by hand, as the card orders, while the prefix and the form of the phrase are native.
    private const string ThreeDistinctSource = "open file";

    // The learned translation of this source.
    private const string ThreeDistinctTarget = "открой файл";

    // The full address of the lesson assigned by hand: there is no provenance segment in it, so
    // canonicalisation returns it unchanged, and it reaches the record as it is.
    private const string ManualFullAddress = "P60-NONALIAS";

    // THE HISTORICAL NUMBER OF ENTRIES of the panel before the change: three entries per lesson, because the lesson
    // key, the prefix and the form of the phrase were written separately and were not compared with each other.
    private const int HistoricalPanelEntriesBeforeFix = 12;

    // THE NUMBER OF ENTRIES of the panel after the change: one entry for each different address, that
    // is, m=2 per lesson. This is the "twelve into eight" accepted by the owner.
    private const int PanelEntriesAfterFix = 8;

    // The four lessons of the panel: the colour changes, the construction of the sentence is one.
    private static readonly (string Source, string Target)[] Panel =
    {
        ("check red file", "проверь красный файл"),
        ("check blue file", "проверь синий файл"),
        ("check green file", "проверь зелёный файл"),
        ("check yellow file", "проверь жёлтый файл")
    };

    // The serialization settings for preparing the texts of the lessons.
    private static readonly JsonSerializerOptions UnitJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // The repository root is looked for by the project rules file, upwards from the build directory.
    private static string RepositoryRoot()
    {
        // The search starts from the directory from which the test assembly is launched.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        // Climbing up to the directory where the agent rules file lies.
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        // Without the repository root there is nowhere to write the evidence.
        Assert.NotNull(directory);

        // The full path of the root is returned to the calling side.
        return directory!.FullName;
    }

    // The evidence directory of this work.
    private static string AttemptDirectory() => Path.Combine(
        RepositoryRoot(), "artifacts", "fbe", "FIX-P60", "attempt-0001");

    // Where this run is permitted to write: the common evidence sink decides.
    //
    // Why a lazy field is replaced with a class fixture. This test has real training lessons,
    // so a late claim meant paying for the training before the refusal becomes known. The class
    // fixture is created before the test constructor, so the claim of the address became the first action of
    // the attempt, and the completion of the attempt is set exactly once.
    public sealed class AttemptScopeFixture : ExperimentAttemptScope
    {
        /// <summary>Claims the attempt of this test and puts it into the class field.</summary>
        public AttemptScopeFixture()
            : base(RepositoryRoot(), AttemptDirectory(), nameof(TranslationKnnPerLessonKeyLearningTests))
            // The class field is filled only after a successful claim: otherwise the scope does not exist.
            => AttemptScope = this;
    }

    /// <summary>The claimed attempt of this class: the fixture sets it before the first test.</summary>
    private static AttemptScopeFixture? AttemptScope;

    /// <summary>The evidence sink of this class's claimed attempt.</summary>
    private static ExperimentEvidenceSink Evidence =>
        (AttemptScope ?? throw new InvalidOperationException(
            "Область попытки не захвачена: фикстура класса " +
            nameof(TranslationKnnPerLessonKeyLearningTests) + " не была создана.")).Evidence;

    // The evidence is written in a form fit for the repository: without a byte order
    // mark, a line break of one character, without spaces at the ends of lines.
    private static void WriteEvidence(string relativePath, string text)
    {
        // The normalisation is left here: the sink writes the bytes as they are.
        var normalized = string.Join("\n",
            text.Replace("\r\n", "\n").Split('\n').Select(line => line.TrimEnd()));

        // The write is performed by the sink, which also chose the permitted directory.
        Evidence.WriteTextExactly(relativePath, normalized);
    }

    // The three addresses under which the product record of a lesson puts one and the same lesson.
    // The first key is taken CANONICALISED, exactly as the live code does it
    // after the transfer "The single key of a translation lesson". Taking it raw, as it is written
    // in the card of 1 November, would mean rolling back that accepted transfer.
    private static string[] ThreeAddressesOf(string source)
    {
        // The parsing of the source by the real tokenizer of the subject domain.
        var tokens = new TranslationSemanticTokenizer().Tokenize(source, SourceLang);

        // The same three addresses and in the same order as in the product record method.
        return new[]
        {
            TranslationSemanticKey.Canonicalize(tokens.Signature),
            tokens.PrefixSignature,
            tokens.StructureSignature
        };
    }

    [Fact]
    public void ObservedDistinctAddressCountPerLessonIsRecordedNotAssumed()
    {
        // An accumulator of human-readable lines of the evidence.
        var lines = new List<string>
        {
            "# Фактические адреса одного урока после канонизации ключа",
            "",
            "Строка очереди переносов 64, идентификатор работы FIX-P60.",
            "Первый адрес берётся канонизированным, как в живом коде.",
            ""
        };

        // The sum of m over the lessons: this is the number of ENTRIES after the removal of identical addresses
        // inside a lesson and NOT the number of different addresses of the panel.
        var entriesAfterPerLessonDedup = 0;

        // The different addresses of the panel themselves: their number shows that the lessons share the cells
        // of the nearest-neighbour memory and do not stand each in its own.
        var panelDistinctAddresses = new HashSet<string>(StringComparer.Ordinal);

        // Each lesson of the panel is examined separately.
        foreach (var (source, target) in Panel)
        {
            // The three addresses of this lesson in the product order.
            var addresses = ThreeAddressesOf(source);

            // The number of different addresses is the m from the card.
            var distinct = addresses.Distinct(StringComparer.Ordinal).Count();

            // The card bounds m by one from below and by three from above.
            Assert.InRange(distinct, 1, 3);

            // The sum is added to: each different address of the lesson will give one entry.
            entriesAfterPerLessonDedup += distinct;

            // The addresses of this lesson are put into the common set of the panel's addresses.
            foreach (var address in addresses)
                panelDistinctAddresses.Add(address);

            // The real addresses are written into the evidence verbatim.
            lines.Add($"## урок «{source}» -> «{target}»");
            lines.Add($"- различных адресов (m): {distinct}");
            lines.Add($"- канонический ключ урока: {addresses[0]}");
            lines.Add($"- префиксный адрес: {addresses[1]}");
            lines.Add($"- структурный адрес: {addresses[2]}");
            lines.Add("");
        }

        // The card's expectation: two different addresses per lesson, that is, eight
        // ENTRIES after the removal of identical addresses inside a lesson.
        var cardExpectation = Panel.Length * 2;

        // The summary names the two different quantities SEPARATELY. The former record added up m
        // over the lessons and called the sum "different addresses": this contradicted
        // the addresses printed above, where all the lessons match.
        lines.Add($"Итог, величина первая: различных адресов по всей панели — {panelDistinctAddresses.Count}.");
        lines.Add($"Все {Panel.Length} урока панели попадают в одни и те же адреса: "
            + string.Join(", ", panelDistinctAddresses.OrderBy(address => address, StringComparer.Ordinal))
            + ".");
        lines.Add("");

        // The second quantity: the sum of m, that is, the number of entries after the duplicates are removed.
        lines.Add($"Итог, величина вторая: сумма m по {Panel.Length} урокам — {entriesAfterPerLessonDedup}. "
            + "Это число ЗАПИСЕЙ после снятия одинаковых адресов внутри урока, "
            + "а не число различных адресов.");
        lines.Add("");

        // A divergence from the card's expectation is marked with a word and not passed over in silence.
        lines.Add(entriesAfterPerLessonDedup == cardExpectation
            ? "Ожидание карточки «двенадцать в восемь» задано через m=2 на урок, то есть "
              + $"{cardExpectation} записей, и по записям оно воспроизводится. "
              + "К числу различных адресов это ожидание не относится."
            : "FIXTURE_DRIFT: записей после снятия одинаковых адресов внутри урока "
              + $"{entriesAfterPerLessonDedup}, ожидание карточки {cardExpectation} записей. "
              + "Числа опыта 12 против 8 измерены до канонизации первого ключа и воспроизведёнными не объявляются.");
        lines.Add("");

        // An explanation of the mechanism: without it the change of reachability looks inexplicable.
        lines.Add("Почему это меняет достижимость позднего урока. Адреса совпадают не только");
        lines.Add("внутри урока, но и между уроками: вся панель лежит в "
            + $"{panelDistinctAddresses.Count} ячейках памяти ближайших соседей.");
        lines.Add("Значит уроки не стоят каждый в своей ячейке, а конкурируют за одни и те же");
        lines.Add("места в выдаче ближайших соседей. Пока один урок занимает в общей ячейке два");
        lines.Add("места вместо одного, мест на все уроки не хватает, и поздний урок в выдачу не");
        lines.Add("попадает. Снятие одинаковых адресов внутри урока освобождает эти места —");
        lines.Add("именно поэтому поздний урок становится достижимым.");
        lines.Add("");

        // The evidence is written down before the end of the check.
        WriteEvidence("observed-addresses.md", string.Join("\n", lines));
    }

    [Fact]
    public void ProductWritesOnePairPerDistinctAddressWhenTwoAddressesCollide()
    {
        // The nearest-neighbour memory store of this test.
        var store = new TranslationKnnStore();

        // The ordinary caller of the lesson record is the product executor unit.
        var unit = new ExecutorUnit(Direction, store);

        // The first lesson of the panel: its lesson key and its prefix are one and the same string.
        var (source, target) = Panel[0];

        // The real addresses of this lesson are taken before the training.
        var addresses = ThreeAddressesOf(source);

        // THE COMPARISON OF THE INDEPENDENT EXPECTATION with the real addresses: the first two must match
        // each other and the literal written out, the third must differ. If the fixture moves away,
        // it is this comparison that turns red and not the final number of entries.
        Assert.Equal(PanelCollidedAddress, addresses[0]);
        Assert.Equal(PanelCollidedAddress, addresses[1]);
        Assert.Equal(PanelStructureAddress, addresses[2]);

        // The lesson is submitted to the product record method exactly once.
        unit.TrainOnExample(BuildExample(source, target, "collide"));

        // The state is read by the product export: the live structures of the process are not touched.
        var entries = store.ExportCheckpoint().Entries;

        // How many times this pair lies under the MATCHED address.
        var rowsUnderCollidedAddress = entries.Count(entry =>
            string.Equals(entry.Signature, PanelCollidedAddress, StringComparison.Ordinal) &&
            string.Equals(entry.Source, source, StringComparison.Ordinal) &&
            string.Equals(entry.Target, target, StringComparison.Ordinal));

        // THE MAIN EXPECTATION OF THIS WORK: with matching addresses there is ONE pair in the set.
        // Before the change TWO entries lay under this address: the lesson key and the prefix were written
        // by separate calls and were not compared with each other.
        Assert.Equal(1, rowsUnderCollidedAddress);

        // How many times the same pair lies under the DIFFERING address of the form of the phrase.
        var rowsUnderStructureAddress = entries.Count(entry =>
            string.Equals(entry.Signature, PanelStructureAddress, StringComparison.Ordinal) &&
            string.Equals(entry.Source, source, StringComparison.Ordinal) &&
            string.Equals(entry.Target, target, StringComparison.Ordinal));

        // The differing address must receive its entry: the removal of a repeat has no right
        // to turn into "write only the first address".
        Assert.Equal(1, rowsUnderStructureAddress);

        // One lesson has in total one entry for each of the two different addresses.
        var totalRows = entries.Count;

        // No more (a return to the repeat) and no fewer (a suppressed entry).
        Assert.Equal(2, totalRows);
    }

    [Fact]
    public void PanelOfFourLessonsWritesTheOwnerAcceptedEightEntriesInsteadOfTwelve()
    {
        // The neighbour memory store for the panel of four lessons.
        var store = new TranslationKnnStore();

        // The ordinary caller of the lesson record.
        var unit = new ExecutorUnit(Direction, store);

        // All four lessons of the panel are submitted to the product record method once each.
        foreach (var (source, target) in Panel)
            unit.TrainOnExample(BuildExample(source, target, "panel"));

        // The actual number of entries after the change.
        var observedRows = store.Count;

        // THE EXPECTATION IS WRITTEN OUT AS A LITERAL: eight entries, that is, two per lesson. The number was accepted
        // by the project owner on 22 November 2026 as a fact and is NOT measured again here for the sake of agreement:
        // the test only checks that the live code gives it.
        Assert.Equal(PanelEntriesAfterFix, observedRows);

        // The same quantity before the change is a literal too, a historical record of the card.
        // The saving is exactly "three minus the number of different addresses" for each lesson.
        var savedRows = HistoricalPanelEntriesBeforeFix - observedRows;

        // For this panel m=2 for each of the four lessons, so the saving is four entries.
        Assert.Equal(4, savedRows);
    }

    [Fact]
    public void ProductArmNowMatchesTheOnePairPerDistinctAddressArmEntryForEntry()
    {
        // The product arm: now one entry for each different address of a lesson.
        var productStore = new TranslationKnnStore();

        // The product unit is trained without a single edit of the product.
        var productUnit = new ExecutorUnit(Direction, productStore);

        // The reference arm is assembled right here, at the level of the store: one lesson
        // once for each DIFFERENT address. This is an independent manual assembly of the same rule.
        var dedupStore = new TranslationKnnStore();

        // The saving of the product arm against the FORMER three entries per lesson.
        var expectedSaving = 0;

        // Both arms receive one and the same lessons in one order.
        foreach (var (source, target) in Panel)
        {
            // The product arm is trained by the product method.
            productUnit.TrainOnExample(BuildExample(source, target, "panel"));

            // The three addresses of this lesson in the product order.
            var addresses = ThreeAddressesOf(source);

            // The different addresses with the first order preserved, as the card requires.
            var distinctAddresses = addresses.Distinct(StringComparer.Ordinal).ToList();

            // The reference arm puts a lesson once for each different address.
            foreach (var address in distinctAddresses)
                dedupStore.AddPair(address, source, target);

            // The saving of this lesson: the former three calls against the number of different addresses.
            expectedSaving += addresses.Length - distinctAddresses.Count;
        }

        // The entries of both arms are read by the product export and compared line by line.
        var productRows = productStore.ExportCheckpoint().Entries;

        // The same entries of the reference arm.
        var referenceRows = dedupStore.ExportCheckpoint().Entries;

        // THE MAIN EXPECTATION: after the change the product arm MATCHES the reference one not only
        // in the number of entries but in the entries themselves, the address, the source and the translation, in one order.
        // Formerly a DIFFERENCE was expected here: the product wrote three entries per lesson, the reference two.
        Assert.Equal(
            referenceRows.Select(row => $"{row.Signature}\u0000{row.Source}\u0000{row.Target}").ToList(),
            productRows.Select(row => $"{row.Signature}\u0000{row.Source}\u0000{row.Target}").ToList());

        // The saving of the product arm is counted from the FORMER behaviour: three entries per lesson.
        var observedSaving = Panel.Length * 3 - productStore.Count;

        // It must match the sum "three minus m" and nothing else.
        Assert.Equal(expectedSaving, observedSaving);

        // The evidence with both numbers is written as human-readable text.
        WriteEvidence("entries-both-arms.md", string.Join("\n", new[]
        {
            "# Число записей памяти соседей: продуктовое плечо против эталонного снятия адресов",
            "",
            "Строка очереди переносов 64, идентификатор работы FIX-P60 (он же FIX-DUP).",
            "Продукт ИЗМЕНЁН: запись урока сама оставляет только различные адреса,",
            "а эталонное плечо собрано вручную на уровне хранилища внутри проверки.",
            "",
            $"- записей в продуктовом плече: {productStore.Count}",
            $"- записей в эталонном плече: {dedupStore.Count}",
            $"- прежнее поведение, записей: {Panel.Length * 3}",
            $"- экономия записей против прежнего поведения: {observedSaving}",
            $"- уроков в панели: {Panel.Length}",
            "",
            "Записи обоих плеч совпали построчно: адрес, источник и перевод в одном порядке.",
            "Экономия равна сумме «три минус число различных адресов» по каждому уроку.",
            ""
        }));
    }

    [Fact]
    public void MandatoryPleaseIsNotTaughtByAnyPanelLessonSoTheRegistryGateCannotPass()
    {
        // The mandatory word is looked for in all the learned answers of the panel.
        var targetsTeachingTheWord = Panel
            .Where(lesson => lesson.Target.Contains(MandatoryWord, StringComparison.Ordinal))
            .ToList();

        // The observation that is the answer to the registry's gate: the word is not in a single
        // learned answer, so no arrangement of the addresses will bring it back.
        Assert.Empty(targetsTeachingTheWord);

        // The strict reference of the fifth row does not equal a single learned answer.
        Assert.DoesNotContain(PolarStrictGold, Panel.Select(lesson => lesson.Target));

        // The product arm is trained in order to show the reachability at the level of the memory.
        var store = new TranslationKnnStore();

        // The executor unit is trained by the product method of recording a lesson.
        var unit = new ExecutorUnit(Direction, store);

        // All four lessons of the panel are recorded into the memory.
        foreach (var (source, target) in Panel)
            unit.TrainOnExample(BuildExample(source, target, "panel"));

        // The prefix address of the polar row: its surroundings are read by it.
        var polarPrefix = new TranslationSemanticTokenizer().Tokenize(PolarSource, SourceLang).PrefixSignature;

        // The five nearest neighbours of the polar row in the product arm.
        var productNeighbours = store.FindNearest(polarPrefix, 5);

        // The manual reference arm: the same set without identical addresses. After the product is changed
        // it matches the product one, and this match is useful here: it shows that
        // the reachability of a late lesson is given precisely by the removal of addresses and not by something else.
        var dedupStore = new TranslationKnnStore();

        // A lesson is put once for each different address.
        foreach (var (source, target) in Panel)
            foreach (var address in ThreeAddressesOf(source).Distinct(StringComparer.Ordinal))
                dedupStore.AddPair(address, source, target);

        // The five nearest neighbours of the polar row in the second arm.
        var dedupNeighbours = dedupStore.FindNearest(polarPrefix, 5);

        // How many DIFFERENT lessons got into the output of each arm. This is
        // the restoring side of the change, and it must be measured and not derived from
        // the order of insertion: duplicates eat the places, so a late lesson does not get
        // into the output until the identical addresses are removed.
        var productDistinctLessons = productNeighbours.Select(pair => pair.Source).Distinct(StringComparer.Ordinal).Count();

        // The same number for the arm with the identical addresses removed.
        var dedupDistinctLessons = dedupNeighbours.Select(pair => pair.Source).Distinct(StringComparer.Ordinal).Count();

        // Whether the late fourth lesson of the panel is reachable in each arm: this is measured
        // by a direct search for its source among the neighbours given out.
        var lateLessonSource = Panel[^1].Source;

        // The reachability of the late lesson in the product arm.
        var lateReachableInProduct = productNeighbours.Any(pair => string.Equals(pair.Source, lateLessonSource, StringComparison.Ordinal));

        // The reachability of the late lesson with the identical addresses removed.
        var lateReachableInDedup = dedupNeighbours.Any(pair => string.Equals(pair.Source, lateLessonSource, StringComparison.Ordinal));

        // THE NAMED DEGRADATION, fixed by an observation and not hidden.
        // The removal of a duplicate frees places in the output and makes the late lesson
        // reachable. But the mandatory word "пожалуйста" ("please") is not contained in a single
        // lesson of the panel, so the strict reference of the fifth row is unreachable IN PRINCIPLE:
        // the card calls an answer without this word a false acceptance and not an answer
        // to the new row. The registry's gate "first prove the preservation of the
        // mandatory please" does not pass on this data, and the reason lies in the
        // composition of the panel and not in the removal of identical addresses.
        WriteEvidence("mandatory-word-gate.md", string.Join("\n", new[]
        {
            "# Гейт реестра: сохраняется ли обязательное слово «пожалуйста»",
            "",
            "Строка очереди переносов 64, идентификатор работы FIX-P60.",
            "",
            $"- полярная строка: {PolarSource}",
            $"- строгий эталон карточки: {PolarStrictGold}",
            $"- уроков панели, учащих слово «{MandatoryWord}»: {targetsTeachingTheWord.Count} из {Panel.Length}",
            $"- ближайших соседей полярной строки в продуктовом плече после правки: {productNeighbours.Count}",
            $"- ближайших соседей полярной строки в эталонном ручном плече: {dedupNeighbours.Count}",
            $"- РАЗНЫХ уроков в выдаче продуктового плеча после правки: {productDistinctLessons} из {Panel.Length}",
            $"- РАЗНЫХ уроков в выдаче эталонного ручного плеча: {dedupDistinctLessons} из {Panel.Length}",
            $"- поздний урок «{lateLessonSource}» достижим в продуктовом плече после правки: {(lateReachableInProduct ? "да" : "НЕТ")}",
            $"- поздний урок «{lateLessonSource}» достижим в эталонном ручном плече: {(lateReachableInDedup ? "да" : "НЕТ")}",
            "",
            "ВЫВОД, наблюдённый: обязательное слово не встречается ни в одном выученном",
            "ответе панели, поэтому строгий эталон пятой строки недостижим при любой",
            "расстановке адресов. Ответ без этого слова карточка называет ложным",
            "принятием. Гейт реестра на этих данных НЕ ПРОХОДИТ, и причина — состав",
            "панели, а не снятие одинаковых адресов.",
            "",
            "ГРАНИЦА НАБЛЮДЕНИЯ: непроходимость гейта измерена НА ЭТОЙ ПАНЕЛИ из четырёх",
            "уроков, которые слова «" + MandatoryWord + "» не содержат. Это НЕ доказывает, что приём",
            "«один адрес — одна запись» вреден вообще: про другие наборы уроков здесь не",
            "измерено ничего.",
            "",
            "Это закрепление наблюдения, а не предписания: проверка фиксирует то, что",
            "измерено, и не прячет деградацию.",
            ""
        }));
    }

    [Fact]
    public void RepeatedLessonIsNotMergedWhenOnlyItsIdentifierDiffers()
    {
        // The isolated check of the boundary of a lesson from the card: a source to which
        // the full address is assigned by hand, while the prefix and the structural ones are native.
        const string isolatedSource = "open file";

        // The learned translation of this source.
        const string isolatedTarget = "открой файл";

        // The full address assigned by hand, as the card orders.
        const string manualFullKey = "P60-NONALIAS";

        // The parsing of the source by the real tokenizer.
        var tokens = new TranslationSemanticTokenizer().Tokenize(isolatedSource, SourceLang);

        // Three addresses: the one assigned by hand plus the two native ones.
        var addresses = new[] { manualFullKey, tokens.PrefixSignature, tokens.StructureSignature };

        // All three must differ, otherwise the check of the boundary is meaningless.
        Assert.Equal(3, addresses.Distinct(StringComparer.Ordinal).Count());

        // The store of the isolated check.
        var store = new TranslationKnnStore();

        // The first presentation of the lesson: one entry for each different address.
        foreach (var address in addresses)
            store.AddPair(address, isolatedSource, isolatedTarget);

        // After the first lesson there are exactly three entries.
        Assert.Equal(3, store.Count);

        // The same lesson is presented a SECOND time by a separate batch: the difference is only
        // in the identifier of the lesson and in the receipt, while the content is the same.
        foreach (var address in addresses)
            store.AddPair(address, isolatedSource, isolatedTarget);

        // Repeated content must not be deduplicated: there are now six entries.
        // This check turns red if the removal of duplicates is made too broadly,
        // for example by a global Distinct over the source and the target, which the card
        // directly forbids: then the second lesson will not add a single entry.
        Assert.Equal(6, store.Count);
    }

    // THE NEGATIVE CONTROL, mandatory for this work. "Do not write repeatedly" is easily
    // turned into "do not write at all" or into "write only the first address". So a lesson for
    // which all three addresses are DIFFERENT must receive all three entries, and each must
    // lie under its own address.
    [Fact]
    public void LessonWithThreeDifferingAddressesGetsAllThreeEntriesThroughTheProduct()
    {
        // The neighbour memory store of this test.
        var store = new TranslationKnnStore();

        // The ordinary caller of the lesson record.
        var unit = new ExecutorUnit(Direction, store);

        // The parsing of the source by the real tokenizer: the prefix and the form of the phrase are native.
        var tokens = new TranslationSemanticTokenizer().Tokenize(ThreeDistinctSource, SourceLang);

        // The three addresses of this lesson: the full one assigned by hand plus the two native ones.
        var addresses = new[] { ManualFullAddress, tokens.PrefixSignature, tokens.StructureSignature };

        // The comparison of the premise: without three DIFFERENT addresses the check is meaningless.
        Assert.Equal(3, addresses.Distinct(StringComparer.Ordinal).Count());

        // The lesson is submitted to the product record method once, with the manual full address.
        unit.TrainOnExample(BuildExample(
            ThreeDistinctSource, ThreeDistinctTarget, "three-distinct", ManualFullAddress));

        // The state is read by the product export.
        var entries = store.ExportCheckpoint().Entries;

        // Each of the three different addresses must carry this pair EXACTLY once.
        foreach (var address in addresses)
            Assert.Equal(1, entries.Count(entry =>
                string.Equals(entry.Signature, address, StringComparison.Ordinal) &&
                string.Equals(entry.Source, ThreeDistinctSource, StringComparison.Ordinal) &&
                string.Equals(entry.Target, ThreeDistinctTarget, StringComparison.Ordinal)));

        // There are three entries in total: not one is suppressed and not one is doubled.
        var totalRows = entries.Count;

        // This is the red line of the negative control.
        Assert.Equal(3, totalRows);
    }

    // THE SECOND HALF OF THE NEGATIVE CONTROL: two pairs with differing keys must
    // BOTH be in the set. The removal of a repeat inside a lesson has no right to eat a foreign lesson.
    [Fact]
    public void TwoLessonsWithDifferingAddressesBothStayInTheSet()
    {
        // One common store for two lessons.
        var store = new TranslationKnnStore();

        // The ordinary caller of the lesson record.
        var unit = new ExecutorUnit(Direction, store);

        // The first lesson: a source of the panel, it has two different addresses.
        var (panelSource, panelTarget) = Panel[0];

        // The first lesson is recorded by the product method.
        unit.TrainOnExample(BuildExample(panelSource, panelTarget, "both-01"));

        // The second lesson: a source with three different addresses and a manual full address.
        unit.TrainOnExample(BuildExample(
            ThreeDistinctSource, ThreeDistinctTarget, "both-02", ManualFullAddress));

        // The state is read by the product export.
        var entries = store.ExportCheckpoint().Entries;

        // The first pair must be in the set.
        Assert.Contains(entries, entry =>
            string.Equals(entry.Source, panelSource, StringComparison.Ordinal) &&
            string.Equals(entry.Target, panelTarget, StringComparison.Ordinal));

        // The second pair must be in the set too.
        Assert.Contains(entries, entry =>
            string.Equals(entry.Source, ThreeDistinctSource, StringComparison.Ordinal) &&
            string.Equals(entry.Target, ThreeDistinctTarget, StringComparison.Ordinal));

        // There are exactly five entries: the two different addresses of the first lesson and the three of the second.
        var totalRows = entries.Count;

        // The sum is written out as a literal and not computed by the same key builder.
        Assert.Equal(5, totalRows);
    }

    // A REPEATED PRESENTATION OF THE SAME LESSON through the ordinary caller. The card directly
    // forbids merging repeated lessons: only identical addresses INSIDE one
    // presentation are removed. This check turns red if the removal of a repeat has spread to the whole set.
    [Fact]
    public void SameLessonPresentedTwiceThroughTheProductAddsItsRowsAgain()
    {
        // The neighbour memory store of this test.
        var store = new TranslationKnnStore();

        // The ordinary caller of the lesson record.
        var unit = new ExecutorUnit(Direction, store);

        // A lesson of the panel: it has two different addresses, so there are two entries per presentation.
        var (source, target) = Panel[0];

        // The first presentation of the lesson.
        unit.TrainOnExample(BuildExample(source, target, "twice-01"));

        // After the first presentation there are two entries.
        var rowsAfterFirst = store.Count;

        // The expectation is written out as a literal.
        Assert.Equal(2, rowsAfterFirst);

        // The second presentation of the same content by a separate call: the difference is only in
        // the identifier of the training row, the content of the lesson itself is the same.
        unit.TrainOnExample(BuildExample(source, target, "twice-02"));

        // After the second presentation there are four entries: a repeat of the content is not merged.
        var rowsAfterSecond = store.Count;

        // Four and not two: otherwise the second lesson would lose its weight in the training.
        Assert.Equal(4, rowsAfterSecond);
    }

    // THE CONTROL OF THE FORMER DOUBLED PAIRS. The change relates only to the path of RECORDING a new lesson.
    // It does not clean, carry over or deduplicate an already saved state: the old
    // memory comes back exactly as it was, together with its doubled entries.
    [Fact]
    public void SavedStateThatAlreadyCarriesADoubledPairIsRestoredWithBothRows()
    {
        // The source and the translation of the former lesson.
        var (source, target) = Panel[0];

        // A state saved BEFORE the change: one and the same pair lies under the matched address
        // twice, exactly as the three separate calls of the former record wrote it.
        var savedState = new TranslationKnnStoreCheckpoint(new List<TranslationKnnStoreEntryCheckpoint>
        {
            new(PanelCollidedAddress, source, target),
            new(PanelCollidedAddress, source, target),
            new(PanelStructureAddress, source, target)
        });

        // A fresh store into which the former state is loaded.
        var store = new TranslationKnnStore();

        // The load goes by the same product entry by which the saved memory is read.
        store.ImportCheckpoint(savedState);

        // The state is read back by the product export.
        var entries = store.ExportCheckpoint().Entries;

        // The former doubled entries must be preserved: there are two of them here, as there were.
        var restoredRowsUnderCollidedAddress = entries.Count(entry =>
            string.Equals(entry.Signature, PanelCollidedAddress, StringComparison.Ordinal) &&
            string.Equals(entry.Source, source, StringComparison.Ordinal) &&
            string.Equals(entry.Target, target, StringComparison.Ordinal));

        // Two and not one: a silent cleaning of the old memory is directly forbidden by the card.
        Assert.Equal(2, restoredRowsUnderCollidedAddress);

        // There are three entries in total: the state came back unchanged.
        var totalRows = entries.Count;

        // Not a single entry of the former state is lost.
        Assert.Equal(3, totalRows);
    }

    // Building a legitimate training row of the executor for the panel.
    //
    // explicitSignature is needed by one separate check: the card requires a source to which
    // the full address of the lesson is assigned by hand, so that all three addresses differ. If it is not
    // passed, the signature is taken from the real tokenizer, as before.
    private static TranslationLearningExample BuildExample(
        string source,
        string target,
        string marker,
        string? explicitSignature = null)
    {
        // The signature is taken from the real tokenizer and not made up.
        var signature = explicitSignature
            ?? new TranslationSemanticTokenizer().Tokenize(source, SourceLang).Signature;

        // The row is assembled exactly in the form of a training record of the subject domain.
        return new TranslationLearningExample(
            ExampleId: $"fix-p60-{marker}-{source.Replace(' ', '-')}",
            UnitId: TranslationUnitIds.ExecutorFor(Direction),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(source, SourceLang, Topic), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(target, 0.95, null, null), UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }
}
