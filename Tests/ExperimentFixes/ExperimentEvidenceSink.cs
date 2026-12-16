// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

// THE SHARED EVIDENCE SINK OF EXPERIMENTS. One place where a SINGLE question is decided:
// where an experiment test is allowed to write its evidence files.
//
// What trouble this closes, in human words. Experiment tests write evidence files
// themselves, and before this change each test kept its own private way of writing with
// a hard-coded attempt directory. While the attempt is not published, this is harmless. But as
// soon as the attempt is committed, the directory becomes a published observation, and the next
// run of the same test silently overwrites someone else's published bytes. It becomes impossible to check
// the experiment without spoiling it. Exactly this was observed personally: a checking run
// of the warm start experiment of the probe network rewrote three of the eight published files of the third
// attempt, and the bytes had to be restored from the commit by hand.
//
// What is done here instead. Before the first write the sink asks the repository
// whether it tracks files inside the assigned directory. If it does, the directory
// is published, and writing into it is forbidden. After that the policy sets the behaviour: either the run
// is visibly redirected to a fresh test results directory, or the write is visibly
// rejected with an exception. A silent "wrote nothing" is impossible on either of the two
// paths.
//
// What is NOT done here, and this matters for the honesty of the measurements. The sink does not change A SINGLE
// byte of the content: it adds no headers, does not rewrite line breaks and does not
// normalise the text. Normalisation is still done by the test itself before the write call.
// So a bit-for-bit comparison of a new run with the published file remains a legitimate
// way to prove exact reproduction: this is exactly how the warm start experiment was checked.
// Only WHERE the run writes changes, not WHAT it measures.

/// <summary>What to do when the assigned evidence directory is already published.</summary>
public enum PublishedEvidencePolicy
{
    /// <summary>Redirect the run to a fresh directory and visibly report it.</summary>
    RedirectToFreshRunDirectory = 0,

    /// <summary>Reject the write with a visible exception with the exact path and the reason.</summary>
    RefuseToWrite = 1,
}

/// <summary>A refusal to write into a published evidence directory: visible as an exception.</summary>
public sealed class PublishedEvidenceWriteRefusedException : Exception
{
    /// <summary>Creates a refusal with a ready human-readable explanation.</summary>
    /// <param name="message">The text of the refusal: what is forbidden, where exactly and why.</param>
    public PublishedEvidenceWriteRefusedException(string message) : base(message)
    {
    }
}

// EXCLUSIVE OWNERSHIP OF AN ATTEMPT. The second trouble that this file closes differs from
// the first. The first was about a PUBLISHED directory: it is protected by a question to the repository. The second is
// about a directory that the repository does not track yet but that is already occupied: another run
// of the same experiment is writing into it right now, or an interrupted attempt that nobody
// completed lies in it. The checks "the directory does not exist" and "the repository does not know about it" both answer "free", and
// two runs calmly write into one address, while the interrupted attempt is silently overwritten. After this it is
// impossible to say which run left which bytes.
//
// What is done instead. The owner gets the write directory and AT ONCE creates in it an ownership marker
// file in the mode "create only if the file does not exist yet". Such file creation is atomic at the level
// of the file system, so of two simultaneous runs exactly one gets the marker, and the second
// learns of the refusal before it prepares the data and starts training. The check "does the file exist?" with
// an ordinary write after it is NOT exclusivity and is forbidden here: between the check and
// the write another run has time to wedge itself in.
//
// What this repair does NOT promise. It does not promise resistance to a power loss. If the machine is switched off
// in the middle of writing, the file system may leave the directory in any intermediate state; such
// a guarantee requires a separate protocol of durable commitment and is not claimed here.

/// <summary>A refusal to occupy an attempt: the write directory belongs to another run or is interrupted.</summary>
public sealed class ExperimentAttemptOwnershipRefusedException : Exception
{
    /// <summary>Creates a refusal with a ready human-readable explanation.</summary>
    /// <param name="message">The text of the refusal: which directory is occupied, by whom and why overwriting is forbidden.</param>
    public ExperimentAttemptOwnershipRefusedException(string message) : base(message)
    {
    }

    /// <summary>Creates a refusal with a human-readable explanation and the preserved file system cause.</summary>
    /// <param name="message">The text of the refusal: which directory or file is occupied and why the write is forbidden.</param>
    /// <param name="innerException">The original file system error: it is not lost.</param>
    public ExperimentAttemptOwnershipRefusedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>A refusal to write outside the write directory: the relative path led outside.</summary>
public sealed class EvidencePathEscapesWriteRootException : Exception
{
    /// <summary>Creates a refusal with a ready human-readable explanation.</summary>
    /// <param name="message">The text of the refusal: which path was asked for, which write directory is allowed.</param>
    public EvidencePathEscapesWriteRootException(string message) : base(message)
    {
    }
}

/// <summary>Where an experiment test is allowed to write the evidence of this run.</summary>
public sealed class ExperimentEvidenceSink
{
    /// <summary>How many milliseconds to wait for the repository's answer about tracked files.</summary>
    private const int RepositoryProbeTimeoutMilliseconds = 20_000;

    /// <summary>The write encoding: a byte order mark is never written.</summary>
    private static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>The name of the ownership marker file: its atomic creation is the claim of the directory.</summary>
    public const string AttemptOwnerMarkerFileName = "владение-попыткой.json";

    /// <summary>The name of the attempt's completion file: without it the attempt is considered interrupted.</summary>
    public const string AttemptCompletionFileName = "завершение-попытки.json";

    /// <summary>The name of the owner's interim status file: it is overwritten deliberately.</summary>
    public const string OwnerStatusFileName = "статус-владельца.json";

    /// <summary>The name of the appendable run journal: it grows and is not overwritten.</summary>
    public const string RunJournalFileName = "журнал-прогона.log";

    /// <summary>The name of the hint file: it explains to a human where the evidence of this run lies.</summary>
    public const string EvidenceLocationHintFileName = "где-лежат-доказательства.txt";

    /// <summary>The tail of a temporary file name: by it the cleaning recognises its own files and only them.</summary>
    private const string TemporaryWriteSuffix = ".частичная-запись";

    /// <summary>The settings for writing the marker: Russian text stays readable, there is one line break.</summary>
    private static readonly JsonSerializerOptions MarkerJsonOptions = new()
    {
        WriteIndented = true,                             // A human reads the marker by eye, so indents are needed.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Russian explanations are not turned into \uXXXX.
    };

    /// <summary>The identifier of this run: one per process, so that all the sinks are called the same.</summary>
    //
    // Why the identifier is taken from the environment when it is set. An external launcher knows more
    // than the sink: it knows the number of the work order, the build and the test filter. If it passed an identifier,
    // the marker will contain exactly that one, and a human will link the directory with the particular launch. If it did not,
    // an identifier is born here and still distinguishes this process from any other.
    private static readonly string CurrentRunIdentifier =
        ReadEnvironmentOrDefault("XIIGEN_EVIDENCE_RUN_ID", () => "run-" + Guid.NewGuid().ToString("N"));

    /// <summary>The assigned evidence directory: it is also the published one if it is already in the repository.</summary>
    private readonly string _declaredDirectory;

    /// <summary>The directory into which this run really writes.</summary>
    private readonly string _writeRoot;

    /// <summary>The human-readable reason for the decision: why the directory is recognised as published or not.</summary>
    private readonly string _reason;

    /// <summary>How the choice of the write directory for this run ended.</summary>
    private readonly WriteRootDecision _decision;

    /// <summary>The identifier of the run that owns this write directory.</summary>
    private readonly string _runIdentifier;

    /// <summary>The latch for showing the message once: it is not duplicated for each file.</summary>
    private int _noticeAlreadyShown;

    /// <summary>Assembles a sink from an already made decision about the write directory.</summary>
    /// <param name="declaredDirectory">The directory assigned by the experiment card.</param>
    /// <param name="writeRoot">The directory into which this run actually writes.</param>
    /// <param name="reason">The human-readable reason for the choice of the write directory.</param>
    /// <param name="decision">How the choice of the write directory ended: the assigned one or a departure.</param>
    /// <param name="runIdentifier">The identifier of the run that claimed the write directory.</param>
    private ExperimentEvidenceSink(
        string declaredDirectory, string writeRoot, string reason, WriteRootDecision decision, string runIdentifier)
    {
        _declaredDirectory = declaredDirectory; // The assigned directory is remembered for the messages.
        _writeRoot = writeRoot;                 // The actual write directory of this run.
        _reason = reason;                       // The reason for the decision, readable by a human.
        _decision = decision;                   // Whether the run stayed in the assigned directory or was led away.
        _runIdentifier = runIdentifier;         // Who exactly owns this write directory.
    }

    /// <summary>Three possible outcomes of choosing the write directory for one run.</summary>
    private enum WriteRootDecision
    {
        /// <summary>The assigned directory was free and is claimed by this run.</summary>
        DeclaredDirectoryOwned = 0,

        /// <summary>The assigned directory is tracked by the repository, the run is led away to a fresh directory.</summary>
        RedirectedFromPublishedEvidence = 1,

        /// <summary>The assigned directory is occupied by someone else's or an interrupted attempt, the run is led away.</summary>
        RedirectedFromOccupiedAttempt = 2,
    }

    /// <summary>The identifier of the owning run: the marker and the completion of the attempt are signed with it.</summary>
    public string OwnerRunIdentifier => _runIdentifier;

    /// <summary>The full path of the ownership marker file inside the write directory of this run.</summary>
    public string AttemptOwnerMarkerPath => Path.Combine(_writeRoot, AttemptOwnerMarkerFileName);

    /// <summary>The directory into which this run writes evidence files.</summary>
    public string WriteRoot => _writeRoot;

    /// <summary>The evidence directory assigned by the card, as it is declared in the test.</summary>
    public string DeclaredDirectory => _declaredDirectory;

    /// <summary>True when the run is led away from an already published directory.</summary>
    public bool RedirectedFromPublishedEvidence => _decision == WriteRootDecision.RedirectedFromPublishedEvidence;

    /// <summary>True when the run is led away from a directory occupied by someone else's or an interrupted attempt.</summary>
    public bool RedirectedFromOccupiedAttempt => _decision == WriteRootDecision.RedirectedFromOccupiedAttempt;

    /// <summary>True for any departure from the assigned directory, regardless of the reason for the departure.</summary>
    public bool RedirectedFromDeclaredDirectory => _decision != WriteRootDecision.DeclaredDirectoryOwned;

    /// <summary>The human-readable reason for the choice of the write directory.</summary>
    public string Reason => _reason;

    /// <summary>A ready human-readable message about where and why this run writes.</summary>
    //
    // Why the message names the kind of run and not only the path. The owner's direct rule:
    // evidence and checks are submitted to the repository, not erased. So recording an experiment and
    // checking an experiment are two different kinds of run, and the reader must see which of the two is in
    // front of them. Recording an experiment creates an observation and stays in the repository. A checking run only
    // re-reads an already published observation and has no right to touch it; its files
    // are not a new observation of the experiment and are not submitted to the repository as an attempt.
    //
    // Why a departure has two different reasons and two different texts. A departure from a PUBLISHED directory is
    // a checking run on top of someone else's observation already submitted to the repository. A departure from
    // an OCCUPIED directory is a collision of two runs over one address or an interrupted attempt
    // that nobody completed. For a human these are different events, so the message names
    // exactly what happened, not the general word "redirected".
    public string Notice => _decision switch
    {
        WriteRootDecision.RedirectedFromOccupiedAttempt => string.Join("\n",
            "КАТАЛОГ ПОПЫТКИ ЗАНЯТ: чужая или прерванная попытка не перезаписывается.",
            "Назначенный каталог оставлен без изменений ни на байт: " + _declaredDirectory,
            "Почему так решено: " + _reason,
            "Файлы этого прогона пишутся сюда: " + _writeRoot,
            "Опознание прогона-владельца: " + _runIdentifier,
            "Чтобы записать НОВОЕ наблюдение опыта, назначьте в карточке свободный номер попытки.",
            "Стойкость к потере питания этим механизмом не обещается."),

        WriteRootDecision.RedirectedFromPublishedEvidence => string.Join("\n",
            "ПРОВЕРОЧНЫЙ ПРОГОН ОПЫТА: опубликованное наблюдение не перезаписывается.",
            "Это проверка уже опубликованной попытки, а НЕ новая запись опыта.",
            "Опубликованный каталог оставлен без изменений ни на байт: " + _declaredDirectory,
            "Почему так решено: " + _reason,
            "Файлы этого проверочного прогона пишутся сюда: " + _writeRoot,
            "Этот каталог игнорируется хранилищем намеренно: проверка не публикуется как попытка опыта.",
            "Сравнение с опубликованным наблюдением делается чтением обоих каталогов.",
            "Чтобы записать НОВОЕ наблюдение опыта, назначьте в карточке свободный номер попытки:" +
            " тогда прогон снова пишет в хранилище и подаётся как доказательство."),

        _ => string.Join("\n",
            "ЗАПИСЬ ОПЫТА: доказательства пишутся в назначенную попытку и остаются в хранилище.",
            "Каталог записи: " + _writeRoot,
            "Почему так решено: " + _reason,
            "Опознание прогона-владельца: " + _runIdentifier,
            "Эти файлы — наблюдение опыта; они подаются в хранилище, а не стираются."),
    };

    /// <summary>Decides where to write evidence and, when the directory is published, leads the run away.</summary>
    /// <param name="repositoryRoot">The root of the project repository.</param>
    /// <param name="declaredDirectory">The evidence directory assigned by the experiment card.</param>
    /// <param name="policy">What to do if the assigned directory is already published.</param>
    public static ExperimentEvidenceSink ForDeclaredDirectory(
        string repositoryRoot,
        string declaredDirectory,
        PublishedEvidencePolicy policy = PublishedEvidencePolicy.RedirectToFreshRunDirectory)
    {
        // The paths are brought to full form: the decision must not depend on the launch location.
        var root = Path.GetFullPath(repositoryRoot);
        var declared = Path.GetFullPath(declaredDirectory);

        // The only question: does the repository track files inside the assigned directory.
        var published = IsPublishedEvidenceDirectory(root, declared, out var reason);

        // The directory is not published by the repository. This does not yet mean that it is free: another run may
        // be writing into it right now, or an interrupted attempt may lie in it.
        if (!published)
        {
            // The second, independent question: is the write directory occupied by anyone else.
            var occupied = DescribeOccupiedAttempt(declared);

            // The directory is free, so we try to claim it atomically with the ownership marker file.
            if (occupied is null)
            {
                // The ownership claim is performed BEFORE the data preparation and training: a losing
                // run learns of the refusal here and does not make a single training call.
                if (TryCaptureAttemptOwnership(root, declared, declared, out var captureFailure))
                    return new ExperimentEvidenceSink(
                        declared, declared, reason, WriteRootDecision.DeclaredDirectoryOwned, CurrentRunIdentifier);

                // This run lost the race for the marker: the reason for the refusal is taken from the claim attempt.
                occupied = captureFailure;
            }

            // The directory is occupied. The refusal policy must give a visible exception with the exact path.
            if (policy == PublishedEvidencePolicy.RefuseToWrite)
                throw new ExperimentAttemptOwnershipRefusedException(string.Join("\n",
                    "ЗАПИСЬ В ЗАНЯТУЮ ПОПЫТКУ ОПЫТА ОТКЛОНЕНА.",
                    "Каталог попытки принадлежит другому прогону либо содержит прерванную попытку.",
                    "Каталог: " + declared,
                    "Почему нельзя: " + occupied + "; перезапись стёрла бы чужое наблюдение.",
                    "Опознание этого прогона: " + CurrentRunIdentifier,
                    "Что делать: назначить свободный номер попытки либо запустить прогон с" +
                    " перенаправлением в свежий каталог результатов испытаний.",
                    "Стойкость к потере питания этим механизмом не обещается."));

            // The policy allows a departure, so the run gets a fresh directory and claims that one.
            return RedirectToFreshRunDirectory(
                root, declared, occupied, WriteRootDecision.RedirectedFromOccupiedAttempt);
        }

        // The directory is published and the policy requires a visible refusal, so we refuse with an exception.
        if (policy == PublishedEvidencePolicy.RefuseToWrite)
            throw new PublishedEvidenceWriteRefusedException(string.Join("\n",
                "ЗАПИСЬ В ОПУБЛИКОВАННУЮ ПОПЫТКУ ОПЫТА ОТКЛОНЕНА.",
                "Это был бы проверочный прогон поверх уже опубликованного наблюдения," +
                " а не новая запись опыта.",
                "Каталог: " + declared,
                "Почему нельзя: " + reason + ";" +
                " перезапись стёрла бы чужое опубликованное наблюдение.",
                "Что делать: назначить в карточке свободный номер попытки, и тогда запись опыта" +
                " снова идёт в хранилище; либо запустить прогон с перенаправлением проверки."));

        // The directory is published, the policy allows a departure, so we choose a fresh run directory.
        return RedirectToFreshRunDirectory(
            root, declared, reason, WriteRootDecision.RedirectedFromPublishedEvidence);
    }

    /// <summary>Leads the run away to a fresh test results directory and claims its ownership.</summary>
    /// <param name="repositoryRoot">The root of the project repository.</param>
    /// <param name="declaredDirectory">The assigned directory: it stays untouched.</param>
    /// <param name="reason">The human-readable reason for the departure, already prepared for the message.</param>
    /// <param name="decision">The reason for the departure in machine form: published or occupied.</param>
    //
    // Why there are repeated attempts here. The name of the fresh directory contains a timestamp and a random
    // tail, so a collision is extremely unlikely. But "unlikely" is not "impossible", and
    // there must not be a silent "wrote nothing" in any branch. So there are several attempts,
    // and only then a visible refusal with an exception.
    private static ExperimentEvidenceSink RedirectToFreshRunDirectory(
        string repositoryRoot, string declaredDirectory, string reason, WriteRootDecision decision)
    {
        // The human-readable reasons of all the failed claim attempts are collected: a human will see them.
        var failures = new List<string>();

        // Three attempts: each takes a new unique name of the run directory.
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            // A fresh run directory inside the test results ignored by the repository.
            var freshRunDirectory = BuildFreshRunDirectory(repositoryRoot, declaredDirectory);

            // The fresh directory must be claimed too: the ownership rests on the write directory.
            if (TryCaptureAttemptOwnership(
                    repositoryRoot, declaredDirectory, freshRunDirectory, out var captureFailure))
                return new ExperimentEvidenceSink(
                    declaredDirectory, freshRunDirectory, reason, decision, CurrentRunIdentifier);

            // A failure is remembered together with the number of the attempt and goes into the text of the refusal.
            failures.Add("попытка " + attempt + ": " + captureFailure);
        }

        // All the attempts are exhausted: the refusal is visible as an exception, not as a silent absence of files.
        throw new ExperimentAttemptOwnershipRefusedException(string.Join("\n",
            "СВЕЖИЙ КАТАЛОГ ПРОГОНА ЗАХВАТИТЬ НЕ УДАЛОСЬ.",
            "Назначенный каталог: " + declaredDirectory,
            "Почему пришлось уходить: " + reason,
            "Что мешало захвату: " + string.Join("; ", failures),
            "Опознание этого прогона: " + CurrentRunIdentifier));
    }

    /// <summary>Writes the evidence text as it is: the content does not change by a single byte.</summary>
    /// <param name="relativePath">The file name inside the write directory of this run.</param>
    /// <param name="exactPayload">The ready text; normalisation is done by the calling test.</param>
    public string WriteTextExactly(string relativePath, string exactPayload)
    {
        // The text is turned into bytes with the same encoding without a byte order mark as before.
        var bytes = Utf8WithoutByteOrderMark.GetBytes(exactPayload);

        // After that the common single-write path acts: without overwriting and visible as a whole.
        return WriteSingleShotBytes(relativePath, bytes);
    }

    /// <summary>Gives the full path of a file in the allowed directory and reports the write location once.</summary>
    /// <param name="relativePath">The file name inside the write directory of this run.</param>
    //
    // Why there is a separate way to give out a path. Some tests write a file with their own code: they have their own
    // write settings or their own serialisation. They need not a way of writing but an allowed path.
    // The message about the write location is shown right here, so a departure from a published attempt
    // stays visible in this case too.
    public string ResolvePath(string relativePath)
    {
        // The path is checked for leaving the write directory: it has no right to lead outside.
        var path = ResolveInsideWriteRoot(relativePath);

        // The directory for the file is created in advance so that only the write remains for the calling test.
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // A human sees the kind of run and the write location before the file appears.
        ShowNoticeOnce();

        // The path is returned to the calling test as it is.
        return path;
    }

    /// <summary>Creates the allowed write directory and reports the write location once.</summary>
    //
    // Why this is needed. Some tests receive a readings DIRECTORY and then put several
    // files into it in their own ways. They are given the allowed directory, not the assigned one.
    public string EnsureWriteRootDirectory()
    {
        // The write directory of this run is created if it does not exist yet.
        Directory.CreateDirectory(_writeRoot);

        // A human sees the kind of run and the write location before the first file appears.
        ShowNoticeOnce();

        // The directory is returned to the calling test.
        return _writeRoot;
    }

    /// <summary>Writes binary evidence as it is: the bytes do not change.</summary>
    /// <param name="relativePath">The file name inside the write directory of this run.</param>
    /// <param name="exactBytes">The ready bytes of a state snapshot or of a pointer.</param>
    public string WriteBytesExactly(string relativePath, byte[] exactBytes)
    {
        // The bytes go to disk without a single conversion, by the same single-write path.
        return WriteSingleShotBytes(relativePath, exactBytes);
    }

    /// <summary>Writes the owner's interim status: this file may be overwritten.</summary>
    /// <param name="exactPayload">The ready text of the status; the calling test forms it.</param>
    //
    // Why this is a separate operation and not the same write of evidence. Evidence of an experiment
    // is single-write: overwriting it erases the observation. The owner's interim status is, on the contrary,
    // a live value: "stage 3 of 7", "40 rows trained". Mixing them in one method is forbidden,
    // otherwise the single-write property of evidence would have to be weakened for the sake of the status.
    public string WriteOwnerStatus(string exactPayload)
    {
        // The owner's status always lies in the root of the write directory under its constant name.
        var path = ResolveInsideWriteRoot(OwnerStatusFileName);

        // The write directory is created if it does not exist yet.
        Directory.CreateDirectory(_writeRoot);

        // The status really is overwritten: the former value of the stage has no worth.
        File.WriteAllText(path, exactPayload, Utf8WithoutByteOrderMark);

        // A human sees the kind of run and the write location before the first evidence appears.
        ShowNoticeOnce();

        // The full path is returned for a reference in the run journal.
        return path;
    }

    /// <summary>Appends a line to the run journal: the journal grows and is not overwritten.</summary>
    /// <param name="exactLine">A ready journal line without a line break at the end.</param>
    public string AppendJournalLine(string exactLine)
    {
        // The run journal also lies in the root of the write directory under a constant name.
        var path = ResolveInsideWriteRoot(RunJournalFileName);

        // The write directory is created if it does not exist yet.
        Directory.CreateDirectory(_writeRoot);

        // The line is appended with a line break, so the former lines stay intact.
        File.AppendAllText(path, exactLine + "\n", Utf8WithoutByteOrderMark);

        // A human sees the kind of run and the write location before the first evidence appears.
        ShowNoticeOnce();

        // The full path is returned for a reference in the report.
        return path;
    }

    /// <summary>Marks the attempt as completed: without this file the attempt is considered interrupted.</summary>
    /// <param name="exactPayload">The ready text of the attempt's outcome; the calling test forms it.</param>
    //
    // Why a separate completion file is needed. The ownership marker says only "the directory is occupied". It
    // appears BEFORE the data preparation, so it does not let one tell a working run from
    // a run that was killed halfway. The completion file puts the final point: it appears last,
    // and its absence next to the marker is an honest sign of an interrupted attempt.
    public string CompleteAttempt(string exactPayload)
    {
        // The completion file is single-write: a second attempt to complete the same attempt is an error.
        return WriteSingleShotBytes(AttemptCompletionFileName, Utf8WithoutByteOrderMark.GetBytes(exactPayload));
    }

    /// <summary>Writes a single-write evidence file: without overwriting and visible as a whole.</summary>
    /// <param name="relativePath">The file name inside the write directory of this run.</param>
    /// <param name="exactBytes">The ready bytes; the sink does not convert them.</param>
    //
    // Why the write goes through a temporary file and a rename. A reader may open the directory at
    // any moment. If one writes straight into the final file, the reader will see half of the file and take
    // it for evidence. The temporary file is visible as temporary by the tail of its name, while the final one
    // appears already whole by a single rename inside the same directory.
    //
    // Why the rename is also protection from overwriting. A rename to an existing path
    // ends with an error, not with overwriting. So the single-write property of the final file and its integrity
    // are ensured by one and the same operation, without a separate check "does the file exist?", which
    // would be vulnerable to a simultaneous run anyway.
    //
    // Why TWO kinds of errors are caught and not only the input/output error. A permission denial during
    // a write or a rename comes as a separate kind of error, not as an input/output error. While it
    // was not caught, it went outside unwrapped: the calling test saw a foreign exception
    // without the path and the run identifier, while the temporary file stayed lying in the directory and pretended
    // to be unfinished evidence. So the permission denial is caught too, and the cleaning of one's own
    // temporary file is done in both cases.
    //
    // Why the causes of the refusal are separated in the text. "The file already exists" and "the write is blocked
    // by permissions" are different events with different human actions. In the first case the attempt is already
    // recorded and a free attempt number is needed; in the second the write did not take place at all and one has
    // to sort out the permissions on the path. One common text "either this or that" forced a human
    // to guess, so each event is now called by its own name. The third case, an input/output
    // error without the final file on disk, is not given out as either of the two and is named honestly.
    private string WriteSingleShotBytes(string relativePath, byte[] exactBytes)
    {
        // The path is checked for leaving the write directory: it has no right to lead outside.
        var path = ResolveInsideWriteRoot(relativePath);

        // The directory for the file is created if it does not exist yet.
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // The temporary file lies next to the final one: the same device, so the rename is cheap.
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + TemporaryWriteSuffix;

        try
        {
            // The temporary file is created only if it does not exist yet and is given to nobody for reading.
            using (var stream = new FileStream(
                temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                // The bytes go into the stream as they are, without a single conversion.
                stream.Write(exactBytes, 0, exactBytes.Length);

                // The buffers are flushed before the rename so that the final file is complete.
                stream.Flush();
            }

            // The final file becomes visible as a whole; an existing path gives an error, not overwriting.
            File.Move(temporaryPath, path);
        }
        catch (IOException error)
        {
            // The cleaning concerns ONLY the temporary file of this write: primary evidence is not deleted.
            TryDeleteOwnTemporaryFile(temporaryPath);

            // The two events are distinguished by one observable sign: whether the final file already lies on disk.
            var finalFileAlreadyOnDisk = File.Exists(path);

            // The refusal is visible as an exception with the exact path; there is no silent "wrote nothing".
            throw new ExperimentAttemptOwnershipRefusedException(string.Join("\n",
                "ОДНОКРАТНЫЙ ФАЙЛ ДОКАЗАТЕЛЬСТВА НЕ ЗАПИСАН.",
                "Файл: " + path,
                finalFileAlreadyOnDisk
                    // The final file is in place: the attempt is already recorded, and overwriting would erase the observation.
                    ? "Почему нельзя: файл доказательства уже существует," +
                      " однократное доказательство не перезаписывается."
                    // There is no final file: the write did not take place, and giving this out as "already exists" is forbidden.
                    : "Почему нельзя: запись файла доказательства не удалась," +
                      " итогового файла на диске нет.",
                "Сообщение файловой системы: " + error.Message,
                "Опознание этого прогона: " + CurrentRunIdentifier), error);
        }
        catch (UnauthorizedAccessException error)
        {
            // The same cleaning: a permission denial has no right to leave a temporary file behind either.
            TryDeleteOwnTemporaryFile(temporaryPath);

            // A permission denial is called by its own name: it is not "the file already exists" but a ban on access.
            throw new ExperimentAttemptOwnershipRefusedException(string.Join("\n",
                "ОДНОКРАТНЫЙ ФАЙЛ ДОКАЗАТЕЛЬСТВА НЕ ЗАПИСАН.",
                "Файл: " + path,
                "Почему нельзя: запись заблокирована правами," +
                " у прогона нет доступа к этому пути.",
                "Сообщение файловой системы: " + error.Message,
                "Опознание этого прогона: " + CurrentRunIdentifier), error);
        }

        // A human learns of the write location at the very first file written.
        ShowNoticeOnce();

        // The full path is returned so that the test can refer to it in the journal.
        return path;
    }

    /// <summary>Deletes exactly its own temporary write file and nothing except it.</summary>
    /// <param name="temporaryPath">The full path of the temporary file of this write.</param>
    private static void TryDeleteOwnTemporaryFile(string temporaryPath)
    {
        // Cleaning is allowed only for a path with the temporary write tail: this is protection from deleting evidence.
        if (!temporaryPath.EndsWith(TemporaryWriteSuffix, StringComparison.Ordinal)) return;

        try
        {
            // The file is deleted if it remained after a failed write.
            File.Delete(temporaryPath);
        }
        catch (IOException)
        {
            // An unfinished cleaning of a temporary file is not a loss of evidence.
        }
        catch (UnauthorizedAccessException)
        {
            // A permission denial when cleaning a temporary file is not a loss of evidence either.
        }
    }

    /// <summary>Brings a relative name to a full path and rejects leaving the write directory.</summary>
    /// <param name="relativePath">The file name inside the write directory of this run.</param>
    //
    // What trouble this closes. Joining the write directory with a relative name does not by itself
    // hold the boundary: the name `..\..\чужое.json` ("someone else's") or an absolute path leads the write outside, and
    // the run calmly writes into someone else's attempt or into an arbitrary place on the disk. So the full path
    // is compared with the write directory, and leaving it is rejected with a visible exception.
    private string ResolveInsideWriteRoot(string relativePath)
    {
        // An empty file name cannot be evidence and is rejected at once.
        if (string.IsNullOrWhiteSpace(relativePath))
            throw new EvidencePathEscapesWriteRootException(string.Join("\n",
                "ИМЯ ФАЙЛА ДОКАЗАТЕЛЬСТВА ПУСТОЕ.",
                "Каталог записи: " + _writeRoot,
                "Что делать: передать имя файла внутри каталога записи."));

        // An absolute path or a root separator is no longer a name inside the write directory.
        if (Path.IsPathRooted(relativePath))
            throw new EvidencePathEscapesWriteRootException(string.Join("\n",
                "ПУТЬ ДОКАЗАТЕЛЬСТВА ВЫВОДИТ ЗА КАТАЛОГ ЗАПИСИ.",
                "Запрошенный путь: " + relativePath,
                "Каталог записи: " + _writeRoot,
                "Почему нельзя: абсолютный путь пишет вне каталога этого прогона.",
                "Что делать: передать относительное имя файла внутри каталога записи."));

        // The full path is computed from the write directory and is normalised together with the `..` parts.
        var candidate = Path.GetFullPath(Path.Combine(_writeRoot, relativePath));

        // The boundary of the write directory is set by its full path with a separator at the end.
        var boundary = _writeRoot.EndsWith(Path.DirectorySeparatorChar)
            ? _writeRoot
            : _writeRoot + Path.DirectorySeparatorChar;

        // The path must begin with this boundary: otherwise it lies outside the write directory.
        if (!candidate.StartsWith(boundary, StringComparison.OrdinalIgnoreCase))
            throw new EvidencePathEscapesWriteRootException(string.Join("\n",
                "ПУТЬ ДОКАЗАТЕЛЬСТВА ВЫВОДИТ ЗА КАТАЛОГ ЗАПИСИ.",
                "Запрошенный путь: " + relativePath,
                "Он указывает сюда: " + candidate,
                "Каталог записи: " + _writeRoot,
                "Почему нельзя: запись вне каталога прогона затирает чужие наблюдения.",
                "Что делать: передать относительное имя файла внутри каталога записи."));

        // The checked full path is given to the calling code.
        return candidate;
    }

    /// <summary>Answers whether the write directory is occupied and explains to a human by whom exactly.</summary>
    /// <param name="directory">The write directory being checked.</param>
    //
    // Returns null when the directory is free; otherwise the human-readable reason for the occupancy.
    private static string? DescribeOccupiedAttempt(string directory)
    {
        // An absent directory cannot be occupied.
        if (!Directory.Exists(directory)) return null;

        // The ownership marker is direct proof that the directory has already been claimed by someone.
        var markerPath = Path.Combine(directory, AttemptOwnerMarkerFileName);

        if (File.Exists(markerPath))
        {
            // The identifier of the owning run is read from the marker for the human-readable message.
            var owner = TryReadMarkerRunIdentifier(markerPath);

            // The presence of the completion file distinguishes a completed attempt from an interrupted one.
            var completed = File.Exists(Path.Combine(directory, AttemptCompletionFileName));

            // The reason names the owner and the state of the attempt, not simply "occupied".
            return completed
                ? "каталог принадлежит прогону " + owner + ", попытка уже завершена"
                : "каталог принадлежит прогону " + owner + ", завершения попытки нет: попытка прервана";
        }

        // There is no marker but there are files: this is an attempt started by code without an ownership claim.
        var existingFiles = Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Length;

        // A non-empty directory without a marker must not be touched: it is someone else's or an interrupted attempt.
        if (existingFiles > 0)
            return "каталог непустой и без маркера владения, файлов внутри: " + existingFiles;

        // An empty directory without a marker is free: writing there erases nothing.
        return null;
    }

    /// <summary>Reads the identifier of the owning run from the marker or honestly says that it could not.</summary>
    /// <param name="markerPath">The full path of the ownership marker file.</param>
    private static string TryReadMarkerRunIdentifier(string markerPath)
    {
        try
        {
            // The marker is read as a whole: it is short and machine-made.
            var node = JsonNode.Parse(File.ReadAllText(markerPath));

            // The run identifier field is taken as text if the marker was parsed.
            var value = node?["run_id"]?.GetValue<string>();

            // An empty or absent field is honestly called unknown.
            return string.IsNullOrWhiteSpace(value) ? "неизвестный (маркер без опознания)" : value;
        }
        catch (Exception)
        {
            // An unreadable marker does not make the directory free: it stays occupied.
            return "неизвестный (маркер не читается)";
        }
    }

    /// <summary>Atomically claims the write directory with the ownership marker file.</summary>
    /// <param name="repositoryRoot">The root of the project repository: needed for the identification and the tree flag.</param>
    /// <param name="declaredDirectory">The assigned directory: it goes into the marker as the source.</param>
    /// <param name="writeRoot">The write directory being claimed by this run.</param>
    /// <param name="failureReason">The human-readable reason for the failure when the claim did not succeed.</param>
    private static bool TryCaptureAttemptOwnership(
        string repositoryRoot, string declaredDirectory, string writeRoot, out string failureReason)
    {
        // The full path of the ownership marker file inside the directory being claimed.
        var markerPath = Path.Combine(writeRoot, AttemptOwnerMarkerFileName);

        try
        {
            // The write directory is created before the claim: the marker itself must lie inside it.
            Directory.CreateDirectory(writeRoot);

            // The content of the marker is prepared in advance so that the claim takes a minimum of time.
            var payload = BuildOwnerMarkerPayload(repositoryRoot, declaredDirectory, writeRoot);

            // The mode "create only if the file does not exist yet" and the ban on shared access are the
            // atomic claim itself: of two simultaneous runs exactly one gets the marker.
            using var stream = new FileStream(markerPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);

            // The marker is written without a byte order mark and with a line break at the end.
            var bytes = Utf8WithoutByteOrderMark.GetBytes(payload + "\n");

            // The bytes of the marker go to disk.
            stream.Write(bytes, 0, bytes.Length);

            // The buffers are flushed: another run must see the marker already complete.
            stream.Flush();

            // The reason for the failure is empty because the claim succeeded.
            failureReason = string.Empty;

            // The ownership is obtained by this run.
            return true;
        }
        catch (IOException error)
        {
            // Most often this is a lost race: another run managed to create the marker.
            failureReason = "маркер владения захватить не удалось (" + error.Message + ")";

            // The ownership is not obtained.
            return false;
        }
        catch (UnauthorizedAccessException error)
        {
            // The permissions on the write directory also refuse honestly, not silently.
            failureReason = "каталог записи недоступен для захвата (" + error.Message + ")";

            // The ownership is not obtained.
            return false;
        }
    }

    /// <summary>Assembles the content of the ownership marker: what exactly this claim is linked with.</summary>
    /// <param name="repositoryRoot">The root of the project repository.</param>
    /// <param name="declaredDirectory">The assigned directory of the experiment.</param>
    /// <param name="writeRoot">The write directory of this run.</param>
    private static string BuildOwnerMarkerPayload(
        string repositoryRoot, string declaredDirectory, string writeRoot)
    {
        // The marker links the run with the write address and with the circumstances of the launch.
        var marker = new JsonObject
        {
            ["run_id"] = CurrentRunIdentifier,                                     // Who owns the directory.
            ["declared_directory"] = declaredDirectory,                            // What the experiment card assigned.
            ["write_root"] = writeRoot,                                            // Where the run actually writes.
            ["source"] = ReadEnvironmentOrDefault(                                 // The source of the task: a card or an experiment.
                "XIIGEN_EVIDENCE_SOURCE", () => DescribeSourceFromPath(repositoryRoot, declaredDirectory)),
            ["dirty_worktree"] = TryReadWorktreeDirtyFlag(repositoryRoot),         // The flag of a dirty working tree.
            ["build_intent"] = ReadEnvironmentOrDefault(                           // The build intent of this run.
                "XIIGEN_EVIDENCE_BUILD_INTENT", () => "не задано"),
            ["test_project"] = ReadEnvironmentOrDefault(                            // The test project of this run.
                "XIIGEN_EVIDENCE_TEST_PROJECT", () => "не задано"),
            ["test_filter"] = ReadEnvironmentOrDefault(                             // The test filter of this run.
                "XIIGEN_EVIDENCE_TEST_FILTER", () => "не задано"),
            ["captured_utc"] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"), // The claim time in universal time.
            ["process_id"] = Environment.ProcessId,                                // Which process holds the directory.
            ["пояснение"] = "Этот файл означает исключительное владение каталогом попытки." +
                " Пока он здесь, другой прогон в этот каталог не пишет." +
                " Отсутствие файла завершения рядом означает прерванную попытку." +
                " Стойкость к потере питания не обещается.",
        };

        // The marker is given as indented text: both a human and a machine read it.
        return marker.ToJsonString(MarkerJsonOptions);
    }

    /// <summary>Describes the source of the task by the relative path of the assigned directory.</summary>
    /// <param name="repositoryRoot">The root of the project repository.</param>
    /// <param name="declaredDirectory">The assigned directory of the experiment.</param>
    private static string DescribeSourceFromPath(string repositoryRoot, string declaredDirectory)
    {
        try
        {
            // The relative path inside the repository is what identifies the card or the experiment.
            return Path.GetRelativePath(repositoryRoot, declaredDirectory).Replace('\\', '/');
        }
        catch (Exception)
        {
            // If the path cannot be reduced to a relative one, the full path is honestly given.
            return declaredDirectory;
        }
    }

    /// <summary>Asks the repository whether there are uncommitted changes in the working tree.</summary>
    /// <param name="repositoryRoot">The root of the project repository.</param>
    //
    // Why this is a separate query and not part of the already accepted query about tracked files.
    // The query about tracked files is accepted work that decides the question of being published.
    // Changing it for the sake of a new marker field means risking accepted behaviour, so the dirty
    // tree flag is asked with its own short query. Untracked files are deliberately
    // not counted here: enumerating them over a large tree is expensive, while what matters for the marker is the fact
    // of uncommitted edits.
    private static string TryReadWorktreeDirtyFlag(string repositoryRoot)
    {
        try
        {
            // The query only reads the state of the working tree and changes nothing.
            var startInfo = new ProcessStartInfo("git")
            {
                WorkingDirectory = repositoryRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            // The short status format without enumerating untracked files.
            startInfo.ArgumentList.Add("status");
            startInfo.ArgumentList.Add("--porcelain");
            startInfo.ArgumentList.Add("--untracked-files=no");

            // Launching the query: the absence of the process is considered unknown, not clean.
            using var process = Process.Start(startInfo);
            if (process is null) return "не определено";

            // The output is read completely: for a dirty tree it is short.
            var output = process.StandardOutput.ReadToEnd();

            // The error stream is read out too, otherwise the process may wait on a full buffer.
            _ = process.StandardError.ReadToEnd();

            // A hung query is stopped, and the answer is considered unknown.
            if (!process.WaitForExit(RepositoryProbeTimeoutMilliseconds))
            {
                try { process.Kill(entireProcessTree: true); } catch { /* already finished */ }
                return "не определено";
            }

            // A non-zero return code means that the repository's answer is invalid.
            if (process.ExitCode != 0) return "не определено";

            // A non-empty output means uncommitted changes in the working tree.
            return string.IsNullOrWhiteSpace(output) ? "нет" : "да";
        }
        catch (Exception)
        {
            // Any failure of the query is the unknown, not a claim that the tree is clean.
            return "не определено";
        }
    }

    /// <summary>Reads an environment variable or returns the default value.</summary>
    /// <param name="name">The name of the environment variable.</param>
    /// <param name="fallback">What to substitute when the variable is empty or absent.</param>
    private static string ReadEnvironmentOrDefault(string name, Func<string> fallback)
    {
        // The value is taken from the process environment.
        var value = Environment.GetEnvironmentVariable(name);

        // An empty or absent variable is replaced with the default value.
        return string.IsNullOrWhiteSpace(value) ? fallback() : value;
    }

    /// <summary>Answers whether the directory is recognised as a published observation, and why.</summary>
    /// <param name="repositoryRoot">The root of the project repository.</param>
    /// <param name="directory">The evidence directory being checked.</param>
    /// <param name="reason">The human-readable reason for the verdict.</param>
    public static bool IsPublishedEvidenceDirectory(string repositoryRoot, string directory, out string reason)
    {
        // First we ask the repository itself: this is the literal definition of being published.
        if (TryCountTrackedFiles(repositoryRoot, directory, out var trackedCount))
        {
            // The repository tracks files inside the directory, so the directory is published.
            if (trackedCount > 0)
            {
                reason = $"хранилище отслеживает внутри каталога файлов: {trackedCount}";
                return true;
            }

            // The repository answered and tracks nothing inside the directory, so the directory is free.
            reason = "хранилище не отслеживает внутри каталога ни одного файла";
            return false;
        }

        // The repository is unavailable. There is only one cautious side: a non-empty directory is considered someone else's.
        var existingFiles = Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Length
            : 0;

        // A non-empty directory without the repository's answer must not be touched: it may be an observation.
        if (existingFiles > 0)
        {
            reason = "ответ хранилища недоступен, а каталог уже содержит файлов: " + existingFiles;
            return true;
        }

        // An empty or absent directory has nothing to erase: writing there is safe.
        reason = "ответ хранилища недоступен, но каталог пуст или отсутствует";
        return false;
    }

    /// <summary>Builds a fresh run directory inside the ignored test results.</summary>
    /// <param name="repositoryRoot">The root of the project repository.</param>
    /// <param name="declaredDirectory">The assigned directory: the identifying name is taken from it.</param>
    private static string BuildFreshRunDirectory(string repositoryRoot, string declaredDirectory)
    {
        // The identifying name is assembled from the relative path of the assigned directory.
        var relative = Path.GetRelativePath(repositoryRoot, declaredDirectory);

        // The path separators turn into hyphens: one readable folder name comes out.
        var marker = relative.Replace(Path.DirectorySeparatorChar, '-').Replace('/', '-');

        // A timestamp in universal time: the order of the runs is visible from the name.
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmssfff'Z'");

        // A short unique tail: two simultaneous runs will not collide.
        var unique = Guid.NewGuid().ToString("N")[..8];

        // The test results folder is ignored by the repository, so the run publishes nothing.
        return Path.Combine(
            repositoryRoot, "Tests", "TestResults", "experiment-evidence", marker, $"run-{stamp}-{unique}");
    }

    /// <summary>Asks the repository how many files inside the directory it tracks.</summary>
    /// <param name="repositoryRoot">The root of the project repository.</param>
    /// <param name="directory">The evidence directory being checked.</param>
    /// <param name="count">The number of tracked files, if an answer was received.</param>
    private static bool TryCountTrackedFiles(string repositoryRoot, string directory, out int count)
    {
        // Until an answer is received we consider that no tracked files are found.
        count = 0;

        try
        {
            // The path is given relative to the root: this way the query does not depend on the drive letter.
            var relative = Path.GetRelativePath(repositoryRoot, directory).Replace('\\', '/');

            // Going outside the repository root means that asking the repository is pointless.
            if (relative.StartsWith("..", StringComparison.Ordinal)) return false;

            // The query only reads the list of tracked files and changes nothing.
            var startInfo = new ProcessStartInfo("git")
            {
                WorkingDirectory = repositoryRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            // An enumeration of the tracked paths inside the directory, the separator is a null byte.
            startInfo.ArgumentList.Add("ls-files");
            startInfo.ArgumentList.Add("-z");
            startInfo.ArgumentList.Add("--");
            startInfo.ArgumentList.Add(relative);

            // Launching the query: the absence of the process is considered the repository being unavailable.
            using var process = Process.Start(startInfo);
            if (process is null) return false;

            // The output is read completely: the list of paths is short.
            var output = process.StandardOutput.ReadToEnd();

            // The error stream is read out too, otherwise the process may wait on a full buffer.
            _ = process.StandardError.ReadToEnd();

            // A hung query is stopped, and the answer is considered not received.
            if (!process.WaitForExit(RepositoryProbeTimeoutMilliseconds))
            {
                try { process.Kill(entireProcessTree: true); } catch { /* already finished */ }
                return false;
            }

            // A non-zero return code means that the repository's answer is invalid.
            if (process.ExitCode != 0) return false;

            // Empty parts are discarded: only real tracked paths remain.
            count = output.Split('\0', StringSplitOptions.RemoveEmptyEntries).Length;
            return true;
        }
        catch (Exception)
        {
            // Any failure of the query is an unavailable answer, not a permission to write.
            return false;
        }
    }

    /// <summary>Shows the message about the write directory once per run.</summary>
    private void ShowNoticeOnce()
    {
        // The latch does not let the message repeat on each written file.
        if (Interlocked.Exchange(ref _noticeAlreadyShown, 1) != 0) return;

        // The message gets into the test output, so there is no silent write.
        Console.WriteLine(Notice);

        // The same message stays next to the run's files as a separate hint file.
        try
        {
            Directory.CreateDirectory(_writeRoot);
            File.WriteAllText(
                // The name is taken from the constant of this same class: there is one literal in the tree.
                Path.Combine(_writeRoot, EvidenceLocationHintFileName),
                Notice + "\n",
                Utf8WithoutByteOrderMark);
        }
        catch (IOException)
        {
            // The hint is not evidence: its absence does not break the run.
        }
    }
}
