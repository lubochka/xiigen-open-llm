// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

// THE SCOPE OF AN EXPERIMENT ATTEMPT. One small object that closes two gaps in the ownership of an attempt.
//
// The first gap, in human words. The evidence sink can atomically claim the attempt
// directory, but the tests kept it in a lazy field: the sink was born at the FIRST write of evidence.
// By its meaning a receipt is written after the measured work, so the attempt address was claimed only AFTER
// the data preparation and training. A loser in the race for the directory learned of the refusal when all
// the expensive work was already done, and sometimes had no time to record anything at all. Here the claim is moved into
// the constructor: it is performed at once and before any preparation.
//
// The second gap. The sink has a ready way to mark an attempt as completed, but not a single
// caller called it. Because of this any successfully finished attempt stayed "interrupted" forever:
// no completion file appeared next to the ownership marker, and the next run had to refuse
// and go to a fresh directory. Here the completion is written exactly once, when the scope is released.
//
// Why this is precisely a scope class and not a call inside the test. The test receives this scope as
// a class fixture: the test framework creates the fixture EARLIER than the constructor of the test class and
// earlier than any data preparation, and releases it ONCE after the last test of the class. So
// "the claim before training" and "one completion per attempt" are ensured by the very order of the object's life,
// not by the discipline of the author of each separate test.
//
// What this mechanism does NOT promise. It does not promise resistance to a power loss: if the machine is switched off
// in the middle of writing, the file system may leave the directory in any intermediate state. It also
// does not change A SINGLE byte of the content of the evidence: normalisation is still done by the test itself, and
// the address of the evidence being published stays the one assigned by the experiment card.

/// <summary>A refusal to occupy an attempt scope: this owner already has an uncompleted scope.</summary>
public sealed class ExperimentAttemptScopeAlreadyOwnedException : Exception
{
    /// <summary>Creates a refusal with a ready human-readable explanation.</summary>
    /// <param name="message">The text of the refusal: who the owner is, what is already occupied and why a repeat is forbidden.</param>
    public ExperimentAttemptScopeAlreadyOwnedException(string message) : base(message)
    {
    }
}

/// <summary>A refusal to write evidence after the attempt is completed: the evidence count has already been taken.</summary>
public sealed class ExperimentAttemptScopeCompletedException : Exception
{
    /// <summary>Creates a refusal with a ready human-readable explanation.</summary>
    /// <param name="message">The text of the refusal: who the owner is, where the write was going and why it is late.</param>
    public ExperimentAttemptScopeCompletedException(string message) : base(message)
    {
    }
}

/// <summary>A claimed experiment attempt: the ownership is taken at once, the completion is written once.</summary>
public class ExperimentAttemptScope : IDisposable
{
    /// <summary>The name of the sink's hint file: it is a service file and is not evidence of the experiment.</summary>
    //
    // Why there is a REFERENCE here and not a string. Formerly the name had two owners: the sink wrote it in
    // as a literal at the place of use, while the attempt scope kept its own copy, because
    // there was nothing to read from the sink. Now the sink has a PUBLIC constant, public
    // precisely because the reflection guard looks for it among the public static fields and would not find
    // a private one, and this member is kept as its alias. Exactly one literal remains in the tree.
    //
    // What the alias does NOT do: it does not cancel the copy of the value. A constant is substituted at
    // build time and is laid into the metadata of the consumer, so the value is physically present
    // twice. The single ownership rests not on how the constant is built but on the assembly
    // layout: both types are compiled into one assembly and are always rebuilt together, so
    // they have nowhere to diverge. If they are ever spread over different assemblies, the copy here may
    // become outdated relative to the sink's constant; that is why the equality guard has two live cases,
    // and the second is exactly this one. A detailed analysis lies at the equality assertion itself in the ownership
    // checks.
    //
    // Why the member is kept at all and not deleted. The places of use outside the guard rely on it:
    // building the path to the hint and the refusal text in the ownership checks, and also the enumeration
    // of service names below in this same class: the hint is a service file and not evidence of the experiment,
    // so the evidence count does not count it. Deleting the member would rewrite these places without a gain.
    public const string EvidenceLocationHintFileName = ExperimentEvidenceSink.EvidenceLocationHintFileName;

    /// <summary>The tail of the temporary write file name: such files are not evidence yet.</summary>
    //
    // Open to the outside for the same reason: the guard compares this tail with the sink's constant
    // by reflection, and the expectation must live in one place, not be repeated in the guard itself.
    public const string TemporaryWriteSuffix = ".частичная-запись";

    /// <summary>The settings for writing the completion: Russian text stays readable for a human.</summary>
    private static readonly JsonSerializerOptions CompletionJsonOptions = new()
    {
        WriteIndented = true,                             // A human reads the completion file, so indents are needed.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Russian explanations are not turned into \uXXXX.
    };

    /// <summary>The occupied owners in this process: one owner has one uncompleted scope.</summary>
    //
    // Why this list is needed. The static field of the scope in a test class is filled by the constructor
    // of the fixture. If a fixture of the same class is built in this process a second time while the first
    // scope is not yet completed, a silent interception of the field would erase the reference to the live attempt. Then
    // the completion would go to the wrong place, and the attempt would look interrupted again. So a second claim
    // by the same owner is rejected with a visible exception BEFORE the field is overwritten.
    private static readonly Dictionary<string, ExperimentAttemptScope> ActiveOwners =
        new(StringComparer.Ordinal);

    /// <summary>The evidence sink of this attempt: it has already claimed the write directory.</summary>
    private readonly ExperimentEvidenceSink _evidence;

    /// <summary>The human-readable name of the scope owner: by it a human recognises the test.</summary>
    private readonly string _ownerName;

    /// <summary>The time the attempt was claimed, in universal time: it goes into the completion file.</summary>
    private readonly DateTime _capturedUtc;

    /// <summary>The one-time latch of the completion: a second release does not write a second file.</summary>
    private int _completionAlreadyAttempted;

    /// <summary>The full path of the written completion file, or null while there has been no completion.</summary>
    private string? _completionFilePath;

    /// <summary>Claims the attempt directory immediately, before the data preparation and training.</summary>
    /// <param name="repositoryRoot">The root of the project's working copy.</param>
    /// <param name="declaredDirectory">The evidence directory assigned by the experiment card.</param>
    /// <param name="ownerName">The human-readable name of the owner: usually the name of the test class.</param>
    //
    // Why the claim stands right in the constructor and not at the first access to the sink. Claiming the address
    // must be the first action of the attempt: only then does a loser in the race learn of the refusal before
    // it prepares the data and starts training. A lazy field by definition does not give this.
    public ExperimentAttemptScope(string repositoryRoot, string declaredDirectory, string ownerName)
    {
        // An empty owner name does not let a human understand which test holds the attempt.
        if (string.IsNullOrWhiteSpace(ownerName))
            throw new ArgumentException("Имя владельца области попытки пусто.", nameof(ownerName));

        // The owner name is remembered for the messages and for the completion file.
        _ownerName = ownerName;

        // The owner's slot is occupied BEFORE the directory is claimed: this way a second claim is rejected before the work.
        ClaimOwnerSlot(ownerName);

        try
        {
            // This is the early claim: the sink atomically occupies the write directory of this attempt.
            _evidence = ExperimentEvidenceSink.ForDeclaredDirectory(repositoryRoot, declaredDirectory);
        }
        catch
        {
            // The claim failed, so the owner's slot is released, otherwise a repeat would be blocked forever.
            ReleaseOwnerSlot(ownerName);

            // The sink's original refusal goes outside without substitution: its text is already human-readable.
            throw;
        }

        // The claim time is recorded right after the directory is successfully owned.
        _capturedUtc = DateTime.UtcNow;
    }

    /// <summary>The evidence sink of this attempt: the test writes evidence only through it.</summary>
    //
    // Why the scope gives the sink outside. The test must not create a second sink: a second
    // sink would mean a second attempt to claim the same address. So the claimed sink
    // is given out as it is, and all the writes of evidence go through it.
    //
    // Why the sink is no longer given out after the completion. The evidence count is taken at the moment of completion.
    // Evidence written after the completion will not enter this count, and the completion file will become wrong
    // without any sign, that is, the number will again start quietly lying. So a late write
    // is rejected with a visible refusal, not admitted silently.
    public ExperimentEvidenceSink Evidence
    {
        get
        {
            // The completion latch is already closed, so the evidence count has been taken and it is too late to add evidence.
            if (Volatile.Read(ref _completionAlreadyAttempted) != 0)
                throw new ExperimentAttemptScopeCompletedException(string.Join("\n",
                    "ОБРАЩЕНИЕ К ПРИЁМНИКУ ПОСЛЕ ЗАВЕРШЕНИЯ ПОПЫТКИ ОТКЛОНЕНО.",
                    "Владелец: " + _ownerName,
                    "Каталог записи: " + _evidence.WriteRoot,
                    "Почему нельзя: счёт улик снят в момент завершения, и улика, записанная после," +
                    " в него не войдёт; завершение стало бы неверным без признака.",
                    "Что делать: писать улики до освобождения области либо начать новую попытку."));

            // Before the completion the sink is given out as it is: all the writes of evidence go through it.
            return _evidence;
        }
    }

    /// <summary>The human-readable name of the owner of this attempt scope.</summary>
    public string OwnerName => _ownerName;

    /// <summary>The directory into which this attempt actually writes evidence.</summary>
    public string WriteRoot => _evidence.WriteRoot;

    /// <summary>True after the completion of the attempt has been written exactly once.</summary>
    public bool AttemptCompleted => _completionFilePath is not null;

    /// <summary>The full path of the attempt's completion file, or null while there has been no completion.</summary>
    public string? CompletionFilePath => _completionFilePath;

    /// <summary>Puts the final point in the attempt: one completion file and the release of the owner's slot.</summary>
    //
    // Why a completion error is rethrown outside and not muffled. A lost completion is
    // exactly the defect that is being repaired here: without a completion file a completed attempt again
    // looks interrupted. So the cause is first appended to the run journal, so that it stays
    // next to the evidence, and only then does the exception go outside as a visible refusal.
    public void Dispose()
    {
        // A repeated release does not write a second completion file and does not fail.
        if (Interlocked.Exchange(ref _completionAlreadyAttempted, 1) != 0) return;

        try
        {
            // The payload of the completion is prepared before writing: who completed it, when and how much evidence there is.
            var payload = BuildCompletionPayload();

            // A one-time write of the completion file: a second attempt to complete the same attempt is an error.
            _completionFilePath = _evidence.CompleteAttempt(payload);
        }
        catch (Exception error)
        {
            // The cause of the failure is saved next to the evidence so that a human sees it without a transcript.
            TryAppendCompletionFailureToJournal(error);

            // A completion failure is visible outside: a silently lost completion is impermissible here.
            throw;
        }
        finally
        {
            // The owner's slot is released in any outcome, otherwise a repeat in this process would be closed.
            ReleaseOwnerSlot(_ownerName);

            // There is no need to request the release of managed resources: the scope holds none.
            GC.SuppressFinalize(this);
        }
    }

    /// <summary>Occupies the owner's slot or rejects a second claim with a visible exception.</summary>
    /// <param name="ownerName">The human-readable name of the owner of the attempt scope.</param>
    private void ClaimOwnerSlot(string ownerName)
    {
        // The list of owners is shared by the whole process, so access to it goes under a lock.
        lock (ActiveOwners)
        {
            // An already occupied slot means a live uncompleted scope of the same owner.
            if (ActiveOwners.TryGetValue(ownerName, out var existing))
                throw new ExperimentAttemptScopeAlreadyOwnedException(string.Join("\n",
                    "ВТОРАЯ ОБЛАСТЬ ПОПЫТКИ ТОГО ЖЕ ВЛАДЕЛЬЦА ОТКЛОНЕНА.",
                    "Владелец: " + ownerName,
                    "Незавершённая область уже пишет сюда: " + existing.WriteRoot,
                    "Почему нельзя: перехват статического поля стёр бы ссылку на живую попытку," +
                    " и её завершение ушло бы не туда; попытка снова выглядела бы прерванной.",
                    "Что делать: завершить первую область до создания второй."));

            // The slot is occupied by this scope: from this moment the owner counts as live.
            ActiveOwners[ownerName] = this;
        }
    }

    /// <summary>Releases the owner's slot if it still belongs to this scope.</summary>
    /// <param name="ownerName">The human-readable name of the owner of the attempt scope.</param>
    private void ReleaseOwnerSlot(string ownerName)
    {
        // The list of owners is shared by the whole process, so access to it goes under a lock.
        lock (ActiveOwners)
        {
            // Only one's own slot is removed: this check does not touch someone else's live scope.
            if (ActiveOwners.TryGetValue(ownerName, out var existing) && ReferenceEquals(existing, this))
                ActiveOwners.Remove(ownerName);
        }
    }

    /// <summary>Assembles a human-readable outcome of the attempt for the completion file.</summary>
    private string BuildCompletionPayload()
    {
        // The files of the write directory are recounted at the moment of completion: service files are counted separately.
        //
        // Why a success and a failure of the recount are distinguished here. If the directory enumeration failed,
        // the real number of files is UNKNOWN. Writing zero instead of an unknown number would mean
        // telling the reader "the directory is empty", that is, lying in exactly the way that this repair
        // fixes. So on a failure the counters go into the completion file as empty values, next to them
        // a recount failure field with the kind of error appears, and the cause is appended to the journal.
        var counted = TryCountWriteRootFiles(out var totalFiles, out var evidenceFiles, out var countFailure);

        // The cause of a failed recount is saved next to the evidence, otherwise it would be lost entirely.
        if (!counted && countFailure is not null) TryAppendCountFailureToJournal(countFailure);

        // The outcome links the owner, the run, the time and the observed volume of evidence of this attempt.
        var completion = new JsonObject
        {
            ["владелец"] = _ownerName,                                              // Who completed the attempt.
            ["прогон"] = _evidence.OwnerRunIdentifier,                              // The identifier of the owning run.
            ["захвачено_utc"] = FormatUtc(_capturedUtc),                            // When the attempt was claimed.
            ["завершено_utc"] = FormatUtc(DateTime.UtcNow),                         // When the attempt was completed.
            ["назначенный_каталог"] = _evidence.DeclaredDirectory,                  // What the experiment card assigned.
            ["каталог_записи"] = _evidence.WriteRoot,                               // Where the attempt actually wrote.
            ["уведён_из_опубликованного"] = _evidence.RedirectedFromPublishedEvidence, // A checking run on top of a publication.
            ["уведён_из_занятого"] = _evidence.RedirectedFromOccupiedAttempt,        // A departure from an occupied attempt.
            // The file count of the write directory is either an observed number or empty when the recount failed.
            ["файлов_всего"] = counted ? totalFiles : null,

            // The same for the evidence count: empty means "unknown", not "there is no evidence".
            ["файлов_доказательств"] = counted ? evidenceFiles : null,

            // The field appears only when the recount failed, and names the kind of error to a human.
            ["пересчёт_не_удался"] = counted
                ? null
                : "Пересчёт файлов каталога записи отказал, поэтому счёт неизвестен. Род ошибки: "
                    + (countFailure?.GetType().Name ?? "неизвестен") + ". Сообщение: "
                    + (countFailure?.Message.Replace("\r", " ").Replace("\n", " ") ?? "нет") + ".",

            // An explanation for a human; when the recount failed it says directly that the count is unknown.
            ["пояснение"] = "Этот файл означает завершённую попытку." +
                " Пока его нет рядом с маркером владения, попытка считается прерванной." +
                (counted
                    ? " Счёт файлов снят в момент завершения; сам файл завершения в него не входит."
                    : " Счёт файлов НЕИЗВЕСТЕН: пересчёт каталога записи отказал, поэтому счётчики" +
                      " оставлены пустыми, а не нулевыми; причина отказа дописана в журнал прогона." +
                      " Само завершение при этом записано: неудачный пересчёт не отменяет завершения.") +
                " Стойкость к потере питания не обещается.",
        };

        // The outcome is given as text with a line break at the end: this is how both a human and a machine read it.
        return completion.ToJsonString(CompletionJsonOptions) + "\n";
    }

    /// <summary>Tries to count the files of the write directory: all of them and separately those that are evidence.</summary>
    /// <param name="totalFiles">How many files are visible in the write directory; on a failure the value is meaningless.</param>
    /// <param name="evidenceFiles">How many of them are not service files; on a failure the value is meaningless.</param>
    /// <param name="failure">The cause of a failed recount, or empty if the recount succeeded.</param>
    /// <returns>True if the recount succeeded and the counters can be trusted.</returns>
    //
    // Why a success flag is returned and not simply the numbers. A failure of the directory enumeration means
    // that the number of files is unknown. The former form swallowed the failure and left zeros, and zero reads
    // as "the directory is empty", that is, the unknown was given out as observed. Now the failure is visible
    // to the caller, and the caller must write an empty value instead of zero.
    private bool TryCountWriteRootFiles(out int totalFiles, out int evidenceFiles, out Exception? failure)
    {
        // Before the recount the counters are set to zero, but they can be trusted only on a successful return.
        totalFiles = 0;
        evidenceFiles = 0;

        // As long as there has been no failure, the cause is empty.
        failure = null;

        try
        {
            // An absent write directory is a successfully observed zero, not a recount failure.
            if (!Directory.Exists(_evidence.WriteRoot)) return true;

            // All the files of the write directory are enumerated, including nested subdirectories.
            foreach (var file in EnumerateWriteRootFiles(_evidence.WriteRoot))
            {
                // Each file found increases the total count.
                totalFiles++;

                // The sink's service files are not evidence of the experiment and do not enter the evidence count.
                if (!IsServiceFile(Path.GetFileName(file))) evidenceFiles++;
            }

            // The enumeration reached the end, so both counters can be trusted.
            return true;
        }
        catch (IOException error)
        {
            // An input/output failure: the count is unknown, and the cause goes outside instead of a quiet zero.
            failure = error;
        }
        catch (UnauthorizedAccessException error)
        {
            // A permission denial: also an unknown count, not an empty directory.
            failure = error;
        }

        // Any caught failure means an unknown count: the counters must not be trusted.
        return false;
    }

    /// <summary>Enumerates the files of the write directory: a seam for the checks of the attempt scope itself.</summary>
    /// <param name="writeRoot">The write directory of this attempt.</param>
    /// <returns>The full paths of all the files of the directory, including nested subdirectories.</returns>
    //
    // Why there is a seam here. There is no other way to check the "file recount failed" branch: a real permission
    // denial would require changing permissions in the working directory, and this is forbidden. The enumeration is moved
    // out into a separate protected method, and the check declares a subclass that throws an input/output
    // failure. The failure there is SIMULATED by overriding the enumeration, not by a real permission
    // denial, and the report says exactly so. The seam is legitimate, because the attempt scope lives in the tests
    // and not in product code, and serves the checks of the scope itself.
    protected virtual string[] EnumerateWriteRootFiles(string writeRoot)
        // An ordinary directory enumeration: the only place where it is performed.
        => Directory.GetFiles(writeRoot, "*", SearchOption.AllDirectories);

    /// <summary>Answers whether this is a service file of the sink and not evidence of the experiment.</summary>
    /// <param name="fileName">The file name without the directory.</param>
    private static bool IsServiceFile(string fileName)
        // The ownership marker, the completion, the owner's status, the journal, the hint and temporary files are service files.
        => string.Equals(fileName, ExperimentEvidenceSink.AttemptOwnerMarkerFileName, StringComparison.Ordinal)
            || string.Equals(fileName, ExperimentEvidenceSink.AttemptCompletionFileName, StringComparison.Ordinal)
            || string.Equals(fileName, ExperimentEvidenceSink.OwnerStatusFileName, StringComparison.Ordinal)
            || string.Equals(fileName, ExperimentEvidenceSink.RunJournalFileName, StringComparison.Ordinal)
            || string.Equals(fileName, EvidenceLocationHintFileName, StringComparison.Ordinal)
            || fileName.EndsWith(TemporaryWriteSuffix, StringComparison.Ordinal);

    /// <summary>Appends the cause of a failed file recount to the run journal.</summary>
    /// <param name="error">The original error because of which the file count stayed unknown.</param>
    //
    // Why the cause is written to the journal and not only to the completion file. The completion file says that
    // the count is unknown but does not always explain the circumstances; the run journal lies next to the evidence
    // and keeps the kind of error and its message, so that a human sees the cause without a transcript.
    // The completion goes on being written meanwhile: a failed recount does not cancel the completion.
    private void TryAppendCountFailureToJournal(Exception error)
    {
        try
        {
            // The run journal is appended to, so the former lines stay intact.
            _evidence.AppendJournalLine(string.Join(" ",
                FormatUtc(DateTime.UtcNow),
                "ПЕРЕСЧЁТ ФАЙЛОВ КАТАЛОГА ЗАПИСИ НЕ УДАЛСЯ, СЧЁТ НЕИЗВЕСТЕН.",
                "Владелец: " + _ownerName + ".",
                "Род ошибки: " + error.GetType().Name + ".",
                "Сообщение: " + error.Message.Replace("\r", " ").Replace("\n", " ") + ".",
                "Завершение попытки при этом записывается."));
        }
        catch (Exception)
        {
            // If the journal is unavailable too, the unknown count is still visible in the completion file.
        }
    }

    /// <summary>Appends the cause of a failed completion to the run journal without hiding the failure.</summary>
    /// <param name="error">The original error because of which the completion was not written.</param>
    private void TryAppendCompletionFailureToJournal(Exception error)
    {
        try
        {
            // The run journal is appended to, so the former lines stay intact.
            _evidence.AppendJournalLine(string.Join(" ",
                FormatUtc(DateTime.UtcNow),
                "ЗАВЕРШЕНИЕ ПОПЫТКИ НЕ ЗАПИСАНО.",
                "Владелец: " + _ownerName + ".",
                "Род ошибки: " + error.GetType().Name + ".",
                "Сообщение: " + error.Message.Replace("\r", " ").Replace("\n", " ") + "."));
        }
        catch (Exception)
        {
            // If the journal is unavailable too, the failure will still go outside as an exception from Dispose.
        }
    }

    /// <summary>Brings the time to a single readable form for files and the journal.</summary>
    /// <param name="moment">A moment in universal time.</param>
    private static string FormatUtc(DateTime moment)
        // The format matches the format of the ownership marker so that a human can compare them by eye.
        => moment.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");
}
