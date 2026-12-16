// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text;

// A CHECK OF THE EVIDENCE PROTECTION ITSELF. A protection about which it is only said "it works"
// is not proof. What is checked here is exactly the behaviour that the
// owner's rule requires, and each check distinguishes the presence of the protection from its absence.
//
// What exactly is distinguished. If the question to the repository is removed from the sink and the write into
// the assigned directory is kept, the first check will fail: the run will end up inside a published
// attempt. If the refusal by policy is removed, the second will fail. If the sink starts changing
// the content, the fourth will fail. That is, none of these checks passes "by itself".
//
// What is NOT done here. The published bytes are not changed by any check: the first
// check directly recomputes the fingerprints of the published directory before and after the write and
// requires them to match. The checks write all their own files into a test results directory
// ignored by the repository and clean up after themselves.
public sealed class ExperimentEvidenceSinkTests
{
    // The published attempt of the warm start experiment: it is its overwriting that was observed personally.
    private const string PublishedAttemptRelativePath =
        "experiments-v2/RP01-MICRO/P4901/results/attempt-0003";

    // The repository root is found by climbing from the test build directory to the rules file.
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        return directory!.FullName;
    }

    // The fingerprints of all the files of a directory: they prove that the published bytes are unchanged.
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

    [Fact]
    // A checking run leaves the published attempt and does not change its bytes.
    public void VerificationRunIsRedirectedAwayFromPublishedAttemptAndLeavesItsBytesUnchanged()
    {
        var root = RepositoryRoot();
        var published = Path.Combine(root, PublishedAttemptRelativePath.Replace('/', Path.DirectorySeparatorChar));

        // Without a published attempt this check has no subject, and this is an honest refusal.
        Assert.True(Directory.Exists(published),
            "ОПУБЛИКОВАННАЯ ПОПЫТКА ОТСУТСТВУЕТ: " + published);

        // The state of the published bytes before the write.
        var before = HashDirectory(published);
        Assert.NotEmpty(before);

        // The verdict on being published: the repository must recognise these files as its own.
        Assert.True(
            ExperimentEvidenceSink.IsPublishedEvidenceDirectory(root, published, out var reason),
            "каталог опубликованной попытки не признан опубликованным: " + reason);

        // The sink must lead the run away, not write into the published attempt.
        var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, published);
        Assert.True(sink.RedirectedFromPublishedEvidence, "прогон не был уведён из опубликованной попытки");
        Assert.NotEqual(published, sink.WriteRoot);

        // The write directory must lie inside the test results ignored by the repository.
        var ignoredRoot = Path.Combine(root, "Tests", "TestResults");
        Assert.StartsWith(ignoredRoot, sink.WriteRoot, StringComparison.Ordinal);

        // The message must name the kind of run, the exact path and the reason: the protection does not work silently.
        Assert.Contains("ПРОВЕРОЧНЫЙ ПРОГОН", sink.Notice, StringComparison.Ordinal);
        Assert.Contains("НЕ новая запись опыта", sink.Notice, StringComparison.Ordinal);
        Assert.Contains(published, sink.Notice, StringComparison.Ordinal);
        Assert.Contains(sink.WriteRoot, sink.Notice, StringComparison.Ordinal);
        Assert.Contains("отслеживает", sink.Notice, StringComparison.Ordinal);

        try
        {
            // The write really is performed: the protection must work on an actual write.
            var written = sink.WriteTextExactly("run-log.md", "строка доказательства");
            Assert.True(File.Exists(written));

            // The written file must end up outside the published attempt.
            Assert.False(written.StartsWith(published, StringComparison.Ordinal));

            // The main requirement: the published bytes did not change by a single byte.
            var after = HashDirectory(published);
            Assert.Equal(before.Count, after.Count);
            foreach (var pair in before)
                Assert.Equal(pair.Value, after[pair.Key]);
        }
        finally
        {
            // The check cleans up its own directory after itself.
            try { Directory.Delete(sink.WriteRoot, recursive: true); } catch (IOException) { }
        }
    }

    [Fact]
    // The refusal policy rejects a write with a visible exception with the exact path and the reason.
    public void RefusePolicyThrowsVisiblyWithExactPathAndReason()
    {
        var root = RepositoryRoot();
        var published = Path.Combine(root, PublishedAttemptRelativePath.Replace('/', Path.DirectorySeparatorChar));

        // Without a published attempt the refusal has no subject.
        Assert.True(Directory.Exists(published),
            "ОПУБЛИКОВАННАЯ ПОПЫТКА ОТСУТСТВУЕТ: " + published);

        // The refusal must be a visible exception, not a silent skip of the write.
        var refusal = Assert.Throws<PublishedEvidenceWriteRefusedException>(() =>
            ExperimentEvidenceSink.ForDeclaredDirectory(
                root, published, PublishedEvidencePolicy.RefuseToWrite));

        // The refusal must contain the exact path, the reason and the kind of run.
        Assert.Contains(published, refusal.Message, StringComparison.Ordinal);
        Assert.Contains("отслеживает", refusal.Message, StringComparison.Ordinal);
        Assert.Contains("ОТКЛОНЕНА", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    // Recording an experiment into an unpublished attempt stays in the assigned directory of the repository.
    public void ExperimentRecordIntoUnpublishedAttemptStaysInTheDeclaredRepositoryDirectory()
    {
        var root = RepositoryRoot();

        // An unpublished attempt is depicted by a fresh directory with a unique name.
        var declared = Path.Combine(
            root, "Tests", "TestResults", "evidence-guard-probe",
            Guid.NewGuid().ToString("N"), "attempt-0001");

        try
        {
            // The repository tracks nothing inside this directory, so it is not published.
            Assert.False(
                ExperimentEvidenceSink.IsPublishedEvidenceDirectory(root, declared, out var reason),
                "свежий каталог ошибочно признан опубликованным: " + reason);

            // Recording an experiment must stay in the assigned directory: the observation is submitted to the repository.
            var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared);
            Assert.False(sink.RedirectedFromPublishedEvidence);
            Assert.Equal(Path.GetFullPath(declared), sink.WriteRoot);

            // The message must call the run a recording of an experiment, not a check.
            Assert.Contains("ЗАПИСЬ ОПЫТА", sink.Notice, StringComparison.Ordinal);

            // The file really does appear in the assigned directory.
            var written = sink.WriteTextExactly("metrics.json", "{}");
            Assert.True(File.Exists(written));
            Assert.StartsWith(Path.GetFullPath(declared), written, StringComparison.Ordinal);
        }
        finally
        {
            // The check directory is cleaned up as a whole together with its unique parent.
            var probeParent = Directory.GetParent(declared)?.FullName;
            if (probeParent is not null)
                try { Directory.Delete(probeParent, recursive: true); } catch (IOException) { }
        }
    }

    [Fact]
    // The sink does not change the content by a single byte: a lock against weakening the evidence.
    public void SinkDoesNotAlterASingleByteOfTheWrittenContent()
    {
        var root = RepositoryRoot();

        // The write directory is fresh and unpublished, so that exactly the bytes are checked.
        var declared = Path.Combine(
            root, "Tests", "TestResults", "evidence-guard-probe",
            Guid.NewGuid().ToString("N"), "attempt-0001");

        // The text deliberately contains a carriage return, a trailing space and no line break at the end.
        const string payload = "первая строка \r\nвторая строка\tи знак табуляции";

        try
        {
            var sink = ExperimentEvidenceSink.ForDeclaredDirectory(root, declared);

            // Exactly what was passed is written: normalisation remains the business of the experiment's test.
            var written = sink.WriteTextExactly("exact.txt", payload);

            // The bytes of the file must match the bytes of the passed text without a byte order mark.
            var expected = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(payload);
            Assert.Equal(expected, File.ReadAllBytes(written));

            // A binary write must be byte for byte too.
            var bytes = new byte[] { 0x00, 0x01, 0xFE, 0xFF, 0x42 };
            var binary = sink.WriteBytesExactly("exact.bin", bytes);
            Assert.Equal(bytes, File.ReadAllBytes(binary));
        }
        finally
        {
            var probeParent = Directory.GetParent(declared)?.FullName;
            if (probeParent is not null)
                try { Directory.Delete(probeParent, recursive: true); } catch (IOException) { }
        }
    }
}
