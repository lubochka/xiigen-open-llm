// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Diagnostics;
using System.Text;

// THE OUTER OUTCOME OF THE RUN, SEPARATELY FROM THE INNER REPORT.
//
// THE PRODUCT INVARIANT IN ONE PHRASE. The final summary must name the origin of each
// number, and a number taken from the journal when the results file is absent does not increase
// the number of results confirmed as read and does not make the batch complete.
//
// What trouble this closes, in human words. The run of the batches writes a line about itself into the journal
// and separately leaves a results file. If there is no results file, while the journal line says
// "the state is completed, three out of three passed", the summary takes these numbers from the journal and adds
// them together with the numbers read from real results files. After the addition it is
// impossible to tell the ones from the others: the counter has no origin field. So a journal without a results
// file turns into "the tests passed completely", which it is not: there is not a single line of
// confirmation, there is only the run's own statement about itself.
//
// Why the check launches the summary as a REAL child process. The meaning of this repair is the outer
// outcome of the process. A check that called the parsing directly inside its own process would see
// neither the real return code nor what the summary wrote to disk, that is, it would not be able
// to prove exactly the property that is being repaired. Launching the project's own script as a child
// process is ordinary work of the tests and not a call to an external service.
//
// What is NOT checked and not claimed here. This is not a check of the batch launcher itself and not
// a check of the finalizer of the run's completion: the finalizer already exists, is covered by its own
// scenarios and is not touched in this repair. Only the summary is checked here, and only its
// honesty about the origin of the numbers.
//
// There is no training here at all: not a single training call, not a single model, not a single dataset.
public sealed class R0201SummaryRawProvenanceTests
{
    // The relative path of the summarizer from the root of the working copy: it is the subject of the check.
    private const string SummarizerRelativePath = "tools/test-batches/summarize-test-batches.ps1";

    // The root of the working copy is found by climbing from the test build directory to the rules file.
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        return directory!.FullName;
    }

    // A fresh directory of the artificial run: it lies in the ignored test results.
    //
    // Why precisely here and not next to the evidence. The real evidence, the attempts and the directories of other people's
    // sessions must not be touched. This directory is created and removed by the check itself, and it is not part
    // of the tree of the real evidence.
    private static string FreshProbeRoot(string repositoryRoot)
        => Path.Combine(
            repositoryRoot, "Tests", "TestResults", "r02-summarizer-probe",
            Guid.NewGuid().ToString("N"));

    // Cleaning up the check's own directory: it does not affect foreign directories.
    private static void DeleteProbe(string? directory)
    {
        if (directory is null) return;
        try { Directory.Delete(directory, recursive: true); } catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // Writing text without a byte order mark and with a single line break.
    private static void WriteProbeText(string path, string text)
    {
        // The directory of the file is created in advance: the summarizer reads an already prepared tree.
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // The encoding is the same as in the real run journals, otherwise the parsing would differ.
        File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    // Returns the name of the shell with which the summarizer is launched, or refuses with an understandable text.
    //
    // Why the absence of a shell is a refusal and not a skip. A silent skip of the check would be
    // the same class of defect that is being repaired here: an absence of proof would look
    // like a success. So the missing shell is named directly.
    private static string ResolveShell()
    {
        // First the modern shell is looked for: it is with it that the script is launched in this project.
        foreach (var candidate in new[] { "pwsh", "powershell" })
        {
            try
            {
                // A trial launch that prints the version confirms that the shell can be called.
                using var probe = Process.Start(new ProcessStartInfo(candidate, "-NoProfile -Command \"exit 0\"")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                });

                // An empty launch means that the name did not resolve into an executable file.
                if (probe is null) continue;

                // We wait for the trial process only briefly: it does nothing except exit.
                probe.WaitForExit(30_000);

                // The shell is found and can be called, so it is with it that we launch the summarizer.
                return candidate;
            }
            catch (Exception)
            {
                // This shell is unavailable; we try the next name.
            }
        }

        // Not one shell is found: the check refuses with an understandable text and is not skipped.
        Assert.Fail(
            "ОБОЛОЧКА ДЛЯ ЗАПУСКА СВОДЧИКА НЕ НАЙДЕНА: ни pwsh, ни powershell не вызываются."
            + " Проверка внешнего итога без дочернего процесса невозможна, поэтому она отказывает,"
            + " а не пропускается молча.");
        return string.Empty;
    }

    /// <summary>The observed outcome of the summarizer's child process: the return code and both streams.</summary>
    /// <param name="ExitCode">The real return code of the child process.</param>
    /// <param name="StandardOutput">The full ordinary output of the summarizer.</param>
    /// <param name="StandardError">The full error output of the summarizer.</param>
    private sealed record SummarizerRun(int ExitCode, string StandardOutput, string StandardError);

    // Launches the summarizer as a child process and returns its real outcome.
    private static SummarizerRun RunSummarizer(
        string repositoryRoot, string probeRoot, string manifestPath, params string[] extraArguments)
    {
        // The shell is chosen once per launch: its absence has already been named by the refusal above.
        var shell = ResolveShell();

        // The full path of the summarizer is built from the root of the working copy.
        var summarizer = Path.Combine(
            repositoryRoot, SummarizerRelativePath.Replace('/', Path.DirectorySeparatorChar));

        // Without the script itself there is nothing to check, and this is said directly.
        Assert.True(File.Exists(summarizer), "СВОДЧИК НЕ НАЙДЕН: " + summarizer);

        // The launch goes without a shell profile: the environment of the machine is neither read nor changed.
        var start = new ProcessStartInfo(shell)
        {
            RedirectStandardOutput = true,  // The ordinary output is needed as an observation of the outcome.
            RedirectStandardError = true,   // The error output is needed so as not to lose the reason of a refusal.
            UseShellExecute = false,        // The process is launched directly, without the system shell.
            WorkingDirectory = repositoryRoot, // The working directory is the root of the project, as in an ordinary launch.
        };

        // The arguments are passed one by one: this way the spaces of the paths are not lost in them.
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        start.ArgumentList.Add("-File");
        start.ArgumentList.Add(summarizer);
        start.ArgumentList.Add("-RepoRoot");
        start.ArgumentList.Add(repositoryRoot);
        start.ArgumentList.Add("-RunRoot");
        start.ArgumentList.Add(probeRoot);
        start.ArgumentList.Add("-BatchesFile");
        start.ArgumentList.Add(manifestPath);

        // The additional arguments are passed as they are: they are used to check the behaviour under flags.
        foreach (var extra in extraArguments) start.ArgumentList.Add(extra);

        // The process is launched; an empty result of the launch means that the shell did not start.
        using var process = Process.Start(start);
        Assert.NotNull(process);

        // READING BOTH STREAMS BEGINS BEFORE THE WAIT, AND THIS IS ESSENTIAL.
        //
        // Formerly the ordinary output was read to the end by a blocking read, and that one returns only
        // when the child closes the stream, that is, practically after it has finished. So the time
        // limit and the killing of the process were performed only when there was no hang any more, and
        // protected from nothing. Now both reads begin at once and without blocking, the wait
        // for completion stands separately, and killing a hung process has become reachable.
        var standardOutputRead = process!.StandardOutput.ReadToEndAsync();
        var standardErrorRead = process.StandardError.ReadToEndAsync();

        // We wait for completion for a limited time: a hung summarizer must be named and not waited for forever.
        var exitedInTime = process.WaitForExit(120_000);
        if (!exitedInTime)
        {
            // A hung process is killed together with its tree, so as not to leave it running.
            try { process.Kill(entireProcessTree: true); } catch (Exception) { }
        }

        // The limit is imposed on the reads themselves too: after the process is killed we wait only briefly for the streams to close.
        var readsFinished = Task.WaitAll(
            new Task[] { standardOutputRead, standardErrorRead }, TimeSpan.FromSeconds(30));

        // A hang is named directly: it is neither a success nor an absence of a result.
        Assert.True(
            exitedInTime,
            "СВОДЧИК НЕ ЗАВЕРШИЛСЯ ЗА ДВЕ МИНУТЫ: внешний итог наблюдать нечем, процесс снят."
                + " Потоки дочитаны: " + readsFinished.ToString());

        // The content of the streams is taken only after the reads have really finished.
        var standardOutput = readsFinished ? standardOutputRead.Result : "ПОТОК НЕ ДОЧИТАН";
        var standardError = readsFinished ? standardErrorRead.Result : "ПОТОК НЕ ДОЧИТАН";

        // The observed outcome is returned whole: the return code and both streams.
        return new SummarizerRun(process.ExitCode, standardOutput, standardError);
    }

    // The evidence directory of this check: it is tracked by the repository, unlike the temporary site.
    //
    // Why write the observation elsewhere at all. The artificial root of the run lies under the directory of
    // test results, which the repository ignores, and it is removed by the check itself. So
    // after the cleanup not a trace of the run would be left: neither the two streams of the child process, nor its
    // real return code, nor the summary that was read. The proof would live only in the message of a
    // failed assertion, that is, it would be a testimony and not a reproducible one.
    private const string ObservationRelativeDirectory =
        "artifacts/fbe/AUDIT-R02-EXTERNAL-OUTCOME/attempt-0001/наблюдения-дочернего-процесса";

    // Writes the observation of the child process into the tracked evidence directory.
    //
    // Why the write stands BEFORE the assertions. The very first failed assertion interrupts the check,
    // so a write after the assertions would not take place at all on the red side, and the red
    // side is exactly what must be saved.
    private static void SaveChildProcessObservation(
        string repositoryRoot,
        string probeRoot,
        string manifestPath,
        string missingResultPath,
        SummarizerRun run,
        string summaryPath,
        string summaryText)
    {
        try
        {
            // The evidence directory is created on the first write; it lives next to the other evidence of the repair.
            var directory = Path.Combine(
                repositoryRoot, ObservationRelativeDirectory.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(directory);

            // The file name carries the observation time in universal time: two runs do not overwrite each other.
            var stamp = DateTime.UtcNow.ToString(
                "yyyy-MM-dd'T'HH-mm-ss'Z'", System.Globalization.CultureInfo.InvariantCulture);
            var path = Path.Combine(directory, "наблюдение-" + stamp + ".txt");

            // The line breaks inside the captured streams are brought to single ones.
            //
            // Why this matters. The evidence integrity rule requires from the writing worker a format
            // ready for publication: UTF-8 encoding without a byte order mark, a SINGLE line
            // break, no trailing spaces. On this system the streams of the child process come with
            // carriage returns, and formerly they got into my evidence as they were: the evidence was written
            // by me, while the format was violated. So the embedded texts are normalised here, in the writing
            // worker, and not corrected later by the parent: by the same rule a repeated edit of the format by the parent
            // counts as a remark against the writer and not as a cleanup.
            string SingleNewlines(string value) => value.Replace("\r\n", "\n").Replace("\r", "\n");

            // The observation is written in human words: it is read by a human and not only by a machine.
            var text = string.Join("\n",
                "НАБЛЮДЕНИЕ ДОЧЕРНЕГО ПРОЦЕССА СВОДЧИКА",
                "время наблюдения (единое): " + stamp,
                "",
                "ИСКУССТВЕННЫЙ СЛУЧАЙ",
                "  временный корень прогона: " + probeRoot,
                "  реестр пакетов: " + manifestPath,
                "  путь результата в журнале указывает на ОТСУТСТВУЮЩИЙ файл: " + missingResultPath,
                "  журнальные числа пакета: total=3 passed=3 failed=0 not_executed=0,"
                    + " состояние COMPLETED_GREEN, код выхода 0",
                "",
                "НАСТОЯЩИЙ ИСХОД ДОЧЕРНЕГО ПРОЦЕССА",
                "  код возврата: " + run.ExitCode.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "",
                "ОБЫЧНЫЙ ВЫВОД ЦЕЛИКОМ",
                SingleNewlines(run.StandardOutput.TrimEnd()),
                "",
                "ВЫВОД ОШИБОК ЦЕЛИКОМ",
                SingleNewlines(run.StandardError.TrimEnd()),
                "",
                "ЗАПИСАННАЯ СВОДКА",
                "  путь: " + summaryPath,
                "  существует: " + File.Exists(summaryPath).ToString(),
                "",
                SingleNewlines(summaryText.TrimEnd()),
                "",
                "ПРИМЕЧАНИЕ О ВРЕМЕННОЙ ПЛОЩАДКЕ",
                "  временный корень убирается самой проверкой в блоке finally, поэтому его файлов"
                    + " в хранилище нет; это наблюдение и есть их след.",
                "") + "\n";

            // The encoding without a byte order mark, as in the other evidence of this repair.
            File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
        catch (Exception error)
        {
            // A failed write of the evidence does not replace the property under check, but it is not hidden either.
            Console.WriteLine(
                "УЛИКА НАБЛЮДЕНИЯ НЕ ЗАПИСАНА: " + error.GetType().Name + ": " + error.Message);
        }
    }

    // The header of the batch register: it is marked with a hash sign, as in the real register.
    private const string ManifestHeader =
        "# order\tbatch_id\thuman_name\tdll\tfilter\tmin_rows\tsplit_on_repeat_timeout\tplatform\tplatform_reason";

    // The header of the run journal: it has no hash sign, the first non-empty line is the header.
    private const string JournalHeader =
        "order\tbatch_id\thuman_name\tstarted_utc\tfinished_utc\tseconds\tstate\texit_code\ttotal\tpassed\tfailed\tnot_executed\tresult_path\tplatform\tplatform_reason\tsplit_on_repeat_timeout";

    // Writes one real results file with one passed test.
    //
    // Why it is needed. Without a raw file that has been read it is impossible to show the reverse side of the invariant:
    // that on a proven run the source is called TRX and there is no conditional line about being unproven.
    //
    // The name of the test inside the file can be distinguished by a suffix: the summarizer deliberately does not merge the same names
    // from different assemblies, but for the readability of the evidence different portions get different names.
    private static void WriteProvenResultFile(string path, string nameSuffix)
    {
        // The suffix is substituted into the identity and into the name of the test, the rest repeats the general form of the file.
        WriteProbeText(path, string.Join("\n",
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>",
            "<TestRun>",
            "  <TestDefinitions>",
            "    <UnitTest name=\"Example.Alpha.One" + nameSuffix + "\" id=\"probe-a-one" + nameSuffix + "\" storage=\"A.dll\">"
                + "<TestMethod codeBase=\"A.dll\" className=\"Example.Alpha\" name=\"One" + nameSuffix + "\" /></UnitTest>",
            "  </TestDefinitions>",
            "  <Results>",
            "    <UnitTestResult testId=\"probe-a-one" + nameSuffix + "\" testName=\"Example.Alpha.One" + nameSuffix + "\" outcome=\"Passed\" />",
            "  </Results>",
            "  <ResultSummary><Counters total=\"1\" executed=\"1\" passed=\"1\" failed=\"0\""
                + " notExecuted=\"0\" error=\"0\" timeout=\"0\" aborted=\"0\" inconclusive=\"0\""
                + " passedButRunAborted=\"0\" notRunnable=\"0\" disconnected=\"0\" warning=\"0\""
                + " completed=\"0\" inProgress=\"0\" pending=\"0\" /></ResultSummary>",
            "</TestRun>") + "\n");
    }

    // Writes one real results file with the default test name.
    private static void WriteProvenResultFile(string path)
    {
        // The form of the file repeats the one built by the summarizer's built-in self-check, including the header.
        WriteProbeText(path, string.Join("\n",
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>",
            "<TestRun>",
            "  <TestDefinitions>",
            "    <UnitTest name=\"Example.Alpha.One\" id=\"probe-a-one\" storage=\"A.dll\">"
                + "<TestMethod codeBase=\"A.dll\" className=\"Example.Alpha\" name=\"One\" /></UnitTest>",
            "  </TestDefinitions>",
            "  <Results>",
            "    <UnitTestResult testId=\"probe-a-one\" testName=\"Example.Alpha.One\" outcome=\"Passed\" />",
            "  </Results>",
            "  <ResultSummary><Counters total=\"1\" executed=\"1\" passed=\"1\" failed=\"0\""
                + " notExecuted=\"0\" error=\"0\" timeout=\"0\" aborted=\"0\" inconclusive=\"0\""
                + " passedButRunAborted=\"0\" notRunnable=\"0\" disconnected=\"0\" warning=\"0\""
                + " completed=\"0\" inProgress=\"0\" pending=\"0\" /></ResultSummary>",
            "</TestRun>") + "\n");
    }

    // Assembles a list of remarks so that the failure of EACH assertion is observable.
    //
    // Why this is needed. An ordinary assertion interrupts the check at the first failed one, and the others
    // are no longer evaluated; their discriminating power is then proven by reading and not by observation.
    // Here all the conditions are evaluated to the end, the remarks accumulate, and at the end they are presented
    // all at once. So in one run it is visible exactly which assertions are not fulfilled.
    private static void Check(List<string> problems, bool condition, string problem)
    {
        // An unfulfilled condition becomes a separate line of a remark and not a stop of the check.
        if (!condition) problems.Add(problem);
    }

    // Presents the accumulated remarks as one failure with a full enumeration.
    private static void AssertNoProblems(List<string> problems, string what)
    {
        // An empty list means that all the conditions are fulfilled.
        Assert.True(
            problems.Count == 0,
            what + ": не выполнено условий " + problems.Count.ToString(
                System.Globalization.CultureInfo.InvariantCulture) + ".\n- "
                + string.Join("\n- ", problems));
    }

    [Fact]
    // A journal without a results file does not become completeness: the origin is named, the batch is not read.
    public void JournalNumbersWithoutRawResultsAreNamedAsUnprovenAndDoNotBecomeCompleteness()
    {
        var repositoryRoot = RepositoryRoot();           // The root of the project's working copy.
        var probeRoot = FreshProbeRoot(repositoryRoot);   // The check's own directory of the artificial run.
        var problems = new List<string>();               // The remarks accumulate and do not interrupt.

        try
        {
            // The batch register: one batch.
            var manifestPath = Path.Combine(probeRoot, "batches.tsv");
            WriteProbeText(manifestPath, string.Join("\n",
                ManifestHeader,
                "01\talpha\tИскусственный пакет для проверки происхождения\tA.dll\tFullyQualifiedName~Example.Alpha\t1\tfalse\tany\tr02-probe") + "\n");

            // The path of the result points to an ABSENT file: this is exactly what is checked.
            var missingResultPath = Path.Combine(probeRoot, "batch-01-alpha", "result.trx");

            // There is really no file there, and this is asserted so that the check does not deceive itself.
            Assert.False(
                File.Exists(missingResultPath),
                "ИСКУССТВЕННЫЙ СЛУЧАЙ СОБРАН НЕВЕРНО: файл результатов существует, хотя обязан"
                    + " отсутствовать — " + missingResultPath);

            // The run journal claims completion and three passes out of three without having a single line.
            var journalPath = Path.Combine(probeRoot, "journal.tsv");
            WriteProbeText(journalPath, string.Join("\n",
                JournalHeader,
                "01\talpha\tИскусственный пакет для проверки происхождения\t2026-11-12T00:00:00Z\t2026-11-12T00:00:01Z\t1\tCOMPLETED_GREEN\t0\t3\t3\t0\t0\t"
                    + missingResultPath + "\tany\tr02-probe\tfalse") + "\n");

            // The summarizer is launched as a real child process and is observed from outside.
            var run = RunSummarizer(repositoryRoot, probeRoot, manifestPath);

            // The written summary is read from disk: it is what a human reads.
            var summaryPath = Path.Combine(probeRoot, "summary.md");
            var summary = File.Exists(summaryPath)
                ? File.ReadAllText(summaryPath).Replace("\r\n", "\n")
                : "СВОДКА НЕ ЗАПИСАНА";

            // The observation is saved into the tracked evidence directory BEFORE the assertions.
            SaveChildProcessObservation(
                repositoryRoot, probeRoot, manifestPath, missingResultPath, run, summaryPath, summary);

            // Without a written summary there is nothing to check, and this is said directly and at once.
            Assert.True(
                File.Exists(summaryPath),
                "СВОДКА НЕ ЗАПИСАНА: читать итог неоткуда. Код возврата сводчика "
                    + run.ExitCode.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + "; вывод ошибок: " + run.StandardError);

            // CONDITION 1. A batch without a results file does not count as read.
            Check(problems,
                summary.Contains("- Батчей с прочитанным и подтверждённым результатом: 0\n", StringComparison.Ordinal),
                "пакет без файла результатов посчитан прочитанным: строки «читаемым последним"
                    + " состоянием: 0» в сводке нет");

            // CONDITION 2. The source of the numbers is named by a VALUE and not by a mention of the word in the legend.
            //
            // Why precisely by a value. The words TRX, JOURNAL_ONLY and MIXED are printed in the legend
            // unconditionally, so a search for the word itself would succeed on a green run too and
            // would have no discriminating power at all.
            Check(problems,
                summary.Contains("- Происхождение чисел: JOURNAL_ONLY (", StringComparison.Ordinal),
                "источник чисел не назван значением JOURNAL_ONLY в строке происхождения");

            // CONDITION 3. The journal count is named by a concrete number and not by the presence of a line.
            Check(problems,
                summary.Contains("- Из них заявлено журналом без сырого файла результатов: 3\n", StringComparison.Ordinal),
                "журнальный общий счёт не равен трём в строке итога");

            // CONDITION 4. The count of those claimed as executed without confirmation is named by a concrete number.
            Check(problems,
                summary.Contains("без сырого подтверждения (NOT_PROVEN_RAW): 3\n", StringComparison.Ordinal),
                "счёт заявленных исполненными без сырого подтверждения не равен трём");

            // CONDITION 5. The conditional line about unproven completeness is printed.
            //
            // This is the only line of the summary that is printed ONLY with a non-zero count of
            // unverified ones, so its presence by itself distinguishes the two states.
            Check(problems,
                summary.Contains("Подтверждённой полнотой этот итог НЕ является", StringComparison.Ordinal),
                "условная строка о недоказанной полноте не напечатана");

            // CONDITION 6. The absence of the results file is named by PRECISELY THAT warning.
            //
            // Why a non-empty section of warnings is not enough. The section can be non-empty for
            // other reasons too, for example because of the trap of the results file header. A check of
            // non-emptiness is therefore hollow with respect to its claimed property: it would be fulfilled
            // even without the new warning at all. What is compared is the prefix of the new warning
            // together with the name of the batch and the declared path that is not on disk.
            Check(problems,
                summary.Contains("- NOT_PROVEN_RAW: батч alpha объявил файл результатов", StringComparison.Ordinal)
                    && summary.Contains(missingResultPath, StringComparison.Ordinal),
                "предупреждения об отсутствующем файле результатов с именем пакета и объявленным"
                    + " путём в сводке нет");

            // CONDITION 7. The outer outcome of the process does not declare a success.
            Check(problems, run.ExitCode != 0,
                "настоящий код возврата сводчика равен нулю, то есть внешний итог объявил успех");

            // All the remarks are presented at once: each unfulfilled condition is visible and not only the first one.
            AssertNoProblems(problems, "ЖУРНАЛ БЕЗ СЫРОГО ФАЙЛА ВЫДАН ЗА ПОЛНОТУ");
        }
        finally
        {
            DeleteProbe(probeRoot); // The check's own directory of the artificial run is removed whole.
        }
    }

    [Fact]
    // The reverse side: on a proven run the source is named TRX and nothing is said about being unproven.
    //
    // Why the reverse side is needed. Without it the assertions about the origin could be fulfilled
    // in the strictest way, by always printing the warning. Then the summary would stop
    // distinguishing a proven run from an unproven one, that is, the new strictness would become a new lie.
    public void ProvenRunNamesTrxProvenanceAndClaimsNoUnprovenRows()
    {
        var repositoryRoot = RepositoryRoot();           // The root of the project's working copy.
        var probeRoot = FreshProbeRoot(repositoryRoot);   // The check's own directory of the artificial run.
        var problems = new List<string>();               // The remarks accumulate and do not interrupt.

        try
        {
            // The batch register: one batch with a real results file.
            var manifestPath = Path.Combine(probeRoot, "batches.tsv");
            WriteProbeText(manifestPath, string.Join("\n",
                ManifestHeader,
                "01\talpha\tДоказанный пакет с настоящим файлом результатов\tA.dll\tFullyQualifiedName~Example.Alpha\t1\tfalse\tany\tr02-probe") + "\n");

            // A real results file with one passed test is put on disk.
            var provenResultPath = Path.Combine(probeRoot, "batch-01-alpha", "result.trx");
            WriteProvenResultFile(provenResultPath);

            // The journal refers to an existing results file and matches it in the numbers.
            var journalPath = Path.Combine(probeRoot, "journal.tsv");
            WriteProbeText(journalPath, string.Join("\n",
                JournalHeader,
                "01\talpha\tДоказанный пакет с настоящим файлом результатов\t2026-11-12T00:00:00Z\t2026-11-12T00:00:01Z\t1\tCOMPLETED_GREEN\t0\t1\t1\t0\t0\t"
                    + provenResultPath + "\tany\tr02-probe\tfalse") + "\n");

            // The summarizer is launched as a real child process.
            var run = RunSummarizer(repositoryRoot, probeRoot, manifestPath);

            // The written summary is read from disk.
            var summaryPath = Path.Combine(probeRoot, "summary.md");
            var summary = File.Exists(summaryPath)
                ? File.ReadAllText(summaryPath).Replace("\r\n", "\n")
                : "СВОДКА НЕ ЗАПИСАНА";

            // The observation is saved before the assertions, as in the other cases.
            SaveChildProcessObservation(
                repositoryRoot, probeRoot, manifestPath, provenResultPath, run, summaryPath, summary);

            // Without a summary there is nothing to check.
            Assert.True(File.Exists(summaryPath), "СВОДКА НЕ ЗАПИСАНА: " + run.StandardError);

            // CONDITION 1. The source is named by the value TRX: the number is read from the results file.
            Check(problems,
                summary.Contains("- Происхождение чисел: TRX (", StringComparison.Ordinal),
                "на доказанном прогоне источник чисел не назван значением TRX");

            // CONDITION 2. There are no journal numbers at all.
            Check(problems,
                summary.Contains("- Из них заявлено журналом без сырого файла результатов: 0\n", StringComparison.Ordinal),
                "на доказанном прогоне журнальный счёт не равен нулю");

            // CONDITION 3. There are no unverified ones claimed as executed at all.
            Check(problems,
                summary.Contains("без сырого подтверждения (NOT_PROVEN_RAW): 0\n", StringComparison.Ordinal),
                "на доказанном прогоне счёт непроверенных исполненных не равен нулю");

            // CONDITION 4. There is NO conditional line about unproven completeness: otherwise the strictness would become a lie.
            Check(problems,
                !summary.Contains("Подтверждённой полнотой этот итог НЕ является", StringComparison.Ordinal),
                "на доказанном прогоне напечатана строка о недоказанной полноте");

            // CONDITION 5. The batch is counted as read: it is really proven by a raw file.
            Check(problems,
                summary.Contains("- Батчей с прочитанным и подтверждённым результатом: 1\n", StringComparison.Ordinal),
                "доказанный пакет не посчитан прочитанным");

            // CONDITION 6. The outer outcome of the process is a success: there is nothing to refuse for here.
            Check(problems, run.ExitCode == 0,
                "на доказанном прогоне настоящий код возврата не ноль, то есть отказ ложный");

            // All the remarks are presented at once.
            AssertNoProblems(problems, "ДОКАЗАННЫЙ ПРОГОН НАЗВАН НЕДОКАЗАННЫМ");
        }
        finally
        {
            DeleteProbe(probeRoot); // The check's own directory of the artificial run is removed whole.
        }
    }

    [Fact]
    // A platform skip takes its numbers from the journal, so the source is mixed and not TRX.
    //
    // What trouble this closes. A platform skip legitimately has no results file: it
    // claims zero executed tests, and its honesty does not suffer from this. But the numbers of its
    // non-executed tests are still taken FROM THE JOURNAL. If their source is not named, the summary of
    // a run made of a proven batch and a platform skip will print "Происхождение чисел: TRX" ("Origin of the numbers: TRX")
    // and "заявлено журналом: 0" ("claimed by the journal: 0"), although some of the numbers of the total came from the journal. This is the same
    // silent lie about the origin, only without a false green.
    public void PlatformSkipNumbersComeFromJournalAndAreNamedAsMixedProvenance()
    {
        var repositoryRoot = RepositoryRoot();           // The root of the project's working copy.
        var probeRoot = FreshProbeRoot(repositoryRoot);   // The check's own directory of the artificial run.
        var problems = new List<string>();               // The remarks accumulate and do not interrupt.

        try
        {
            // The batch register: three batches, a proven one, a platform skip and an HONEST empty group.
            //
            // Why an honest empty group is here. That it stays unchanged after the repair of the sister branch
            // is otherwise proven only by reading: not one other case contains an honest line
            // of the state "verified empty". This is the negative control of the repair itself: it
            // must catch a lie and not punish the truth.
            var manifestPath = Path.Combine(probeRoot, "batches.tsv");
            WriteProbeText(manifestPath, string.Join("\n",
                ManifestHeader,
                "01\talpha\tДоказанный пакет с настоящим файлом результатов\tA.dll\tFullyQualifiedName~Example.Alpha\t1\tfalse\tany\tr02-probe",
                "02\tskipped\tПакет, пропущенный на этой платформе\tB.dll\tFullyQualifiedName~Example.Skipped\t1\tfalse\tlinux\tтолько для другой платформы",
                "03\tempty\tЧестная подтверждённо пустая остаточная группа\tC.dll\tFullyQualifiedName~Example.Empty\t1\tfalse\tany\tr02-probe") + "\n");

            // The first batch has a real results file.
            var provenResultPath = Path.Combine(probeRoot, "batch-01-alpha", "result.trx");
            WriteProvenResultFile(provenResultPath);

            // The second batch is a platform skip: it has no results file by design,
            // and it claims the numbers of non-executed tests by the journal.
            var journalPath = Path.Combine(probeRoot, "journal.tsv");
            WriteProbeText(journalPath, string.Join("\n",
                JournalHeader,
                "01\talpha\tДоказанный пакет с настоящим файлом результатов\t2026-11-12T00:00:00Z\t2026-11-12T00:00:01Z\t1\tCOMPLETED_GREEN\t0\t1\t1\t0\t0\t"
                    + provenResultPath + "\tany\tr02-probe\tfalse",
                "02\tskipped\tПакет, пропущенный на этой платформе\t2026-11-12T00:00:02Z\t2026-11-12T00:00:03Z\t1\tSKIPPED_PLATFORM\t0\t5\t0\t0\t5\t\tlinux\tтолько для другой платформы\tfalse",
                "03\tempty\tЧестная подтверждённо пустая остаточная группа\t2026-11-12T00:00:04Z\t2026-11-12T00:00:05Z\t1\tEMPTY_VERIFIED\t0\t0\t0\t0\t0\t\tany\tr02-probe\tfalse") + "\n");

            // The summarizer is launched as a real child process.
            var run = RunSummarizer(repositoryRoot, probeRoot, manifestPath);

            // The written summary is read from disk.
            var summaryPath = Path.Combine(probeRoot, "summary.md");
            var summary = File.Exists(summaryPath)
                ? File.ReadAllText(summaryPath).Replace("\r\n", "\n")
                : "СВОДКА НЕ ЗАПИСАНА";

            // The observation is saved before the assertions.
            SaveChildProcessObservation(
                repositoryRoot, probeRoot, manifestPath, "платформенный пропуск без файла результатов",
                run, summaryPath, summary);

            // Without a summary there is nothing to check.
            Assert.True(File.Exists(summaryPath), "СВОДКА НЕ ЗАПИСАНА: " + run.StandardError);

            // CONDITION 1. The source is named MIXED: some of the numbers are read, some are claimed by the journal.
            Check(problems,
                summary.Contains("- Происхождение чисел: MIXED (", StringComparison.Ordinal),
                "источник чисел не назван значением MIXED, хотя пять чисел итога пришли из журнала");

            // CONDITION 2. The journal count is non-zero and equals the five claimed non-executed ones.
            Check(problems,
                summary.Contains("- Из них заявлено журналом без сырого файла результатов: 5\n", StringComparison.Ordinal),
                "журнальный общий счёт не равен пяти: числа платформенного пропуска названы чужим источником");

            // CONDITION 3. There are none claimed as EXECUTED without confirmation: the skip is honest in this.
            Check(problems,
                summary.Contains("без сырого подтверждения (NOT_PROVEN_RAW): 0\n", StringComparison.Ordinal),
                "счёт заявленных исполненными без подтверждения не равен нулю, хотя пропуск заявил ноль исполненных");

            // CONDITION 4. There is no conditional line about unproven completeness: there must be no false refusal.
            Check(problems,
                !summary.Contains("Подтверждённой полнотой этот итог НЕ является", StringComparison.Ordinal),
                "платформенный пропуск объявлен недоказанной полнотой, то есть отказ ложный");

            // CONDITION 5. All THREE batches are counted as confirmed: not one lies about execution.
            //
            // The third batch is an honest verified empty group. Its inclusion among the confirmed ones
            // is the negative control of the repair of the sister branch: the truth is not punished.
            Check(problems,
                summary.Contains("- Батчей с прочитанным и подтверждённым результатом: 3\n", StringComparison.Ordinal),
                "подтверждёнными посчитаны не все три пакета, хотя ни один не заявил исполнение"
                    + " без подтверждения: честная пустая группа наказана зря");

            // CONDITION 6. The outer outcome of the process is a success: there is nothing to refuse for here.
            Check(problems, run.ExitCode == 0,
                "на прогоне с платформенным пропуском и честной пустой группой настоящий код"
                    + " возврата не ноль, то есть отказ ложный");

            // CONDITION 7. There is exactly one verified empty group, and it is really counted.
            //
            // Without this condition one could fail to notice that the honest empty line did not
            // reach the parsing at all: then "three confirmed" would mean something else.
            Check(problems,
                summary.Contains("- Подтверждённо пустых остаточных групп: 1\n", StringComparison.Ordinal),
                "честная подтверждённо пустая группа не учтена как пустая группа");

            // All the remarks are presented at once.
            AssertNoProblems(problems, "ЧИСЛА ПЛАТФОРМЕННОГО ПРОПУСКА НАЗВАНЫ ЧУЖИМ ИСТОЧНИКОМ");
        }
        finally
        {
            DeleteProbe(probeRoot); // The check's own directory of the artificial run is removed whole.
        }
    }

    [Fact]
    // The flag of reading an incomplete directory does NOT remove the refusal for unproven completeness.
    //
    // What trouble this closes. Unproven completeness got into the outer outcome only through the count of
    // unclosed batches, while both the warning about unclosed ones and the non-zero exit stood under the condition
    // "the flag of reading an incomplete directory is not given". Both guides print this flag right in the
    // sample launch command. So with a DOCUMENTED launch a batch that claimed
    // completion and a pass without a single line read gave a return code of zero, a native
    // success from journal numbers. The former checks did not catch this: not one of them passed the flag,
    // so they proved the gate only for an undocumented launch.
    //
    // The meaning of the flag does not change meanwhile: it means "the directory is honestly not completed" and never
    // meant "accept the numbers without proof". These are two different troubles, and the second one now has its own
    // return code, which the flag does not remove.
    public void AllowIncompleteFlagDoesNotSilenceTheUnprovenCompletenessRefusal()
    {
        var repositoryRoot = RepositoryRoot();           // The root of the project's working copy.
        var probeRoot = FreshProbeRoot(repositoryRoot);   // The check's own directory of the artificial run.
        var problems = new List<string>();               // The remarks accumulate and do not interrupt.

        try
        {
            // The batch register: one batch.
            var manifestPath = Path.Combine(probeRoot, "batches.tsv");
            WriteProbeText(manifestPath, string.Join("\n",
                ManifestHeader,
                "01\talpha\tПакет с объявленным и отсутствующим файлом результатов\tA.dll\tFullyQualifiedName~Example.Alpha\t1\tfalse\tany\tr02-probe") + "\n");

            // The path of the result points to an absent file.
            var missingResultPath = Path.Combine(probeRoot, "batch-01-alpha", "result.trx");

            // The journal claims completion and three passes out of three without a single line read.
            var journalPath = Path.Combine(probeRoot, "journal.tsv");
            WriteProbeText(journalPath, string.Join("\n",
                JournalHeader,
                "01\talpha\tПакет с объявленным и отсутствующим файлом результатов\t2026-11-12T00:00:00Z\t2026-11-12T00:00:01Z\t1\tCOMPLETED_GREEN\t0\t3\t3\t0\t0\t"
                    + missingResultPath + "\tany\tr02-probe\tfalse") + "\n");

            // The summarizer is launched PRECISELY WITH THE FLAG, as the guides print it.
            var run = RunSummarizer(repositoryRoot, probeRoot, manifestPath, "-AllowIncomplete");

            // The written summary is read from disk.
            var summaryPath = Path.Combine(probeRoot, "summary.md");
            var summary = File.Exists(summaryPath)
                ? File.ReadAllText(summaryPath).Replace("\r\n", "\n")
                : "СВОДКА НЕ ЗАПИСАНА";

            // The observation is saved before the assertions.
            SaveChildProcessObservation(
                repositoryRoot, probeRoot, manifestPath, missingResultPath, run, summaryPath, summary);

            // Without a summary there is nothing to check.
            Assert.True(File.Exists(summaryPath), "СВОДКА НЕ ЗАПИСАНА: " + run.StandardError);

            // CONDITION 1. The outer outcome of the process is not zero, despite the passed flag.
            Check(problems, run.ExitCode != 0,
                "при документированном запуске с флагом чтения неполного каталога настоящий код"
                    + " возврата равен нулю: журнальные числа дали родной успех");

            // CONDITION 2. The return code differs from the exit for unclosed batches.
            //
            // Why this matters separately. If unproven completeness returned the same code as
            // an unclosed directory, the caller could not tell "the directory is not read to the end" from
            // "the numbers are not proven", and the flag would begin to mask the second trouble again.
            //
            // AN HONEST RESERVATION ABOUT THE ACCOUNTING. This condition is a GUARD AGAINST A FUTURE coincidence of the codes
            // and not a refuter of the former behaviour: on the version before the repair it would have passed, because
            // zero was returned there, and zero does not equal sixty-five. So in the accounting of "which
            // conditions would have failed before the repair" it must not be counted.
            Check(problems, run.ExitCode != 65,
                "недоказанная полнота вернула код выхода незакрытого каталога, то есть две разные"
                    + " беды снова неразличимы");

            // CONDITION 3. The warning about unproven completeness is printed, despite the flag.
            Check(problems,
                summary.Contains("NOT_PROVEN_RAW: итог содержит 3 проверок, заявленных исполненными без сырого файла результатов", StringComparison.Ordinal),
                "предупреждение о недоказанной полноте под флагом не напечатано");

            // CONDITION 4. The warning says directly that the flag does not change this.
            Check(problems,
                summary.Contains("флаг -AllowIncomplete этого не меняет", StringComparison.Ordinal),
                "в предупреждении не сказано, что флаг не снимает недоказанность");

            // CONDITION 5. The batch still does not count as read and confirmed.
            Check(problems,
                summary.Contains("- Батчей с прочитанным и подтверждённым результатом: 0\n", StringComparison.Ordinal),
                "под флагом пакет без сырого файла снова посчитан подтверждённым");

            // All the remarks are presented at once.
            AssertNoProblems(problems, "ФЛАГ ЧТЕНИЯ НЕПОЛНОГО КАТАЛОГА ЗАГЛУШИЛ ОТКАЗ ПО НЕДОКАЗАННОСТИ");
        }
        finally
        {
            DeleteProbe(probeRoot); // The check's own directory of the artificial run is removed whole.
        }
    }

    [Fact]
    // A corrupted line of a platform skip that claims execution does not pass silently.
    //
    // What trouble this closes. For a platform skip the count of those claimed as executed was hard-coded
    // as zero and not read from the journal. So a skip line claiming three as passed
    // went through the arithmetic check (the passed and failed ones are zeroed above deliberately) and
    // received a zero in the new counter, that is, the new counter told an UNTRUTH about it, the batch
    // got among the confirmed ones and did not increase the count of unclosed ones.
    public void CorruptedPlatformSkipClaimingExecutedRowsIsNamedAndRefused()
    {
        var repositoryRoot = RepositoryRoot();           // The root of the project's working copy.
        var probeRoot = FreshProbeRoot(repositoryRoot);   // The check's own directory of the artificial run.
        var problems = new List<string>();               // The remarks accumulate and do not interrupt.

        try
        {
            // The batch register: one batch marked as a skip on this platform.
            var manifestPath = Path.Combine(probeRoot, "batches.tsv");
            WriteProbeText(manifestPath, string.Join("\n",
                ManifestHeader,
                "01\tskipped\tИспорченная строка пропуска, заявляющая исполнение\tB.dll\tFullyQualifiedName~Example.Skipped\t1\tfalse\tlinux\tтолько для другой платформы") + "\n");

            // The journal: the state of a skip, but three passed tests are claimed along with three non-executed ones.
            // This passes the arithmetic, because the branch zeroes the passed and failed ones deliberately.
            var journalPath = Path.Combine(probeRoot, "journal.tsv");
            WriteProbeText(journalPath, string.Join("\n",
                JournalHeader,
                "01\tskipped\tИспорченная строка пропуска, заявляющая исполнение\t2026-11-12T00:00:00Z\t2026-11-12T00:00:01Z\t1\tSKIPPED_PLATFORM\t0\t3\t3\t0\t3\t\tlinux\tтолько для другой платформы\tfalse") + "\n");

            // The summarizer is launched with the flag: the refusal must not be removed here either.
            var run = RunSummarizer(repositoryRoot, probeRoot, manifestPath, "-AllowIncomplete");

            // The written summary is read from disk.
            var summaryPath = Path.Combine(probeRoot, "summary.md");
            var summary = File.Exists(summaryPath)
                ? File.ReadAllText(summaryPath).Replace("\r\n", "\n")
                : "СВОДКА НЕ ЗАПИСАНА";

            // The observation is saved before the assertions.
            SaveChildProcessObservation(
                repositoryRoot, probeRoot, manifestPath, "испорченная строка пропуска без файла результатов",
                run, summaryPath, summary);

            // Without a summary there is nothing to check.
            Assert.True(File.Exists(summaryPath), "СВОДКА НЕ ЗАПИСАНА: " + run.StandardError);

            // CONDITION 1. The count of those claimed as executed is read from the journal and not hard-coded as zero.
            Check(problems,
                summary.Contains("без сырого подтверждения (NOT_PROVEN_RAW): 3\n", StringComparison.Ordinal),
                "счёт заявленных исполненными у испорченного пропуска не равен трём: он зашит нулём"
                    + " и новый счётчик говорит о строке неправду");

            // CONDITION 2. The corrupted line is named aloud by a separate warning.
            Check(problems,
                summary.Contains("- NOT_PROVEN_RAW: батч skipped помечен пропуском на этой платформе, но журнал заявляет исполненными 3 проверок", StringComparison.Ordinal),
                "испорченная строка пропуска не названа предупреждением с именем пакета и числом");

            // CONDITION 3. The batch does not count as read and confirmed.
            Check(problems,
                summary.Contains("- Батчей с прочитанным и подтверждённым результатом: 0\n", StringComparison.Ordinal),
                "испорченный пропуск посчитан подтверждённым");

            // CONDITION 4. The outer outcome of the process is not zero, despite the flag.
            Check(problems, run.ExitCode != 0,
                "испорченный пропуск дал нулевой код возврата, то есть прошёл молча");

            // CONDITION 5. The conditional line about unproven completeness is printed.
            Check(problems,
                summary.Contains("Подтверждённой полнотой этот итог НЕ является", StringComparison.Ordinal),
                "условная строка о недоказанной полноте на испорченном пропуске не напечатана");

            // All the remarks are presented at once.
            AssertNoProblems(problems, "ИСПОРЧЕННЫЙ ПЛАТФОРМЕННЫЙ ПРОПУСК ПРОШЁЛ МОЛЧА");
        }
        finally
        {
            DeleteProbe(probeRoot); // The check's own directory of the artificial run is removed whole.
        }
    }

    [Fact]
    // A corrupted verified empty group that claims execution does not pass silently either.
    //
    // What trouble this closes. The repair of the origin was applied to the platform skip and
    // NOT applied to its sister branch, the verified empty remaining group. That branch
    // built the counter by a call without a single argument, that is, it did not look into the journal line
    // at all. So a line with the state "verified empty" that claimed three as passed gave
    // zero unproven ones, got among the confirmed ones, did not print a warning and returned zero.
    // Silently. This is the same class as the corrupted platform skip, and symmetry obliges.
    //
    // Why the total count of this branch is still not read. The state asserts emptiness;
    // reading the claimed total count would drag the lie right into the total. The lie is caught by the count of those claimed
    // as executed and not by the arithmetic, so not one journal number gets from here into the total,
    // and the source of the numbers stays NONE truthfully.
    public void CorruptedEmptyVerifiedGroupClaimingExecutedRowsIsNamedAndRefused()
    {
        var repositoryRoot = RepositoryRoot();           // The root of the project's working copy.
        var probeRoot = FreshProbeRoot(repositoryRoot);   // The check's own directory of the artificial run.
        var problems = new List<string>();               // The remarks accumulate and do not interrupt.

        try
        {
            // The batch register: one batch marked as a verified empty remaining group.
            var manifestPath = Path.Combine(probeRoot, "batches.tsv");
            WriteProbeText(manifestPath, string.Join("\n",
                ManifestHeader,
                "01\tempty\tИспорченная пустая группа, заявляющая исполнение\tC.dll\tFullyQualifiedName~Example.Empty\t1\tfalse\tany\tr02-probe") + "\n");

            // The journal: the state of verified emptiness, but three passed tests are claimed.
            // An empty group has no results file by design, the path of the result is empty.
            var journalPath = Path.Combine(probeRoot, "journal.tsv");
            WriteProbeText(journalPath, string.Join("\n",
                JournalHeader,
                "01\tempty\tИспорченная пустая группа, заявляющая исполнение\t2026-11-12T00:00:00Z\t2026-11-12T00:00:01Z\t1\tEMPTY_VERIFIED\t0\t3\t3\t0\t0\t\tany\tr02-probe\tfalse") + "\n");

            // The summarizer is launched with the flag: the refusal must not be removed here either.
            var run = RunSummarizer(repositoryRoot, probeRoot, manifestPath, "-AllowIncomplete");

            // The written summary is read from disk.
            var summaryPath = Path.Combine(probeRoot, "summary.md");
            var summary = File.Exists(summaryPath)
                ? File.ReadAllText(summaryPath).Replace("\r\n", "\n")
                : "СВОДКА НЕ ЗАПИСАНА";

            // The observation is saved before the assertions.
            SaveChildProcessObservation(
                repositoryRoot, probeRoot, manifestPath,
                "испорченная подтверждённо пустая группа без файла результатов",
                run, summaryPath, summary);

            // Without a summary there is nothing to check.
            Assert.True(File.Exists(summaryPath), "СВОДКА НЕ ЗАПИСАНА: " + run.StandardError);

            // CONDITION 1. The count of those claimed as executed is read from the journal and equals three.
            Check(problems,
                summary.Contains("без сырого подтверждения (NOT_PROVEN_RAW): 3\n", StringComparison.Ordinal),
                "счёт заявленных исполненными у испорченной пустой группы не равен трём:"
                    + " ветвь не смотрит в журнальную строку и говорит о ней неправду");

            // CONDITION 2. The corrupted line is named aloud with the name of the batch and the number.
            Check(problems,
                summary.Contains("- NOT_PROVEN_RAW: батч empty помечен подтверждённо пустым, но журнал заявляет исполненными 3 проверок", StringComparison.Ordinal),
                "испорченная пустая группа не названа предупреждением с именем пакета и числом");

            // CONDITION 3. The batch does not count as read and confirmed.
            Check(problems,
                summary.Contains("- Батчей с прочитанным и подтверждённым результатом: 0\n", StringComparison.Ordinal),
                "испорченная пустая группа посчитана подтверждённой");

            // CONDITION 4. The outer outcome of the process is not zero, despite the flag.
            Check(problems, run.ExitCode != 0,
                "испорченная пустая группа дала нулевой код возврата, то есть прошла молча");

            // CONDITION 5. The conditional line about unproven completeness is printed.
            Check(problems,
                summary.Contains("Подтверждённой полнотой этот итог НЕ является", StringComparison.Ordinal),
                "условная строка о недоказанной полноте на испорченной пустой группе не напечатана");

            // CONDITION 6. The claimed total count is NOT imported into the total: emptiness stayed emptiness.
            //
            // This is the reverse side of the chosen route: the lie must be caught by the count of those claimed
            // as executed and not by the arithmetic, so the three claimed lines do not get into the total.
            //
            // AN HONEST RESERVATION ABOUT THE ACCOUNTING: this condition would have passed on the published code too, where the total
            // count in this branch was zeroed anyway. This is a guard of the chosen route and not
            // a refuter of the former behaviour.
            Check(problems,
                summary.Contains("- Всего строк результата: 0\n", StringComparison.Ordinal),
                "заявленный общий счёт импортирован в итог, то есть ложь втащена в сводку");

            // CONDITION 7. The two lines about journal numbers are compared WHOLE, from the beginning of the line.
            //
            // Why precisely whole and precisely as a pair. All the other literals begin inside the
            // line with the words "без сырого подтверждения" ("without raw confirmation"), so a return of the prefix "из них" ("of them")
            // would not be caught by a single check. And this case is the only one where such a return prints
            // a self-contradiction: "из них 0" ("of them 0") above and "из них исполненными 3" ("of them executed 3") below, that is, three
            // out of zero. Comparing the pair of lines from their beginning fixes the wording by an observation and not
            // by the attentiveness of the next reader.
            Check(problems,
                summary.Contains(
                    "- Из них заявлено журналом без сырого файла результатов: 0\n"
                        + "- Заявлено ИСПОЛНЕННЫМИ без сырого подтверждения (NOT_PROVEN_RAW): 3\n",
                    StringComparison.Ordinal),
                "пара строк о журнальных числах не совпала целиком: либо вернулась приставка «из"
                    + " них» у строки об исполненных, либо изменился порядок или текст строк");

            // CONDITION 8. The source is named by the value "none": there is really not a single number in the total.
            Check(problems,
                summary.Contains("- Происхождение чисел: NONE (", StringComparison.Ordinal),
                "источник чисел не назван значением NONE, хотя в итог не попало ни одного числа");

            // CONDITION 9. This value is explained in the legend and not left without an explanation.
            //
            // This is the only condition of the sixth check that WOULD HAVE FAILED on the published code:
            // there the legend named three values, while a fourth one was printed.
            Check(problems,
                summary.Contains("NONE — в итоге нет ни одного числа", StringComparison.Ordinal),
                "значение NONE печатается, но в легенде не расшифровано");

            // All the remarks are presented at once.
            AssertNoProblems(problems, "ИСПОРЧЕННАЯ ПУСТАЯ ГРУППА ПРОШЛА МОЛЧА");
        }
        finally
        {
            DeleteProbe(probeRoot); // The check's own directory of the artificial run is removed whole.
        }
    }

    [Fact]
    // A portion that claims execution without a readable results file does not become completeness either.
    //
    // Why this check. A big batch can be split into small portions, and then its numbers
    // are gathered not from one results file but from the journal of the portions. The branch of the portions labels
    // the journal numbers and prints a warning, but it had no check of ITS OWN: this was
    // the last place where "a journal number does not make a batch complete" held without an observation and
    // was proven only by reading the code.
    //
    // What is NOT checked here: the logic of splitting into portions itself and the choice of a portion's latest attempt.
    // Exactly one thing is checked here: that execution claimed by a portion without a readable
    // results file is called by its own name and does not turn into confirmed completeness.
    public void LeafClaimingExecutedRowsWithoutRawResultsIsNamedAndRefused()
    {
        var repositoryRoot = RepositoryRoot();           // The root of the project's working copy.
        var probeRoot = FreshProbeRoot(repositoryRoot);   // The check's own directory of the artificial run.
        var problems = new List<string>();               // The remarks accumulate and do not interrupt.

        try
        {
            // The batch register: one batch that was split into small portions.
            var manifestPath = Path.Combine(probeRoot, "batches.tsv");
            WriteProbeText(manifestPath, string.Join("\n",
                ManifestHeader,
                "01\talpha\tПакет, делившийся на маленькие порции\tA.dll\tFullyQualifiedName~Example.Alpha\t1\ttrue\tany\tr02-probe") + "\n");

            // The journal of the portions: one portion claims two executed tests and does NOT leave a
            // results file: its result path field is empty.
            var leafJournalPath = Path.Combine(probeRoot, "batch-01-alpha", "leaf-journal.tsv");
            WriteProbeText(leafJournalPath, string.Join("\n",
                "leaf_id\tbatch_id\tstarted_utc\tfinished_utc\tseconds\tstate\texit_code\ttotal\tpassed\tfailed\tnot_executed\tresult_path\tmethod_count\testimated_rows\tfilter",
                "leaf-001\talpha\t2026-11-12T00:00:00Z\t2026-11-12T00:00:02Z\t2\tLEAF_TIMED_OUT\t124\t2\t2\t0\t0\t\t2\t2\tFullyQualifiedName=Example.Alpha.Hangs") + "\n");

            // The run journal refers to the journal of the portions and declares the batch completed.
            var journalPath = Path.Combine(probeRoot, "journal.tsv");
            WriteProbeText(journalPath, string.Join("\n",
                JournalHeader,
                "01\talpha\tПакет, делившийся на маленькие порции\t2026-11-12T00:00:00Z\t2026-11-12T00:00:02Z\t2\tCOMPLETED_GREEN\t0\t2\t2\t0\t0\t"
                    + leafJournalPath + "\tany\tr02-probe\ttrue") + "\n");

            // The summarizer is launched with the flag: the refusal must not be removed here either.
            var run = RunSummarizer(repositoryRoot, probeRoot, manifestPath, "-AllowIncomplete");

            // The written summary is read from disk.
            var summaryPath = Path.Combine(probeRoot, "summary.md");
            var summary = File.Exists(summaryPath)
                ? File.ReadAllText(summaryPath).Replace("\r\n", "\n")
                : "СВОДКА НЕ ЗАПИСАНА";

            // The observation is saved before the assertions.
            SaveChildProcessObservation(
                repositoryRoot, probeRoot, manifestPath,
                "порция без читаемого файла результатов: " + leafJournalPath,
                run, summaryPath, summary);

            // Without a summary there is nothing to check.
            Assert.True(File.Exists(summaryPath), "СВОДКА НЕ ЗАПИСАНА: " + run.StandardError);

            // CONDITION 1. The count of those claimed as executed equals two, read from the journal of the portions.
            Check(problems,
                summary.Contains("без сырого подтверждения (NOT_PROVEN_RAW): 2\n", StringComparison.Ordinal),
                "счёт заявленных исполненными у порции без файла результатов не равен двум");

            // CONDITION 2. The warning names the portion, the batch and the number.
            Check(problems,
                summary.Contains("- NOT_PROVEN_RAW: порция leaf-001 батча alpha заявляет исполненными 2 проверок", StringComparison.Ordinal),
                "предупреждения с именем порции, именем пакета и числом в сводке нет");

            // CONDITION 3. The batch does not count as read and confirmed.
            Check(problems,
                summary.Contains("- Батчей с прочитанным и подтверждённым результатом: 0\n", StringComparison.Ordinal),
                "пакет с порцией без файла результатов посчитан подтверждённым");

            // CONDITION 4. The outer outcome of the process is not zero, despite the flag.
            Check(problems, run.ExitCode != 0,
                "пакет с порцией без файла результатов дал нулевой код возврата, то есть прошёл молча");

            // CONDITION 5. The source of the numbers is named as the journal: they came from the journal of the portions.
            Check(problems,
                summary.Contains("- Происхождение чисел: JOURNAL_ONLY (", StringComparison.Ordinal),
                "источник чисел порции не назван значением JOURNAL_ONLY");

            // CONDITION 6. The conditional line about unproven completeness is printed.
            Check(problems,
                summary.Contains("Подтверждённой полнотой этот итог НЕ является", StringComparison.Ordinal),
                "условная строка о недоказанной полноте на порции без файла результатов не напечатана");

            // All the remarks are presented at once.
            AssertNoProblems(problems, "ПОРЦИЯ БЕЗ СЫРОГО ФАЙЛА ВЫДАНА ЗА ПОЛНОТУ");
        }
        finally
        {
            DeleteProbe(probeRoot); // The check's own directory of the artificial run is removed whole.
        }
    }

    [Fact]
    // The reverse side of the branch of the portions: portions with real results files give a raw source.
    //
    // Why this check is needed. In the batch branch both sides of the invariant are covered by an observation:
    // the proven run and the unproven one. In the branch of the portions only the unproven side was covered.
    // The proven one rested on reading the code and on the summarizer's built-in self-check, where a portion with
    // a timeout claims zero executed ones, that is, there too the green path of a portion with a real
    // results file was not observed separately.
    //
    // Why this is a negative control and not a repair. This path already works: the branch of the portions
    // reads a real results file by the same parsing as the batch branch. The check closes a
    // gap of OBSERVATION and protects the path from a future breakage: without it the strictness added for the sake of
    // unproven numbers could one day begin to punish proven portions too.
    public void ProvenLeavesWithRawResultFilesNameTrxProvenanceAndClaimNoUnprovenRows()
    {
        var repositoryRoot = RepositoryRoot();           // The root of the project's working copy.
        var probeRoot = FreshProbeRoot(repositoryRoot);   // The check's own directory of the artificial run.
        var problems = new List<string>();               // The remarks accumulate and do not interrupt.

        try
        {
            // The batch register: one batch that was split into small portions.
            var manifestPath = Path.Combine(probeRoot, "batches.tsv");
            WriteProbeText(manifestPath, string.Join("\n",
                ManifestHeader,
                "01\talpha\tПакет из двух доказанных порций\tA.dll\tFullyQualifiedName~Example.Alpha\t1\ttrue\tany\tr02-probe") + "\n");

            // Two portions, and EACH has its own real results file with one passed test.
            var firstLeafResultPath = Path.Combine(probeRoot, "batch-01-alpha", "leaf-001", "result.trx");
            var secondLeafResultPath = Path.Combine(probeRoot, "batch-01-alpha", "leaf-002", "result.trx");
            WriteProvenResultFile(firstLeafResultPath, "First");
            WriteProvenResultFile(secondLeafResultPath, "Second");

            // The journal of the portions refers to both existing results files.
            var leafJournalPath = Path.Combine(probeRoot, "batch-01-alpha", "leaf-journal.tsv");
            WriteProbeText(leafJournalPath, string.Join("\n",
                "leaf_id\tbatch_id\tstarted_utc\tfinished_utc\tseconds\tstate\texit_code\ttotal\tpassed\tfailed\tnot_executed\tresult_path\tmethod_count\testimated_rows\tfilter",
                "leaf-001\talpha\t2026-11-12T00:00:00Z\t2026-11-12T00:00:01Z\t1\tLEAF_COMPLETED_GREEN\t0\t1\t1\t0\t0\t"
                    + firstLeafResultPath + "\t1\t1\tFullyQualifiedName=Example.Alpha.OneFirst",
                "leaf-002\talpha\t2026-11-12T00:00:01Z\t2026-11-12T00:00:02Z\t1\tLEAF_COMPLETED_GREEN\t0\t1\t1\t0\t0\t"
                    + secondLeafResultPath + "\t1\t1\tFullyQualifiedName=Example.Alpha.OneSecond") + "\n");

            // The run journal refers to the journal of the portions and declares the batch completed.
            var journalPath = Path.Combine(probeRoot, "journal.tsv");
            WriteProbeText(journalPath, string.Join("\n",
                JournalHeader,
                "01\talpha\tПакет из двух доказанных порций\t2026-11-12T00:00:00Z\t2026-11-12T00:00:02Z\t2\tCOMPLETED_GREEN\t0\t2\t2\t0\t0\t"
                    + leafJournalPath + "\tany\tr02-probe\ttrue") + "\n");

            // The summarizer is launched as a real child process, without the flag: there is nothing to refuse for.
            var run = RunSummarizer(repositoryRoot, probeRoot, manifestPath);

            // The written summary is read from disk.
            var summaryPath = Path.Combine(probeRoot, "summary.md");
            var summary = File.Exists(summaryPath)
                ? File.ReadAllText(summaryPath).Replace("\r\n", "\n")
                : "СВОДКА НЕ ЗАПИСАНА";

            // The observation is saved before the assertions.
            SaveChildProcessObservation(
                repositoryRoot, probeRoot, manifestPath,
                "две доказанные порции: " + firstLeafResultPath + " и " + secondLeafResultPath,
                run, summaryPath, summary);

            // Without a summary there is nothing to check.
            Assert.True(File.Exists(summaryPath), "СВОДКА НЕ ЗАПИСАНА: " + run.StandardError);

            // CONDITION 1. The source is named raw: both numbers are read from results files.
            Check(problems,
                summary.Contains("- Происхождение чисел: TRX (", StringComparison.Ordinal),
                "на доказанных порциях источник чисел не назван значением TRX");

            // CONDITION 2. There are no journal numbers at all.
            Check(problems,
                summary.Contains("- Из них заявлено журналом без сырого файла результатов: 0\n", StringComparison.Ordinal),
                "на доказанных порциях журнальный счёт не равен нулю");

            // CONDITION 3. There are no unproven ones claimed as executed at all.
            Check(problems,
                summary.Contains("без сырого подтверждения (NOT_PROVEN_RAW): 0\n", StringComparison.Ordinal),
                "на доказанных порциях счёт недоказанных исполненных не равен нулю");

            // CONDITION 4. There is NO conditional line about unproven completeness: there must be no false refusal.
            Check(problems,
                !summary.Contains("Подтверждённой полнотой этот итог НЕ является", StringComparison.Ordinal),
                "доказанные порции объявлены недоказанной полнотой, то есть отказ ложный");

            // CONDITION 5. The batch is counted as read and confirmed.
            Check(problems,
                summary.Contains("- Батчей с прочитанным и подтверждённым результатом: 1\n", StringComparison.Ordinal),
                "пакет из доказанных порций не посчитан подтверждённым");

            // CONDITION 6. Both result lines added up from the two files and were not lost.
            Check(problems,
                summary.Contains("- Всего строк результата: 2\n", StringComparison.Ordinal)
                    && summary.Contains("- Прошло: 2\n", StringComparison.Ordinal),
                "строки результата двух доказанных порций не сложились в два прохождения");

            // CONDITION 7. The outer outcome of the process is a success: there is nothing to refuse for here.
            Check(problems, run.ExitCode == 0,
                "на доказанных порциях настоящий код возврата не ноль, то есть отказ ложный");

            // All the remarks are presented at once.
            AssertNoProblems(problems, "ДОКАЗАННЫЕ ПОРЦИИ НАЗВАНЫ НЕДОКАЗАННЫМИ");
        }
        finally
        {
            DeleteProbe(probeRoot); // The check's own directory of the artificial run is removed whole.
        }
    }
}
