// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

// A CHECK OF EXCLUSIVE OWNERSHIP OF AN ATTEMPT. Exactly one property of the evidence sink
// is checked here: the attempt directory has a single owner, it is claimed BEFORE the data preparation
// and training, and someone else's attempt or an interrupted attempt cannot be overwritten.
//
// What trouble this closes, in human words. Formerly the sink asked only one question:
// does the repository track files inside the assigned directory. If it does not, the directory
// was considered free. But "the repository does not know about it" and "it is free" are different things. Another
// run of the same experiment may be writing into such a directory right now, and then two runs put their
// bytes into one address. Or an interrupted attempt that nobody completed may lie in it, and
// the next run silently overwrites it. After that it is impossible to say which run left which bytes,
// that is, the evidence of the experiment is lost.
//
// How these checks differ from the published-state checks. The published-state checks in the neighbouring
// file rest on a question to the repository and protect observations already submitted. What is protected here
// is a directory about which the repository knows nothing yet: the protection is given by the atomic creation of
// the ownership marker file, not by a question to the repository.
//
// What is NOT checked and not claimed here. Resistance to a power loss: if the machine is switched off
// in the middle of writing, the file system may leave the directory in any intermediate state. Such a
// guarantee requires a separate protocol of durable commitment and is not promised by this repair. Also,
// there is not a single training call here: all the scenarios are structural, and the counter of training calls
// proves this directly.
public sealed class ExperimentAttemptOwnershipTests
{
    // The published attempt of the warm start experiment: its bytes must stay unchanged.
    private const string PublishedAttemptRelativePath =
        "experiments-v2/RP01-MICRO/P4901/results/attempt-0003";

    // The root of the working copy is found by climbing from the test build directory to the rules file.
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        return directory!.FullName;
    }

    // A fresh attempt directory that does not exist yet: it lies in the ignored test results.
    private static string FreshProbeDirectory(string root)
        => Path.Combine(
            root, "Tests", "TestResults", "f03-attempt-ownership-probe",
            Guid.NewGuid().ToString("N"), "attempt-0001");

    // The unique parent of the attempt directory: it is what is cleaned up as a whole after the check.
    private static string ProbeParent(string probeDirectory)
        => Directory.GetParent(probeDirectory)!.FullName;

    // Cleaning up the check's own directory: it does not touch the primary evidence of the experiment.
    private static void DeleteProbe(string? directory)
    {
        if (directory is null) return;
        try { Directory.Delete(directory, recursive: true); } catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // The fingerprints of all the files of a directory: they prove that someone else's bytes are unchanged.
    private static Dictionary<string, string> HashDirectory(string directory)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(directory, file).Replace('\\', '/');
            result[relative] = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant();
        }

        return result;
    }

    // A comparison of the fingerprints before and after: not a single file changed, disappeared or was added.
    private static void AssertSameBytes(
        Dictionary<string, string> before, Dictionary<string, string> after, string what)
    {
        Assert.Equal(before.Count, after.Count);
        foreach (var pair in before)
        {
            Assert.True(after.ContainsKey(pair.Key), what + ": файл исчез — " + pair.Key);
            Assert.Equal(pair.Value, after[pair.Key]);
        }
    }

    // Reads a mandatory text field of the ownership marker and rejects its absence or emptiness.
    private static string ReadMarkerText(JsonNode? marker, string field)
    {
        // The absence of the field is named directly: the linking field must be in the marker.
        var node = marker?[field];
        Assert.True(node is not null, "связывающее поле маркера отсутствует: " + field);

        // The value is taken as text: all the linking fields of the marker are text fields.
        var value = node!.GetValue<string>();

        // An empty linking field links nothing and is therefore considered a failure.
        Assert.False(string.IsNullOrWhiteSpace(value), "связывающее поле маркера пусто: " + field);

        // The checked value is returned to the calling check.
        return value;
    }

    // Returns the value of an environment variable or the documented default value.
    //
    // Why this is needed for meaningfulness. The sink takes the build intent, project and test filter fields
    // from the environment of the same process. So the expectation is computed here by the same rule, and
    // the check asserts not "the field is not empty" but "the field carries exactly the circumstances of this launch".
    private static string EnvironmentOrNotSet(string name)
        // These three circumstance fields have one default value, the documented "не задано" ("not set").
        => EnvironmentOrFallback(name, "не задано");

    // Returns the value of an environment variable or the named default value.
    //
    // Why there is a separate helper next to the previous one. The sink has one fallback rule: an empty or
    // absent variable is replaced with the default value. The default value itself differs
    // between the fields: for the three circumstance fields it is the phrase "не задано" ("not set"), and for the source
    // field it is the path of the assigned directory inside the repository. That is why the fallback rule lives here in one
    // place, and the expectation of no environment field diverges from the sink's contract.
    private static string EnvironmentOrFallback(string name, string fallback)
    {
        // The variable is read from the environment of this process, the same one the sink reads.
        var value = Environment.GetEnvironmentVariable(name);

        // An empty or absent variable means the named default value.
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    /// <summary>A counter of reaching the training step: it proves that a loser did not get to it.</summary>
    //
    // Why there is a counter here and not real training. All the scenarios of this file are structural: they
    // check the ownership of the directory, not the quality of training. There is no real trainer here at all,
    // so there are zero real training calls in this file in all the scenarios. The counter stands exactly
    // where a real run would start preparing the data and training the model, and shows
    // that a losing run does not get to this place: the ownership is claimed earlier.
    //
    // Why a counter is needed at all. Without it "the loser did not train" would be an assertion without
    // an instrument: in a race the winner must reach this step, otherwise the instrument measures nothing. So
    // the winner's counter equals one (a positive control of the instrument), and each loser's counter
    // strictly zero (the property being checked).
    private sealed class CountingLessonRecorder
    {
        private int _calls;

        /// <summary>How many times the run reached the training step; there was no real training.</summary>
        public int TrainingStepsReached => Volatile.Read(ref _calls);

        /// <summary>Marks that the training step is reached: the real trainer is not called.</summary>
        /// <param name="lesson">The lesson text; it is needed only for the readability of the report.</param>
        public void MarkTrainingStepReached(string lesson)
        {
            Assert.False(string.IsNullOrWhiteSpace(lesson));
            Interlocked.Increment(ref _calls);
        }
    }

    // One run: first the ownership claim, and only then the training call: exactly this order
    // is checked. If the claim is refused, no training call happens at all.
    private static ExperimentEvidenceSink OwnThenTrain(
        CountingLessonRecorder recorder,
        string root,
        string declared,
        PublishedEvidencePolicy policy)
    {
        var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared, policy);
        recorder.MarkTrainingStepReached("учебный шаг после захвата владения");
        return sink;
    }

    [Fact]
    // Two simultaneous runs ask for one address: exactly one gets the ownership, the other does not train.
    public void TwoConcurrentRunsRequestOneAddressAndOnlyOneOwnsItWhileLosersNeverTrain()
    {
        var root = RepositoryRoot();
        var declared = FreshProbeDirectory(root);
        var parent = ProbeParent(declared);

        // Eight runs start from one point so that the race for the directory is real.
        const int runners = 8;

        // The counters and outcomes are prepared in advance: a thread goes straight into the race and creates nothing.
        var recorders = new CountingLessonRecorder[runners];
        for (var index = 0; index < runners; index++) recorders[index] = new CountingLessonRecorder();

        var sinks = new ExperimentEvidenceSink?[runners];
        var refusals = new Exception?[runners];

        try
        {
            // Separate real threads, not pool tasks: otherwise the eight participants may not
            // all be alive at the same time, and the common starting point will never open.
            using var startTogether = new Barrier(runners);
            var threads = new Thread[runners];

            for (var index = 0; index < runners; index++)
            {
                var own = index; // A copy of the number for the thread's closure.
                threads[own] = new Thread(() =>
                {
                    // All eight threads wait for each other and start together.
                    startTogether.SignalAndWait(TimeSpan.FromSeconds(30));

                    try
                    {
                        // The refusal policy: a loser must see a visible exception.
                        sinks[own] = OwnThenTrain(
                            recorders[own], root, declared, PublishedEvidencePolicy.RefuseToWrite);
                    }
                    catch (ExperimentAttemptOwnershipRefusedException refusal)
                    {
                        refusals[own] = refusal;
                    }
                })
                { IsBackground = true };
            }

            // The race is started and carried to the end with a bounded wait.
            foreach (var thread in threads) thread.Start();
            foreach (var thread in threads)
                Assert.True(thread.Join(TimeSpan.FromSeconds(60)), "участник гонки не завершился");

            // Exactly one run got the ownership: this is the exclusivity of the claim.
            var winners = sinks.Count(sink => sink is not null);
            Assert.Equal(1, winners);

            // The other seven got a visible refusal, not a silent "wrote nothing".
            Assert.Equal(runners - 1, refusals.Count(error => error is not null));

            // The winner owns precisely the assigned directory, and the ownership marker is in it.
            var winner = sinks.Single(sink => sink is not null)!;
            Assert.Equal(Path.GetFullPath(declared), winner.WriteRoot);
            Assert.False(winner.RedirectedFromDeclaredDirectory);
            Assert.True(File.Exists(winner.AttemptOwnerMarkerPath), "маркер владения не создан");

            // The main requirement: no losing run reached the training step.
            for (var index = 0; index < runners; index++)
            {
                if (sinks[index] is not null) continue;
                Assert.Equal(0, recorders[index].TrainingStepsReached);
            }

            // A positive control of the instrument: exactly one run, the winner, reached the training step.
            // Without this line the zero counters of the losers would prove nothing: the instrument could
            // simply not work. There is no real trainer here, so there are zero real training
            // calls in this scenario.
            Assert.Equal(1, recorders.Sum(probe => probe.TrainingStepsReached));

            // And the losers did not write a single file: only the winner's marker is in the directory.
            var files = Directory.GetFiles(declared, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetFileName(path))
                .ToArray();
            Assert.Equal(new[] { ExperimentEvidenceSink.AttemptOwnerMarkerFileName }, files);

            // The refusal names the exact path and a human reason, not only an error code.
            var message = refusals.First(error => error is not null)!.Message;
            Assert.Contains("ОТКЛОНЕНА", message, StringComparison.Ordinal);
            Assert.Contains(Path.GetFullPath(declared), message, StringComparison.Ordinal);
            Assert.Contains("прогон", message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteProbe(parent);
        }
    }

    [Fact]
    // An existing directory tracked by the repository: the former decision and the former messages are intact.
    public void ExistingRepositoryTrackedDirectoryKeepsItsAcceptedRefusalAndRedirectBehaviour()
    {
        var root = RepositoryRoot();
        var published = Path.Combine(root, PublishedAttemptRelativePath.Replace('/', Path.DirectorySeparatorChar));

        // Without a published attempt this check has no subject, and this is an honest refusal.
        Assert.True(Directory.Exists(published), "ОПУБЛИКОВАННАЯ ПОПЫТКА ОТСУТСТВУЕТ: " + published);

        // The verdict on being published is still taken from the repository itself.
        Assert.True(
            ExperimentEvidenceSink.IsPublishedEvidenceDirectory(root, published, out var reason),
            "каталог опубликованной попытки не признан опубликованным: " + reason);

        var recorder = new CountingLessonRecorder();
        string? redirectRoot = null;

        try
        {
            // The refusal policy must give the former exception of the former type with the former words.
            var refusal = Assert.Throws<PublishedEvidenceWriteRefusedException>(() =>
                ExperimentEvidenceSink.ForDeclaredDirectory(
                    root, published, PublishedEvidencePolicy.RefuseToWrite));
            Assert.Contains("ОТКЛОНЕНА", refusal.Message, StringComparison.Ordinal);
            Assert.Contains(published, refusal.Message, StringComparison.Ordinal);
            Assert.Contains("отслеживает", refusal.Message, StringComparison.Ordinal);

            // The redirect policy must lead the run away precisely because the directory is published.
            var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, published);
            redirectRoot = sink.WriteRoot;
            Assert.True(sink.RedirectedFromPublishedEvidence, "прогон не уведён из опубликованной попытки");
            Assert.False(sink.RedirectedFromOccupiedAttempt, "причина ухода подменена занятостью");
            Assert.StartsWith(
                Path.Combine(root, "Tests", "TestResults"), sink.WriteRoot, StringComparison.Ordinal);
            Assert.Contains("ПРОВЕРОЧНЫЙ ПРОГОН", sink.Notice, StringComparison.Ordinal);
        }
        finally
        {
            DeleteProbe(redirectRoot);
        }

        // A structural scenario: there was not a single training call here.
        Assert.Equal(0, recorder.TrainingStepsReached);
    }

    [Fact]
    // An existing untracked non-empty directory without a marker is not overwritten.
    public void ExistingUntrackedNonEmptyDirectoryWithoutOwnerMarkerIsNeverOverwritten()
    {
        var root = RepositoryRoot();
        var declared = FreshProbeDirectory(root);
        var parent = ProbeParent(declared);
        var recorder = new CountingLessonRecorder();
        string? redirectRoot = null;

        try
        {
            // This depicts an attempt started by code without an ownership claim: there are files, there is no marker.
            Directory.CreateDirectory(declared);
            File.WriteAllText(
                Path.Combine(declared, "наблюдение-прошлого-прогона.json"),
                "{\"стадия\":\"обучение\",\"строк\":40}\n",
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            // The repository does not track this directory: the former question answers "free".
            Assert.False(
                ExperimentEvidenceSink.IsPublishedEvidenceDirectory(root, declared, out var verdict),
                "каталог испытаний ошибочно признан опубликованным: " + verdict);

            // A snapshot of someone else's bytes before any actions of this run.
            var before = HashDirectory(declared);
            Assert.NotEmpty(before);

            // The refusal policy must name precisely that the directory is occupied, not that it is published.
            var refusal = Assert.Throws<ExperimentAttemptOwnershipRefusedException>(() =>
                OwnThenTrain(recorder, root, declared, PublishedEvidencePolicy.RefuseToWrite));
            Assert.Contains("непустой и без маркера владения", refusal.Message, StringComparison.Ordinal);
            Assert.Contains(Path.GetFullPath(declared), refusal.Message, StringComparison.Ordinal);

            // The refusal happened before the data preparation: zero training calls.
            Assert.Equal(0, recorder.TrainingStepsReached);

            // The redirect policy must lead the run away and name the occupancy as the reason.
            var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared);
            redirectRoot = sink.WriteRoot;
            Assert.True(sink.RedirectedFromOccupiedAttempt, "прогон не уведён из занятого каталога");
            Assert.NotEqual(Path.GetFullPath(declared), sink.WriteRoot);
            Assert.Contains("КАТАЛОГ ПОПЫТКИ ЗАНЯТ", sink.Notice, StringComparison.Ordinal);

            // The redirected run really does write, and writes outside someone else's directory.
            var written = sink.WriteTextExactly("наблюдение-нового-прогона.json", "{}\n");
            Assert.True(File.Exists(written));
            Assert.False(written.StartsWith(Path.GetFullPath(declared), StringComparison.Ordinal));

            // Someone else's bytes did not change by a single byte.
            AssertSameBytes(before, HashDirectory(declared), "непустой каталог без маркера");
        }
        finally
        {
            DeleteProbe(redirectRoot);
            DeleteProbe(parent);
        }
    }

    [Fact]
    // An interrupted attempt: there is an ownership marker, there is no completion file, so overwriting is forbidden.
    public void InterruptedAttemptWithOwnerMarkerAndNoCompletionIsNeverOverwritten()
    {
        var root = RepositoryRoot();
        var declared = FreshProbeDirectory(root);
        var parent = ProbeParent(declared);
        var recorder = new CountingLessonRecorder();
        string? redirectRoot = null;

        try
        {
            // This depicts an interrupted run of someone else: its marker is in place, there is no completion.
            Directory.CreateDirectory(declared);
            File.WriteAllText(
                Path.Combine(declared, ExperimentEvidenceSink.AttemptOwnerMarkerFileName),
                "{\n  \"run_id\": \"run-прерванный-прогон-0001\"\n}\n",
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.WriteAllText(
                Path.Combine(declared, "частичное-наблюдение.json"),
                "{\"стадия\":3,\"итог\":null}\n",
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            // A snapshot of the bytes of the interrupted attempt before any actions of this run.
            var before = HashDirectory(declared);
            Assert.Equal(2, before.Count);

            // The refusal must name the owner and say directly that the attempt is interrupted.
            var refusal = Assert.Throws<ExperimentAttemptOwnershipRefusedException>(() =>
                OwnThenTrain(recorder, root, declared, PublishedEvidencePolicy.RefuseToWrite));
            Assert.Contains("run-прерванный-прогон-0001", refusal.Message, StringComparison.Ordinal);
            Assert.Contains("попытка прервана", refusal.Message, StringComparison.Ordinal);
            Assert.Equal(0, recorder.TrainingStepsReached);

            // The redirect policy leads the run away, and the interrupted attempt stays untouched.
            var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared);
            redirectRoot = sink.WriteRoot;
            Assert.True(sink.RedirectedFromOccupiedAttempt);
            sink.WriteTextExactly("наблюдение-нового-прогона.json", "{}\n");

            // The bytes of the interrupted attempt are intact.
            AssertSameBytes(before, HashDirectory(declared), "прерванная попытка");
        }
        finally
        {
            DeleteProbe(redirectRoot);
            DeleteProbe(parent);
        }
    }

    [Fact]
    // A completed attempt of someone else differs from an interrupted one in the words of the refusal and is not overwritten either.
    public void CompletedForeignAttemptIsNamedCompletedAndStillNotOverwritten()
    {
        var root = RepositoryRoot();
        var declared = FreshProbeDirectory(root);
        var parent = ProbeParent(declared);
        var recorder = new CountingLessonRecorder();

        try
        {
            // This depicts someone else's attempt that reached the end: there are both a marker and a completion.
            Directory.CreateDirectory(declared);
            var withoutByteOrderMark = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            File.WriteAllText(
                Path.Combine(declared, ExperimentEvidenceSink.AttemptOwnerMarkerFileName),
                "{\n  \"run_id\": \"run-завершённый-прогон-0002\"\n}\n", withoutByteOrderMark);
            File.WriteAllText(
                Path.Combine(declared, ExperimentEvidenceSink.AttemptCompletionFileName),
                "{\n  \"итог\": \"успех\"\n}\n", withoutByteOrderMark);

            var before = HashDirectory(declared);

            // The refusal must distinguish a completed attempt from an interrupted one: these are different events.
            var refusal = Assert.Throws<ExperimentAttemptOwnershipRefusedException>(() =>
                OwnThenTrain(recorder, root, declared, PublishedEvidencePolicy.RefuseToWrite));
            Assert.Contains("run-завершённый-прогон-0002", refusal.Message, StringComparison.Ordinal);
            Assert.Contains("попытка уже завершена", refusal.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("попытка прервана", refusal.Message, StringComparison.Ordinal);
            Assert.Equal(0, recorder.TrainingStepsReached);

            // The bytes of someone else's completed attempt are intact.
            AssertSameBytes(before, HashDirectory(declared), "завершённая чужая попытка");
        }
        finally
        {
            DeleteProbe(parent);
        }
    }

    [Fact]
    // A repeat after a refusal chooses a new run directory, while the former bytes stay intact.
    public void RepeatAfterRefusalPicksANewRunDirectoryAndLeavesTheEarlierBytesIntact()
    {
        var root = RepositoryRoot();
        var declared = FreshProbeDirectory(root);
        var parent = ProbeParent(declared);
        var recorder = new CountingLessonRecorder();
        string? repeatRoot = null;

        try
        {
            // The first run owns the assigned directory and honestly completes its attempt.
            var first = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared);
            Assert.False(first.RedirectedFromDeclaredDirectory);
            first.WriteTextExactly("наблюдение.json", "{\"прогон\":1}\n");
            first.CompleteAttempt("{\"итог\":\"успех\",\"прогон\":1}\n");

            // A snapshot of the bytes of the first attempt: they are what must stay unchanged.
            var before = HashDirectory(declared);

            // A repeat with the refusal policy gets a visible exception and trains nothing.
            Assert.Throws<ExperimentAttemptOwnershipRefusedException>(() =>
                OwnThenTrain(recorder, root, declared, PublishedEvidencePolicy.RefuseToWrite));
            Assert.Equal(0, recorder.TrainingStepsReached);

            // A repeat with the redirect policy gets a NEW run directory, not the former one.
            var repeat = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared);
            repeatRoot = repeat.WriteRoot;
            Assert.True(repeat.RedirectedFromOccupiedAttempt);
            Assert.NotEqual(first.WriteRoot, repeat.WriteRoot);
            Assert.StartsWith("run-", Path.GetFileName(repeat.WriteRoot), StringComparison.Ordinal);
            Assert.True(File.Exists(repeat.AttemptOwnerMarkerPath), "повтор не захватил новый каталог");

            // The repeat writes a file with the same name, but now in its own directory, not in someone else's.
            var written = repeat.WriteTextExactly("наблюдение.json", "{\"прогон\":2}\n");
            Assert.StartsWith(repeat.WriteRoot, written, StringComparison.Ordinal);

            // The bytes of the first attempt are intact.
            AssertSameBytes(before, HashDirectory(declared), "повтор после отказа");
        }
        finally
        {
            DeleteProbe(repeatRoot);
            DeleteProbe(parent);
        }
    }

    [Fact]
    // Going outside the write directory is rejected with a visible refusal both for a path and for a write.
    public void RelativePathLeadingOutsideTheWriteRootIsRefusedVisibly()
    {
        var root = RepositoryRoot();
        var declared = FreshProbeDirectory(root);
        var parent = ProbeParent(declared);
        var recorder = new CountingLessonRecorder();

        try
        {
            var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared);

            // A positive control: a legitimate nested name still works.
            var legal = sink.ResolvePath(Path.Combine("вложенный", "наблюдение.json"));
            Assert.StartsWith(sink.WriteRoot, legal, StringComparison.Ordinal);

            // Going one level up is rejected.
            var escapeUp = Assert.Throws<EvidencePathEscapesWriteRootException>(() =>
                sink.ResolvePath(Path.Combine("..", "чужая-попытка.json")));
            Assert.Contains("ВЫВОДИТ ЗА КАТАЛОГ ЗАПИСИ", escapeUp.Message, StringComparison.Ordinal);
            Assert.Contains(sink.WriteRoot, escapeUp.Message, StringComparison.Ordinal);

            // Going deep upwards is rejected too.
            Assert.Throws<EvidencePathEscapesWriteRootException>(() =>
                sink.ResolvePath(Path.Combine("..", "..", "..", "сбежавшее-наблюдение.json")));

            // An absolute path is rejected: it writes outside the directory of this run.
            Assert.Throws<EvidencePathEscapesWriteRootException>(() =>
                sink.ResolvePath(Path.Combine(root, "AGENTS.md")));

            // An empty file name cannot be evidence.
            Assert.Throws<EvidencePathEscapesWriteRootException>(() => sink.ResolvePath("   "));

            // The same boundary acts on the actual write too, not only on giving out the path.
            Assert.Throws<EvidencePathEscapesWriteRootException>(() =>
                sink.WriteTextExactly(Path.Combine("..", "чужая-запись.json"), "{}"));
            Assert.Throws<EvidencePathEscapesWriteRootException>(() =>
                sink.WriteBytesExactly(Path.Combine("..", "чужая-запись.bin"), new byte[] { 0x42 }));

            // Not a single file appeared outside the write directory.
            var strayUp = Path.Combine(ProbeParent(declared), "чужая-попытка.json");
            Assert.False(File.Exists(strayUp), "файл появился за каталогом записи: " + strayUp);

            // A structural scenario: zero training calls.
            Assert.Equal(0, recorder.TrainingStepsReached);
        }
        finally
        {
            DeleteProbe(parent);
        }
    }

    [Fact]
    // A single-write evidence file is not overwritten, and the final file is visible as a whole.
    public void SingleShotEvidenceFileIsNeitherOverwrittenNorLeftHalfVisible()
    {
        var root = RepositoryRoot();
        var declared = FreshProbeDirectory(root);
        var parent = ProbeParent(declared);

        try
        {
            var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared);

            // The first write passes and lands on disk with exact bytes.
            const string payload = "первая строка \r\nвторая строка\tи знак табуляции";
            var written = sink.WriteTextExactly("однократное.txt", payload);
            var expected = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(payload);
            Assert.Equal(expected, File.ReadAllBytes(written));

            // A second write of the same name must be visibly rejected, not overwrite the first one.
            var refusal = Assert.Throws<ExperimentAttemptOwnershipRefusedException>(() =>
                sink.WriteTextExactly("однократное.txt", "другие байты"));
            Assert.Contains("НЕ ЗАПИСАН", refusal.Message, StringComparison.Ordinal);
            Assert.Contains(written, refusal.Message, StringComparison.Ordinal);

            // The refusal names PRECISELY this event: the file already exists, not "the write is blocked".
            // The two events are separated in the text, so a human does not have to guess what to do next.
            Assert.Contains(
                "файл доказательства уже существует", refusal.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(
                "запись заблокирована правами", refusal.Message, StringComparison.Ordinal);

            // The bytes of the first write are intact: there was no overwriting.
            Assert.Equal(expected, File.ReadAllBytes(written));

            // The owner's interim status is a separate operation, and overwriting it is allowed.
            sink.WriteOwnerStatus("{\"стадия\":1}\n");
            var statusPath = sink.WriteOwnerStatus("{\"стадия\":2}\n");
            Assert.Contains("\"стадия\":2", File.ReadAllText(statusPath), StringComparison.Ordinal);

            // The appendable run journal is a separate operation too, and it grows.
            sink.AppendJournalLine("стадия 1 начата");
            var journalPath = sink.AppendJournalLine("стадия 2 начата");
            var journal = File.ReadAllLines(journalPath);
            Assert.Equal(new[] { "стадия 1 начата", "стадия 2 начата" }, journal);

            // No temporary files remain after a failed write: a reader does not see halves.
            var leftovers = Directory.GetFiles(sink.WriteRoot, "*", SearchOption.AllDirectories)
                .Where(path => path.Contains("частичная-запись", StringComparison.Ordinal))
                .ToArray();
            Assert.Empty(leftovers);
        }
        finally
        {
            DeleteProbe(parent);
        }
    }

    [Fact]
    // The ownership marker links the run with the write address and with the circumstances of the launch: all the fields are in place.
    //
    // What trouble this closes. The atomic creation of the marker is already proven by the neighbouring checks: it
    // answers the question "is the directory occupied or free". But the marker has a second job, which before
    // this check nobody asserted: it must ANSWER THE QUESTION "who exactly and under what
    // circumstances occupied this directory". If a linking field silently disappears or becomes empty,
    // the claim will go on working, while a human will stop understanding which launch left these bytes, and
    // there will be nothing left to link the attempt with the work order, the build and the test filter.
    //
    // Why the check asserts meaningfulness, not only presence. "The field exists and is not empty" would pass
    // even for a stub such as a space or the word "ok". So each field has its own expectation: the run
    // identifier is compared with the name the sink gave itself; both directories with full paths; the source
    // with a relative path inside the repository; the dirty tree flag with a closed set of three
    // values; the build intent, the project and the test filter with the environment of this process; the claim
    // time is parsed with the exact format and must lie close to the real moment; the process
    // number is precisely the number of the process that holds the directory.
    public void OwnerMarkerBindsTheRunToItsAddressAndCircumstancesInEveryBindingField()
    {
        var root = RepositoryRoot();              // The root of the working copy: the relative source is computed from it.
        var declared = FreshProbeDirectory(root); // A fresh attempt directory: precisely this run will claim it.
        var parent = ProbeParent(declared);       // The unique parent of the directory: it is cleaned up as a whole after the check.

        try
        {
            // The run claims a free directory, and the ownership marker appears inside it.
            var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared);

            // Without a claim of the assigned directory this check would have no subject.
            Assert.False(sink.RedirectedFromDeclaredDirectory, "прогон не захватил назначенный каталог");

            // The marker must lie on disk: its atomic creation is the claim itself.
            Assert.True(File.Exists(sink.AttemptOwnerMarkerPath), "маркер владения не создан");

            // The marker is parsed as JSON: an unreadable marker links the run with nothing.
            var marker = JsonNode.Parse(File.ReadAllText(sink.AttemptOwnerMarkerPath));
            Assert.True(marker is not null, "маркер владения не разбирается как JSON");

            // The linking field "run identifier": the marker named the same owner as the sink.
            Assert.Equal(sink.OwnerRunIdentifier, ReadMarkerText(marker, "run_id"));

            // The owner's identifier is not empty: by it a human finds the particular launch.
            Assert.False(string.IsNullOrWhiteSpace(sink.OwnerRunIdentifier), "приёмник не назвал владельца");

            // The linking field "assigned directory": a full path is recorded, not a relative fragment.
            Assert.Equal(Path.GetFullPath(declared), ReadMarkerText(marker, "declared_directory"));

            // The linking field "write directory": it matches the directory where the sink writes.
            Assert.Equal(sink.WriteRoot, ReadMarkerText(marker, "write_root"));

            // The linking field "source": it has the same contract with the environment as the build
            // intent, the project and the test filter. The sink reads an environment variable of this same
            // process, and with an empty or absent variable falls back to the path of the assigned
            // directory inside the repository. The expectation repeats exactly this rule: otherwise a variable
            // once set would turn the check red on CORRECT behaviour of the product, and that is
            // a wrong oracle, not a finding.
            var fallbackSource = Path.GetRelativePath(root, Path.GetFullPath(declared)).Replace('\\', '/');

            // The branch of the contract is determined before the assertion: the variable is set or the fallback worked.
            var sourceIsFallback = string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable("XIIGEN_EVIDENCE_SOURCE"));

            // The marker carries either the value of the variable or the fallback path, exactly as in the sink.
            Assert.Equal(
                EnvironmentOrFallback("XIIGEN_EVIDENCE_SOURCE", fallbackSource),
                ReadMarkerText(marker, "source"));

            // The source leads inside the repository, but this is asserted only for the fallback branch, where
            // the source really is a path. An identification string set from outside does not have to be a path:
            // requiring a path from it would mean expecting from the product what the contract does not promise.
            if (sourceIsFallback)
            {
                // A path leading outside does not identify an experiment card and is forbidden in the fallback branch.
                Assert.False(
                    fallbackSource.StartsWith("..", StringComparison.Ordinal),
                    "источник задания выводит за хранилище: " + fallbackSource);
            }

            // The linking field "dirty tree flag": exactly one of three meaningful values.
            var dirtyWorktree = ReadMarkerText(marker, "dirty_worktree");
            Assert.True(
                dirtyWorktree is "да" or "нет" or "не определено",
                "признак грязного дерева вне закрытого набора значений: " + dirtyWorktree);

            // The linking field "build intent": it carries the circumstances of precisely this launch.
            Assert.Equal(
                EnvironmentOrNotSet("XIIGEN_EVIDENCE_BUILD_INTENT"), ReadMarkerText(marker, "build_intent"));

            // The linking field "test project": the same contract with the process environment.
            Assert.Equal(
                EnvironmentOrNotSet("XIIGEN_EVIDENCE_TEST_PROJECT"), ReadMarkerText(marker, "test_project"));

            // The linking field "test filter": the same contract with the process environment.
            Assert.Equal(
                EnvironmentOrNotSet("XIIGEN_EVIDENCE_TEST_FILTER"), ReadMarkerText(marker, "test_filter"));

            // The claim time is parsed with exactly the format in which it was written, not with just any parse.
            var capturedUtc = DateTime.ParseExact(
                ReadMarkerText(marker, "captured_utc"),
                "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

            // The claim time lies close to the real moment: not in the last century and not in the future.
            Assert.InRange(capturedUtc, DateTime.UtcNow.AddMinutes(-10), DateTime.UtcNow.AddMinutes(1));

            // The process number: the marker names precisely the process that holds this directory.
            var processIdNode = marker!["process_id"];
            Assert.True(processIdNode is not null, "связывающее поле маркера отсутствует: process_id");
            Assert.Equal(Environment.ProcessId, processIdNode!.GetValue<int>());

            // The human explanation is in place too: the marker is read by eye, not only by a machine.
            Assert.Contains(
                "исключительное владение", ReadMarkerText(marker, "пояснение"), StringComparison.Ordinal);
        }
        finally
        {
            DeleteProbe(parent); // The check's own directory is cleaned up; the primary evidence of the experiment is not touched.
        }
    }

    [Fact]
    // The bytes and digests of the published evidence were not changed by any check of this file.
    public void PublishedEvidenceBytesAndHashesStayUnchangedAcrossOwnershipChecks()
    {
        var root = RepositoryRoot();
        var published = Path.Combine(root, PublishedAttemptRelativePath.Replace('/', Path.DirectorySeparatorChar));

        // Without a published attempt this check has no subject.
        Assert.True(Directory.Exists(published), "ОПУБЛИКОВАННАЯ ПОПЫТКА ОТСУТСТВУЕТ: " + published);

        // A snapshot of the published bytes before all actions.
        var before = HashDirectory(published);
        Assert.NotEmpty(before);

        string? redirectRoot = null;

        try
        {
            // A refusal by the refusal policy does not touch the published bytes.
            Assert.Throws<PublishedEvidenceWriteRefusedException>(() =>
                ExperimentEvidenceSink.ForDeclaredDirectory(
                    root, published, PublishedEvidencePolicy.RefuseToWrite));

            // A redirect with an actual write does not touch the published bytes either.
            var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, published);
            redirectRoot = sink.WriteRoot;
            sink.WriteTextExactly("проверочное-наблюдение.json", "{}\n");
            sink.WriteBytesExactly("проверочный-снимок.bin", new byte[] { 0x00, 0x01, 0xFE, 0xFF, 0x42 });
            sink.CompleteAttempt("{\"итог\":\"проверка завершена\"}\n");

            // The main requirement: not a single published file changed or disappeared.
            AssertSameBytes(before, HashDirectory(published), "опубликованная попытка");
        }
        finally
        {
            DeleteProbe(redirectRoot);
        }
    }

    /// <summary>An attempt scope in which enumerating the write directory fails.</summary>
    //
    // Why this subclass is needed. There is no other way to check the "file recount failed" branch: a real
    // permission denial would require changing permissions in the working directory, and this is forbidden. So the failure
    // is SIMULATED by overriding the enumeration through a seam that the attempt scope keeps for
    // its own checks. This is a simulation, not a real permission denial, and the report says
    // the same. The kind of error chosen is the same as the one that comes from the file system on an input/output failure.
    private sealed class RefusingEnumerationAttemptScope : ExperimentAttemptScope
    {
        /// <summary>Claims an attempt in the ordinary way: only the directory enumeration is broken.</summary>
        /// <param name="repositoryRoot">The root of the project's working copy.</param>
        /// <param name="declaredDirectory">The evidence directory assigned by the experiment card.</param>
        /// <param name="ownerName">The human-readable name of the owner of the attempt scope.</param>
        public RefusingEnumerationAttemptScope(
            string repositoryRoot, string declaredDirectory, string ownerName)
            : base(repositoryRoot, declaredDirectory, ownerName)
        {
        }

        /// <summary>Fails instead of enumerating: this reproduces an unknown file count.</summary>
        /// <param name="writeRoot">The write directory of this attempt.</param>
        protected override string[] EnumerateWriteRootFiles(string writeRoot)
            // An input/output failure with a clear text: it is what the completion must name.
            => throw new IOException("Смоделированный отказ перечисления каталога записи.");
    }

    // A unique owner name for the attempt scope: it does not overlap with the names of live fixtures.
    //
    // Why uniqueness. The nine converted tests occupy owner slots under the names of their
    // classes. If a check takes such a name, it will be rejected as a second claim by the same
    // owner and will fail for someone else's reason. A tail made of a random identifier rules this out.
    private static string ProbeOwnerName(string purpose)
        => "проверка-владения-" + purpose + "-" + Guid.NewGuid().ToString("N");

    [Fact]
    // The attempt scope claims the address in the constructor: the ownership marker exists before any evidence is written.
    public void AttemptScopeCapturesTheAttemptAddressBeforeAnyEvidenceIsWritten()
    {
        var root = RepositoryRoot();                  // The root of the working copy: the sink computes paths from it.
        var declared = FreshProbeDirectory(root);     // The assigned directory is fresh: it does not exist yet.
        var parent = ProbeParent(declared);           // The parent of the directory is cleaned up as a whole after the check.
        var owner = ProbeOwnerName("ранний-захват");  // The owner name is unique: other fixtures are not affected.
        var recorder = new CountingLessonRecorder();  // The counter stands where the training step would begin.
        ExperimentAttemptScope? scope = null;         // The scope is declared in advance: it must be released in any outcome.

        // The expected address of the marker is computed WITHOUT calling the sink, and this is essential.
        //
        // Why this way and not through the sink itself. If the existence of the marker were checked through
        // scope.Evidence, then with a return to the late claim the sink would be born exactly from this
        // access, the marker would appear, and the check would stay green with a broken property.
        // The test knows the assigned directory without the sink too, so the observation is independent.
        var expectedMarkerPath =
            Path.Combine(declared, ExperimentEvidenceSink.AttemptOwnerMarkerFileName);

        // There cannot be a marker before the scope is created: this is a negative control of the observation.
        Assert.False(
            File.Exists(expectedMarkerPath),
            "НАБЛЮДЕНИЕ НЕОСМЫСЛЕННО: маркер владения существует ещё до создания области — "
                + expectedMarkerPath);

        try
        {
            // Creating the scope is the claim: the data are not yet prepared and training has not started.
            scope = new ExperimentAttemptScope(root, declared, owner);

            // The main requirement of this repair: the marker is already on disk, and this is visible without the sink.
            Assert.True(
                File.Exists(expectedMarkerPath),
                "РАННЕГО ЗАХВАТА НЕТ: конструктор области не создал маркер владения — "
                    + expectedMarkerPath);

            // The same observation through the sink: the address of the marker matches the expected address.
            Assert.Equal(expectedMarkerPath, scope.Evidence.AttemptOwnerMarkerPath);

            // The write directory equals the assigned one: there was no reason to redirect from a fresh address.
            Assert.False(scope.Evidence.RedirectedFromDeclaredDirectory);

            // There is exactly one file in the write directory, and it is the marker: a lazy field would give zero files.
            var filesRightAfterCapture =
                Directory.GetFiles(scope.WriteRoot, "*", SearchOption.AllDirectories);
            Assert.Single(filesRightAfterCapture);
            Assert.Equal(
                ExperimentEvidenceSink.AttemptOwnerMarkerFileName,
                Path.GetFileName(filesRightAfterCapture[0]));

            // The training step is not yet marked by this check.
            //
            // AN HONEST LIMIT. This counter is NOT an independent instrument here: it is increased by
            // the check itself, so "zero before" and "one after" are an identity by construction, not
            // an observation of the attempt scope. It is kept only as a visible mark of the order: the reader is
            // shown at what place a real run would start preparing the data and training the model.
            // The load-bearing instrument of the early claim is the observation of the disk above, and the property "the loser
            // does not train" is proven by three former scenarios that drive the counter through the real
            // helper "first the claim, then the training call".
            Assert.Equal(0, recorder.TrainingStepsReached);

            // There is no completion yet: the attempt has only started, and the final point is set by releasing the scope.
            Assert.False(scope.AttemptCompleted);
            Assert.Null(scope.CompletionFilePath);

            // A mark of the place: precisely here a real run would start preparing the data and training the model.
            recorder.MarkTrainingStepReached("учебный шаг после захвата области попытки");

            // The counter reached one; this confirms only the work of the counter itself.
            Assert.Equal(1, recorder.TrainingStepsReached);
        }
        finally
        {
            scope?.Dispose();     // The attempt completes honestly, otherwise it would stay interrupted.
            DeleteProbe(parent);  // The check's own directory is cleaned up; the primary evidence of the experiment is not touched.
        }
    }

    [Fact]
    // Releasing the scope writes the completion exactly once, and the evidence count in it is an observed one.
    public void DisposingTheAttemptScopeWritesExactlyOneCompletionWithTheObservedEvidenceCount()
    {
        var root = RepositoryRoot();                     // The root of the project's working copy.
        var declared = FreshProbeDirectory(root);         // A fresh attempt directory for this check.
        var parent = ProbeParent(declared);              // The parent of the directory is cleaned up after the check.
        var owner = ProbeOwnerName("одно-завершение");   // The unique owner of this attempt scope.
        ExperimentAttemptScope? scope = null;            // The scope is released in any outcome.

        try
        {
            // The claim is performed at once: next comes the work that the attempt must cover.
            scope = new ExperimentAttemptScope(root, declared, owner);

            // Three pieces of evidence are written through the claimed sink: the test does not create a second sink.
            scope.Evidence.WriteTextExactly("наблюдение-1.json", "{\"шаг\":1}\n");
            scope.Evidence.WriteTextExactly("наблюдение-2.json", "{\"шаг\":2}\n");
            scope.Evidence.WriteTextExactly("наблюдение-3.json", "{\"шаг\":3}\n");

            // The run identifier is remembered BEFORE the release: after the completion the sink is not given out.
            var ownerRunIdentifier = scope.Evidence.OwnerRunIdentifier;

            // While the scope is alive there is no completion: the final point is set only by the release.
            Assert.False(scope.AttemptCompleted);

            // Releasing the scope is the completion of the attempt.
            scope.Dispose();

            // The completion took place, and the path of the written file is visible from outside.
            Assert.True(scope.AttemptCompleted);

            // The completion path is named in words, not left empty: otherwise the reading would fail opaquely.
            Assert.False(
                string.IsNullOrEmpty(scope.CompletionFilePath),
                "ПУТЬ ЗАВЕРШЕНИЯ ПУСТ: завершение не записано, поэтому читать файл завершения нечем.");
            Assert.True(File.Exists(scope.CompletionFilePath!));

            // A late write of evidence is rejected with a visible refusal: the evidence count has already been taken by the completion.
            var lateWrite = Assert.Throws<ExperimentAttemptScopeCompletedException>(() => scope.Evidence);
            Assert.Contains(
                "ОБРАЩЕНИЕ К ПРИЁМНИКУ ПОСЛЕ ЗАВЕРШЕНИЯ ПОПЫТКИ ОТКЛОНЕНО.",
                lateWrite.Message, StringComparison.Ordinal);

            // There is exactly one completion file in the write directory.
            Assert.Single(Directory.GetFiles(
                scope.WriteRoot,
                ExperimentEvidenceSink.AttemptCompletionFileName,
                SearchOption.AllDirectories));

            // The fingerprint of the completion is remembered: a repeated release has no right to change it.
            var completionFingerprintAfterFirstDispose = Convert.ToHexString(
                SHA256.HashData(File.ReadAllBytes(scope.CompletionFilePath!)));

            // The content of the completion is read as structured text: a human must understand who completed what.
            var completion = JsonNode.Parse(File.ReadAllText(scope.CompletionFilePath!));

            // The owner is named with a human-readable name: by it a human recognises the test.
            Assert.Equal(owner, ReadMarkerText(completion, "владелец"));

            // The run identifier in the completion matches the identifier of the owning run.
            Assert.Equal(ownerRunIdentifier, ReadMarkerText(completion, "прогон"));

            // The evidence count equals the three actually written: this is an observation, not a constant.
            Assert.Equal(3, completion!["файлов_доказательств"]!.GetValue<int>());

            // There are service files nearby, so the total count is strictly greater than the evidence count.
            Assert.True(
                completion["файлов_всего"]!.GetValue<int>()
                    > completion["файлов_доказательств"]!.GetValue<int>(),
                "СЧЁТ ФАЙЛОВ НЕ НАБЛЮДЁННЫЙ: общий счёт не превышает счёт улик, хотя служебные файлы есть.");

            // A repeated release does not fail and does not write a second completion file.
            scope.Dispose();
            Assert.Single(Directory.GetFiles(
                scope.WriteRoot,
                ExperimentEvidenceSink.AttemptCompletionFileName,
                SearchOption.AllDirectories));

            // The bytes of the completion after a repeated release are the same: there was no second write.
            Assert.Equal(
                completionFingerprintAfterFirstDispose,
                Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(scope.CompletionFilePath!))));
        }
        finally
        {
            scope?.Dispose();     // The release is safe to repeat: the one-time latch is already closed.
            DeleteProbe(parent);  // The check's own directory is cleaned up completely.
        }
    }

    [Fact]
    // A completed attempt stops looking interrupted, while an uncompleted one is still called interrupted.
    public void CompletedAttemptIsNamedCompletedWhileAnUncompletedOneIsStillNamedInterrupted()
    {
        var root = RepositoryRoot();                                    // The root of the project's working copy.
        var completedDeclared = FreshProbeDirectory(root);              // The address of the attempt that will reach the end.
        var interruptedDeclared = FreshProbeDirectory(root);            // The address of the attempt that will stay uncompleted.
        var completedParent = ProbeParent(completedDeclared);           // The parent of the first directory, for cleaning up.
        var interruptedParent = ProbeParent(interruptedDeclared);       // The parent of the second directory, for cleaning up.
        var recorder = new CountingLessonRecorder();                    // A counter of reaching the training step.
        ExperimentAttemptScope? interrupted = null;                     // The uncompleted scope lives until the end of the check.

        try
        {
            // The first attempt goes the whole way: the claim, the evidence, the completion by releasing the scope.
            var completed = new ExperimentAttemptScope(
                root, completedDeclared, ProbeOwnerName("завершённая-попытка"));
            completed.Evidence.WriteTextExactly("наблюдение.json", "{\"итог\":\"успех\"}\n");

            // The identifier of the owning run is remembered before the release: we expect it in the text of the refusal.
            var completedRunIdentifier = completed.Evidence.OwnerRunIdentifier;
            completed.Dispose();

            // The next run at the same address must call the attempt completed, not interrupted.
            var afterCompleted = Assert.Throws<ExperimentAttemptOwnershipRefusedException>(() =>
                OwnThenTrain(recorder, root, completedDeclared, PublishedEvidencePolicy.RefuseToWrite));
            Assert.Contains(completedRunIdentifier, afterCompleted.Message, StringComparison.Ordinal);
            Assert.Contains("попытка уже завершена", afterCompleted.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("попытка прервана", afterCompleted.Message, StringComparison.Ordinal);

            // The second attempt stays uncompleted: the scope is alive and there is no completion file nearby.
            interrupted = new ExperimentAttemptScope(
                root, interruptedDeclared, ProbeOwnerName("прерванная-попытка"));
            interrupted.Evidence.WriteTextExactly("частичное-наблюдение.json", "{\"стадия\":2}\n");

            // The same question to the same sink gives the opposite answer: the attempt is interrupted.
            var afterInterrupted = Assert.Throws<ExperimentAttemptOwnershipRefusedException>(() =>
                OwnThenTrain(recorder, root, interruptedDeclared, PublishedEvidencePolicy.RefuseToWrite));
            Assert.Contains(
                interrupted.Evidence.OwnerRunIdentifier, afterInterrupted.Message, StringComparison.Ordinal);
            Assert.Contains("попытка прервана", afterInterrupted.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("попытка уже завершена", afterInterrupted.Message, StringComparison.Ordinal);

            // Neither of the two refusals reached the training step: both learned of the refusal before the work.
            Assert.Equal(0, recorder.TrainingStepsReached);
        }
        finally
        {
            interrupted?.Dispose();         // The uncompleted scope is completed so as not to leave rubbish.
            DeleteProbe(interruptedParent); // The check's second directory is cleaned up completely.
            DeleteProbe(completedParent);   // The check's first directory is cleaned up completely.
        }
    }

    [Fact]
    // A second claim by the same owner is rejected visibly and even before the second directory is claimed.
    public void SecondScopeForTheSameOwnerIsRefusedBeforeCaptureAndAllowedAfterTheFirstCompletes()
    {
        var root = RepositoryRoot();                            // The root of the project's working copy.
        var firstDeclared = FreshProbeDirectory(root);           // The address of this owner's first attempt.
        var secondDeclared = FreshProbeDirectory(root);          // The address the owner will ask for second.
        var firstParent = ProbeParent(firstDeclared);            // The parent of the first directory, for cleaning up.
        var secondParent = ProbeParent(secondDeclared);          // The parent of the second directory, for cleaning up.
        var owner = ProbeOwnerName("повторный-захват");          // One and the same owner for both attempts.
        ExperimentAttemptScope? first = null;                    // The first scope is released in any outcome.
        ExperimentAttemptScope? second = null;                   // The second scope is released too.

        try
        {
            // The first scope occupies the owner's slot and atomically claims its directory.
            first = new ExperimentAttemptScope(root, firstDeclared, owner);

            // A second claim by the same owner is rejected with a visible exception, not silently.
            var refusal = Assert.Throws<ExperimentAttemptScopeAlreadyOwnedException>(
                () => new ExperimentAttemptScope(root, secondDeclared, owner));

            // The refusal is stated in human words and shows the live directory of the first attempt.
            Assert.Contains(
                "ВТОРАЯ ОБЛАСТЬ ПОПЫТКИ ТОГО ЖЕ ВЛАДЕЛЬЦА ОТКЛОНЕНА.",
                refusal.Message, StringComparison.Ordinal);
            Assert.Contains(owner, refusal.Message, StringComparison.Ordinal);
            Assert.Contains(first.WriteRoot, refusal.Message, StringComparison.Ordinal);

            // The refusal happened BEFORE the claim: no second attempt directory appeared on disk.
            Assert.False(
                Directory.Exists(secondDeclared),
                "ОТКАЗ ОПОЗДАЛ: второй каталог попытки уже создан — " + secondDeclared);

            // The first attempt completes honestly: the completion releases the owner's slot.
            first.Dispose();
            first = null;

            // After the first attempt completes, the same owner has the right to a new scope.
            second = new ExperimentAttemptScope(root, secondDeclared, owner);
            Assert.True(
                File.Exists(second.Evidence.AttemptOwnerMarkerPath),
                "НОВАЯ ОБЛАСТЬ НЕ ЗАХВАЧЕНА: маркер владения отсутствует — "
                    + second.Evidence.AttemptOwnerMarkerPath);
        }
        finally
        {
            second?.Dispose();          // The second scope completes so as not to leave an interrupted attempt.
            first?.Dispose();           // The first scope completes if it did not get as far as the release.
            DeleteProbe(secondParent);  // The check's second directory is cleaned up completely.
            DeleteProbe(firstParent);   // The check's first directory is cleaned up completely.
        }
    }

    [Fact]
    // All nine converted tests take the attempt through a class fixture, and no lazy sinks remain.
    //
    // THE REAL SCOPE OF THIS GUARD: READ CAREFULLY, SO AS NOT TO TAKE IT FOR A GENERAL INVARIANT.
    // The guard asserts its property only about the NINE tests listed below, those
    // converted by this repair. There are about twenty evidence writers in the tree, and the other thirteen
    // still claim the address late. This is the declared scope of the next slices, not
    // a hidden hole: six of the thirteen keep the sink in a lazy field of a STRING whose factory
    // calls the sink, and this guard does not see such a form at all, because it looks for a lazy field
    // of the sink itself. Extending the guard to unconverted classes is forbidden: it would at once turn
    // red on work that is not yet done and would stop protecting what is done.
    public void EveryConvertedExperimentTestTakesItsAttemptFromAClassFixtureAndKeepsNoLazySink()
    {
        // The tests are listed by types, not by strings: a rename will break the build, not the check.
        var converted = new[]
        {
            typeof(P4801WeightingCurriculumCeilingTests),
            typeof(P4901FinitenessGovernedWarmStartTests),
            typeof(P5201RejectedAnnotationAddressArmsTests),
            typeof(P5801CorrectiveLessonCounterExampleArmsTests),
            typeof(ProbeNeuralNetworkGradientTests),
            typeof(TranslationKnnPerLessonKeyLearningTests),
            typeof(TranslationTrainingJsonPolicyReuseAllocationTests),
            typeof(TranslationPhraseAdmissionAlignmentTests),
            typeof(TranslationPhraseCoverageLearningTests),
        };

        // The count of the listed tests is named directly: nine, exactly as many as this repair converted.
        Assert.Equal(9, converted.Length);

        foreach (var testClass in converted)
        {
            // Class fixtures are looked for among the interfaces: they are what gives the claim before the data preparation.
            var attemptFixtures = testClass.GetInterfaces()
                .Where(contract => contract.IsGenericType
                    && contract.GetGenericTypeDefinition() == typeof(IClassFixture<>))
                .Select(contract => contract.GetGenericArguments()[0])
                .Where(fixture => typeof(ExperimentAttemptScope).IsAssignableFrom(fixture))
                .ToArray();

            // Exactly one attempt scope fixture: zero would mean a return to the late claim.
            Assert.True(
                attemptFixtures.Length == 1,
                "ЗАХВАТ ДО ОБУЧЕНИЯ НЕ ОБЕСПЕЧЕН: у испытания " + testClass.Name
                    + " фикстур области попытки "
                    + attemptFixtures.Length.ToString(CultureInfo.InvariantCulture)
                    + ", а должна быть ровно одна.");

            // A fixture has no right to declare either its own release or its own seam of the scope.
            //
            // Why a release is forbidden. The completion of an attempt is written by the release of the base scope.
            // If a fixture declares its own release, it may end up being called instead of the base one,
            // and the completion will be skipped, while the fixture guard would stay green.
            //
            // Why protected seams are forbidden too. The attempt scope has a protected seam for enumerating
            // the write directory: the check of the failed recount branch needs it. But a fixture could
            // override it to return an empty list and get "evidence 0" in the completion on
            // the SUCCESSFUL path: without a failure field, without a journal line, without any sign. This is exactly
            // the silent lying of a number that this repair prevents, so a fixture is forbidden to override
            // any protected virtual member of the attempt scope.
            //
            // Why the whole inheritance chain is examined, not only the fixture type itself. Between
            // the fixture and the attempt scope there may be an intermediate class; if only the members
            // declared by the fixture were examined, it would stay invisible to the guard.
            var scopeSeamNames = typeof(ExperimentAttemptScope)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(method => (method.IsFamily || method.IsFamilyOrAssembly) && method.IsVirtual)
                .Select(method => method.Name)
                .ToHashSet(StringComparer.Ordinal);

            // The list of seams itself must contain the known seam: an empty list would silently pass the guard.
            //
            // Why this assertion exists. If the seam is renamed or stops being virtual, the search
            // will return nothing, and the guard below will pass on nothing. So the presence of the known seam
            // is checked directly, and its disappearance is called a failure, not considered a success.
            Assert.Contains("EnumerateWriteRootFiles", scopeSeamNames);

            // The inheritance chain from the fixture up to the attempt scope itself, not including it.
            var inheritanceChain = new List<Type>();
            for (var level = attemptFixtures[0];
                level is not null && level != typeof(ExperimentAttemptScope);
                level = level.BaseType)
            {
                inheritanceChain.Add(level);
            }

            // The forbidden declarations are collected along the whole chain: the release and any seams of the scope.
            var forbiddenOverrides = inheritanceChain
                .SelectMany(level => level
                    .GetMembers(BindingFlags.Instance | BindingFlags.Static
                        | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(member => member.Name.EndsWith("Dispose", StringComparison.Ordinal)
                        || scopeSeamNames.Contains(member.Name))
                    .Select(member => level.Name + "." + member.Name))
                .ToArray();

            // Not a single interception: both the completion and the file recount must stay with the base scope.
            Assert.True(
                forbiddenOverrides.Length == 0,
                "ЧИСЛО ИЛИ ЗАВЕРШЕНИЕ МОГУТ СОВРАТЬ МОЛЧА: в цепочке фикстуры "
                    + attemptFixtures[0].Name + " у испытания " + testClass.Name
                    + " объявлены члены, перехватывающие поведение области попытки — "
                    + string.Join(", ", forbiddenOverrides)
                    + ". Освобождение ставит завершение, а защищённый шов перечисления определяет"
                    + " наблюдённый счёт улик: подменив их, фикстура получила бы неверное число"
                    + " без поля о неудаче и без строки в журнале.");

            // Lazy fields of the sink are looked for among all the fields of the class, including hidden and static ones.
            var lazySinkFields = testClass
                .GetFields(BindingFlags.Static | BindingFlags.Instance
                    | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(field => field.FieldType.IsGenericType
                    && field.FieldType.GetGenericTypeDefinition() == typeof(Lazy<>)
                    && field.FieldType.GetGenericArguments()[0] == typeof(ExperimentEvidenceSink))
                .Select(field => field.Name)
                .ToArray();

            // Not a single lazy sink: this is exactly what the late claim of the attempt address was.
            Assert.True(
                lazySinkFields.Length == 0,
                "ПОЗДНИЙ ЗАХВАТ ВЕРНУЛСЯ: у испытания " + testClass.Name
                    + " остались ленивые поля приёмника — " + string.Join(", ", lazySinkFields));
        }
    }

    [Fact]
    // The sink creates the hint itself, and it does not enter the observed evidence count.
    //
    // What trouble this closes. The service name of the hint file has two owners: the sink and
    // the attempt scope. If the sink ever renames the hint, the scope's constant
    // will stay the former one, the hint will stop being recognised as a service file and will get into the evidence count. Then
    // the count would start lying, while the cause would look like a defect of the completion check. This check catches
    // the divergence directly and says so aloud.
    public void EvidenceLocationHintIsCreatedBySinkAndExcludedFromTheObservedEvidenceCount()
    {
        var root = RepositoryRoot();                   // The root of the project's working copy.
        var declared = FreshProbeDirectory(root);       // A fresh attempt directory for this check.
        var parent = ProbeParent(declared);            // The parent of the directory is cleaned up after the check.
        var owner = ProbeOwnerName("имя-подсказки");   // The unique owner of this attempt scope.
        ExperimentAttemptScope? scope = null;          // The scope is released in any outcome.

        try
        {
            // The claim is performed at once; there is no hint yet at this moment.
            scope = new ExperimentAttemptScope(root, declared, owner);

            // The expected name is taken from the SINGLE place, the constant of the attempt scope.
            var hintPath =
                Path.Combine(scope.WriteRoot, ExperimentAttemptScope.EvidenceLocationHintFileName);

            // Before the first write there must be no hint: this is a negative control of the observation.
            Assert.False(
                File.Exists(hintPath),
                "НАБЛЮДЕНИЕ НЕОСМЫСЛЕННО: подсказка существует ещё до первой записи улики — " + hintPath);

            // Two real pieces of evidence: the sink creates the hint at the very first write.
            scope.Evidence.WriteTextExactly("улика-1.json", "{\"шаг\":1}\n");
            scope.Evidence.WriteTextExactly("улика-2.json", "{\"шаг\":2}\n");

            // The first requirement of the finding: the sink creates a file with exactly this name.
            Assert.True(
                File.Exists(hintPath),
                "СЛУЖЕБНОЕ ИМЯ ПОДСКАЗКИ РАЗОШЛОСЬ С ПРИЁМНИКОМ: область попытки ждёт файл «"
                    + ExperimentAttemptScope.EvidenceLocationHintFileName + "» в каталоге "
                    + scope.WriteRoot + ", но приёмник его там не создал."
                    + " Если приёмник переименовал подсказку, её имя надо поправить и в области"
                    + " попытки, иначе подсказка перестанет считаться служебной и попадёт в счёт улик.");

            // Releasing the scope writes a completion with the observed evidence count.
            scope.Dispose();

            // The completion path is named in words, not left empty.
            //
            // Why this assertion stands BEFORE the reading. Without it a skipped completion would fail
            // with the opaque error "value cannot be null" from the file reading itself, and a human
            // would have to guess that the cause is the absence of a completion.
            Assert.False(
                string.IsNullOrEmpty(scope.CompletionFilePath),
                "ПУТЬ ЗАВЕРШЕНИЯ ПУСТ: завершение попытки не записано, поэтому наблюдённый счёт улик"
                    + " читать неоткуда.");

            // The content of the completion is read as structured text: the observed count is taken from it.
            var completion = JsonNode.Parse(File.ReadAllText(scope.CompletionFilePath!));

            // The second requirement of the finding: there are exactly two pieces of evidence, the hint did not enter the evidence count.
            Assert.Equal(2, completion!["файлов_доказательств"]!.GetValue<int>());

            // A control that the exclusion is meaningful: the hint really does lie on disk at this moment.
            Assert.True(
                File.Exists(hintPath),
                "ИСКЛЮЧЕНИЕ НЕ ДОКАЗАНО: подсказки нет на диске, поэтому счёт «две улики»"
                    + " не доказывает, что подсказка исключена — " + hintPath);

            // The ownership marker and the hint enter the total count, so the total count is not less than four.
            Assert.True(
                completion["файлов_всего"]!.GetValue<int>() >= 4,
                "ОБЩИЙ СЧЁТ НЕ НАБЛЮДЁННЫЙ: при двух уликах, маркере владения и подсказке"
                    + " файлов обязано быть не меньше четырёх, а получено "
                    + completion["файлов_всего"]!.GetValue<int>().ToString(CultureInfo.InvariantCulture));
        }
        finally
        {
            scope?.Dispose();     // The release is safe to repeat: the one-time latch is closed.
            DeleteProbe(parent);  // The check's own directory is cleaned up completely.
        }
    }

    [Fact]
    // A failed file recount is not given out as zero: the counters are empty, the cause is named, the journal is appended.
    //
    // What trouble this closes. The former form of the recount swallowed the enumeration failure and left
    // zeros, so "files 0" went into the completion file. For a human and for a machine this reads as
    // "the directory is empty", while the real cause is that the recount failed. Recording an unknown number
    // as zero means lying in exactly the way that this repair fixes.
    //
    // What causes the failure. The failure is SIMULATED by a subclass that overrides the directory enumeration,
    // not by a real permission denial: changing permissions in the working directory is forbidden. This limitation
    // is named directly in the report too.
    public void FailedFileRecountLeavesCountsEmptyNamesTheReasonAndStillCompletesTheAttempt()
    {
        var root = RepositoryRoot();                            // The root of the project's working copy.
        var successDeclared = FreshProbeDirectory(root);         // The address of the attempt with a successful recount.
        var failureDeclared = FreshProbeDirectory(root);         // The address of the attempt with a failed recount.
        var successParent = ProbeParent(successDeclared);        // The parent of the first directory, for cleaning up.
        var failureParent = ProbeParent(failureDeclared);        // The parent of the second directory, for cleaning up.
        ExperimentAttemptScope? successScope = null;            // Both scopes are released in any outcome.
        ExperimentAttemptScope? failureScope = null;

        try
        {
            // A POSITIVE CONTROL. Without it the emptiness could turn out to be emptiness for another reason.
            successScope = new ExperimentAttemptScope(
                root, successDeclared, ProbeOwnerName("удачный-пересчёт"));
            successScope.Evidence.WriteTextExactly("улика.json", "{\"шаг\":1}\n");
            successScope.Dispose();

            // The completion path is named in words, otherwise the reading would fail with an opaque error.
            Assert.False(
                string.IsNullOrEmpty(successScope.CompletionFilePath),
                "ПУТЬ ЗАВЕРШЕНИЯ ПУСТ на удачном пути: читать файл завершения нечем.");

            // The completion of the successful path is read as structured text.
            var success = JsonNode.Parse(File.ReadAllText(successScope.CompletionFilePath!))!.AsObject();

            // On the successful path both counters are NUMERIC, not empty.
            Assert.NotNull(success["файлов_всего"]);
            Assert.NotNull(success["файлов_доказательств"]);
            Assert.Equal(1, success["файлов_доказательств"]!.GetValue<int>());

            // On the successful path there is no recount failure field: an empty value means "there was no failure".
            Assert.True(
                success["пересчёт_не_удался"] is null,
                "УДАЧНЫЙ ПУТЬ СООБЩАЕТ О НЕУДАЧЕ: поле о неудаче пересчёта заполнено, хотя пересчёт удался.");

            // THE PATH BEING CHECKED. The directory enumeration fails, so the file count is unknown.
            failureScope = new RefusingEnumerationAttemptScope(
                root, failureDeclared, ProbeOwnerName("отказ-пересчёта"));
            failureScope.Evidence.WriteTextExactly("улика.json", "{\"шаг\":1}\n");

            // Releasing the scope must COMPLETE the attempt: a failed recount does not cancel this.
            failureScope.Dispose();
            Assert.True(
                failureScope.AttemptCompleted,
                "ЗАВЕРШЕНИЕ ПОТЕРЯНО: неудачный пересчёт превратился в отсутствие завершения,"
                    + " а это другая беда и путать их нельзя.");
            Assert.True(File.Exists(failureScope.CompletionFilePath!));

            // The completion of the path being checked is read as structured text.
            var failure = JsonNode.Parse(File.ReadAllText(failureScope.CompletionFilePath!))!.AsObject();

            // The first requirement: the counter fields are PRESENT but EMPTY, not zero.
            Assert.True(
                failure.ContainsKey("файлов_всего") && failure.ContainsKey("файлов_доказательств"),
                "ПОЛЯ СЧЁТА ИСЧЕЗЛИ: при неизвестном счёте поля обязаны остаться, но быть пустыми.");
            Assert.True(
                failure["файлов_всего"] is null,
                "НЕИЗВЕСТНОЕ ВЫДАНО ЗА НАБЛЮДЁННОЕ: общий счёт не пуст при отказавшем пересчёте,"
                    + " значение — " + (failure["файлов_всего"]?.ToJsonString() ?? "пусто"));
            Assert.True(
                failure["файлов_доказательств"] is null,
                "НЕИЗВЕСТНОЕ ВЫДАНО ЗА НАБЛЮДЁННОЕ: счёт улик не пуст при отказавшем пересчёте,"
                    + " значение — " + (failure["файлов_доказательств"]?.ToJsonString() ?? "пусто"));

            // The second requirement: the failure field is present and names the kind of error.
            var reason = ReadMarkerText(failure, "пересчёт_не_удался");
            Assert.Contains("счёт неизвестен", reason, StringComparison.Ordinal);
            Assert.Contains(nameof(IOException), reason, StringComparison.Ordinal);

            // The explanation for a human says directly that the count is unknown while the completion is recorded.
            var explanation = ReadMarkerText(failure, "пояснение");
            Assert.Contains("Счёт файлов НЕИЗВЕСТЕН", explanation, StringComparison.Ordinal);

            // The third requirement: the cause is appended to the run journal, not lost.
            var journalPath = Path.Combine(
                failureScope.WriteRoot, ExperimentEvidenceSink.RunJournalFileName);
            Assert.True(
                File.Exists(journalPath),
                "ПРИЧИНА ПОТЕРЯНА: журнала прогона нет, поэтому причина неудачного пересчёта"
                    + " не сохранена рядом с уликами — " + journalPath);
            var journal = File.ReadAllText(journalPath);
            Assert.Contains(
                "ПЕРЕСЧЁТ ФАЙЛОВ КАТАЛОГА ЗАПИСИ НЕ УДАЛСЯ", journal, StringComparison.Ordinal);
            Assert.Contains(nameof(IOException), journal, StringComparison.Ordinal);
        }
        finally
        {
            failureScope?.Dispose();   // The release is safe to repeat: the one-time latch is closed.
            successScope?.Dispose();   // The same for the scope of the successful path.
            DeleteProbe(failureParent); // The check's second directory is cleaned up completely.
            DeleteProbe(successParent); // The check's first directory is cleaned up completely.
        }
    }

    [Fact]
    // The service names of the attempt scope are compared with the sink by reflection, without a single write to disk.
    //
    // Why reflection when there is a behavioural check nearby. For a temporary write file to
    // appear a write failure is needed, that is, a separate experiment. But a divergence of names can be caught without
    // any write: it is enough to read the constant of the sink itself and compare it with one's own.
    // Such a guard turns red at once, on any build, without special conditions, and requires neither an edit
    // of the sink nor touching the former check of the partial visibility of evidence.
    public void ServiceNamesOfTheAttemptScopeMatchTheSinkByReflection()
    {
        // The constant of the temporary file tail is looked for on the sink type among the private static fields.
        var sinkSuffixField = typeof(ExperimentEvidenceSink).GetField(
            "TemporaryWriteSuffix", BindingFlags.NonPublic | BindingFlags.Static);

        // The absence of the field is also a divergence of the contract: such a guard has no right to pass silently.
        Assert.True(
            sinkSuffixField is not null,
            "ПОСТОЯННАЯ ПРИЁМНИКА НЕ НАЙДЕНА ОТРАЖЕНИЕМ: у приёмника доказательств больше нет"
                + " скрытой статической постоянной TemporaryWriteSuffix. Сверка служебных имён"
                + " перестала работать, и её надо восстановить, а не считать охрану пройденной.");

        // The value of the constant is read without creating a sink: a literal has no carrier object.
        var sinkSuffix = sinkSuffixField!.GetRawConstantValue() as string;

        // Comparing an empty value is pointless, so emptiness is directly called a failure.
        Assert.False(
            string.IsNullOrEmpty(sinkSuffix),
            "ПОСТОЯННАЯ ПРИЁМНИКА ПУСТА: хвост временного файла записи у приёмника не прочитан.");

        // The main assertion: the temporary file tail matches the sink's tail word for word.
        Assert.True(
            string.Equals(sinkSuffix, ExperimentAttemptScope.TemporaryWriteSuffix, StringComparison.Ordinal),
            "СЛУЖЕБНОЕ ИМЯ РАЗОШЛОСЬ С ПРИЁМНИКОМ: у приёмника хвост временного файла «"
                + sinkSuffix + "», а в области попытки «" + ExperimentAttemptScope.TemporaryWriteSuffix
                + "». Пока они не совпадают, недописанный временный файл перестанет считаться"
                + " служебным и попадёт в счёт улик.");

        // The name of the hint file is now declared on the sink as a PUBLIC constant, so the search
        // goes over the public static fields: with the former private flags the guard would not find
        // it and would stay silent, reporting no divergence where it was simply looking in the wrong place.
        var sinkHintField = typeof(ExperimentEvidenceSink).GetField(
            "EvidenceLocationHintFileName", BindingFlags.Public | BindingFlags.Static);

        // The absence of the field is a divergence of the contract, as with the temporary file tail: staying silent is forbidden.
        Assert.True(
            sinkHintField is not null,
            "ПОСТОЯННАЯ ПРИЁМНИКА НЕ НАЙДЕНА ОТРАЖЕНИЕМ: у приёмника доказательств больше нет"
                + " открытой статической постоянной EvidenceLocationHintFileName. Единый владелец"
                + " имени подсказки разрушен, и его надо восстановить, а не считать охрану пройденной.");

        // The value is read in the same way as the temporary file tail: without creating a sink.
        var sinkHint = sinkHintField!.GetRawConstantValue() as string;

        // Comparing an empty name is pointless, so emptiness is directly called a failure.
        Assert.False(
            string.IsNullOrEmpty(sinkHint),
            "ПОСТОЯННАЯ ПРИЁМНИКА ПУСТА: имя файла-подсказки у приёмника не прочитано.");

        // What this comparison proves AFTER the reduction to one owner, stated without embellishment.
        // The member of the attempt scope became an alias of the sink's constant, but it STILL HAS
        // a copy of the value: a constant is substituted at build time and is laid into the metadata
        // of the consumer, not resolved by reference at run time. The single ownership
        // rests not on how the constant is built but on the assembly layout: both types are compiled into
        // one assembly and are therefore always rebuilt together, so they have nowhere to diverge.
        //
        // The equality below has TWO live cases, not one:
        //   1) the alias has been turned back into an independent literal with ANOTHER value;
        //   2) the types have been spread over different assemblies, and the consumer's copy has become outdated relative to
        //      the sink's changed constant. The equality catches exactly this case, because
        //      on the left it reads the sink's value by reflection at run time, and on the right it takes
        //      the metadata laid down at build time.
        // In the present single-assembly layout the equality cannot fail, but it is not a
        // tautology: its right side is not the same object but a copy, and the match rests on
        // the joint rebuild.
        Assert.True(
            string.Equals(
                sinkHint, ExperimentAttemptScope.EvidenceLocationHintFileName, StringComparison.Ordinal),
            "СЛУЖЕБНОЕ ИМЯ РАЗОШЛОСЬ С ПРИЁМНИКОМ: у приёмника имя подсказки «" + sinkHint
                + "», а в области попытки «" + ExperimentAttemptScope.EvidenceLocationHintFileName + "».");
    }
}
