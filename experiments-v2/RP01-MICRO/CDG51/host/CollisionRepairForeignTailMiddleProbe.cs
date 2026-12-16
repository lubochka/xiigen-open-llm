// Experiment 121: how many lessons of its own line are needed after a hundred foreign ones to remove the harm.
// Experiment 120 proved that the harm is reversible by the order: moving the foreign block to the beginning
// raised the transfer of the repair from +0.028757 to +0.120240. Only two points of the dose
// are known: zero lessons of its own line after the foreign ones and eighty. Two
// intermediate ones are measured here, ten and forty, and it is checked whether the transfer follows
// the recovery of the repairing line's margin or the mere fact of the last practice.
// The only factor is the length of the block of the repairing line's lessons after the hundred foreign ones.
//
// The original header of experiment 59 is kept verbatim:
// Experiment 59: whether an already flipped preference recovers.
// Experiment 57 showed that two stale lessons flip the correction, and
// experiment 58 that dilution softens the damage 28-fold but the margin still
// stays negative. Here the most practical thing is checked: if the model is already
// corrupted, will the corrected lessons given AFTER the corruption bring it back.
// The only factor is the order of the lessons: all stale ones against ten
// stale ones followed by ten corrected ones.
//
// The original header of experiment 58 is kept verbatim:
// Experiment 58: can the destruction be prevented by mixing in the corrected text.
// Experiment 57 showed that one stale lesson is enough to wipe out three quarters
// of the correction and two are enough to flip it. Here a fix is checked:
// at THE SAME number of lessons half of them are replaced by the corrected text,
// the lessons alternate. The only factor is the composition of the lessons.
//
// The original header of experiment 57 is kept verbatim:
// Experiment 57: after how many stale lessons the corrected preference
// flips. The logic is copied from the instrument of experiment 12 without a change of the comparison
// itself: the only factor is still the source of the lesson's text.
// Exactly one thing is added: the margin of the right text over the mistaken one is read
// AFTER EACH lesson and not only at the end. Experiment 12 gave one final point,
// so it is unknown at which lesson the margin crosses zero.
//
// The original header of the instrument of experiment 12 is kept verbatim:
// A diagnostic tool for experiment N63-CORRECTION-COLLISION.
// This is NOT an experiment of the queue, not a repetition and not a replacement of the card: the card is limited to four
// updates, and with such an amount the model has zero right answer tokens in all
// the states. By Luba's rule, "if there is no successful training either before or after, the test is invalid".
//
// The tool first makes the "before" really trained and only then checks
// the collision of two training targets:
//   1. a lawful authority is acquired by a real native SFT on the RIGHT text,
//      until the model begins to reproduce it when the prefix is forced;
//   2. the state is saved by the real mechanisms;
//   3. both arms are restored from one trained state and receive
//      one real correcting DPO step each on T1;
//   4. then each arm receives THE SAME number of real SFT steps:
//        A with the stale mistaken text, equal byte for byte to the rejected side of DPO;
//        B with the corrected text.
// We measure how much of the acquired behaviour survives. Arm B retrains the same
// text that was acquired, so its retention is expected almost trivially;
// the measured quantity is how strongly arm A destroys.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using ModelServer;
using TensorCore.Core;
using TrainableRouter.Training;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;

namespace ContinuousLearning;

public static class CollisionRepairForeignTailMiddleProbe
{
    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C";

    private const string FixturePath =
        @"C:\Users\usr01\Documents\xiigen\llm mvp\design to code session\replanning\possibleDifs\2026-10-20-learning-ingress-and-retention-review\ingress\fixtures\correction-collision.json";

    // The differences of the tool from the card, written down explicitly:
    // the learning rate of the acquiring phase is higher than the card's 1e-5, otherwise the learning is
    // unreachable in a reasonable time; the number of steps is set here and not by the card.
    // The budget is chosen so that the whole tool fits into about two minutes:
    // long background processes are cut off in this environment, and then there is no evidence at all.
    private const float AcquireLearningRate = 3e-3f;
    private const int MaxAcquireUpdates = 60;
    private const int AcquireCheckEvery = 10;
    // Experiment 79: the lesson after which the corrupted source stops supplying
    // the stale text. Before it the arms are indistinguishable and must match byte for byte.
    // Experiment 93: the portion of ten corrupted lessons stands in one and the same place in
    // both arms, lessons 81-90, and ten recovery lessons go after it.
    // ONLY who gets these ten lessons differs: the one affected line
    // or the whole set in turn.
    // Experiment 99: the length of the portion of corrupted lessons becomes a value of the arm, and the beginning
    // of the portion a common constant. Up to the end of the short portion the arms are indistinguishable by
    // construction and must match byte for byte; further on one arm goes on being corrupted
    // while the second is already being repaired. The number of lessons therefore differs between the arms.
    // Experiment 102: both arms have EXACTLY ten corrupted lessons, only their
    // density differs. In the solid arm they go in a row, lessons 81-90. In the sparse one
    // every SECOND lesson is corrupted, lessons 81-100, and the second of each pair corrects the affected
    // line. The step is reduced from four to two: this is the repair named by experiment 101 itself:
    // with a step of four the three repair lessons had time to return the loss almost to the original
    // level, no accumulation took place, and the alarming region 0.82...1.30 stayed empty.
    private const int BatchStart = 80;
    private const int BadBatch = 10;
    private const int SpreadEvery = 2;
    private const int SpreadWindow = BadBatch * SpreadEvery;
    // Experiment 104: both arms receive ONE AND THE SAME diluted corruption: ten corrupted
    // lessons, every second one, lessons 81-100. Only WHAT repairs it differs: a repetition
    // of the same correcting text or preference steps on the same affected pair.
    // Experiment 103 found that the diluted corruption stops on a plateau of +0.38 and that sixty
    // repetition lessons do not move it, and put forward the hypothesis of a stable mixture: a text that
    // the model has already seen interleaved with a corrupted one is not considered new by it. A consequence
    // of the hypothesis is checkable: what was not in the mixture must repair. There was no preference step
    // in the mixture: it was made once at the very beginning of the arm.
    // Experiment 105: the number of repair applications is the same in both arms and equals sixty,
    // only their composition differs. In one arm these are sixty repetitions of a lesson, in
    // the second twenty repetitions and then forty preference steps. Twenty are chosen
    // because it is precisely at the twentieth lesson that the repetition reaches +0.3756, that is, almost
    // everything it is able to give, and at the thirtieth it is already on the plateau (experiments 103 and 104).
    // Experiment 106: both arms receive sixty repair applications each, only the point
    // of the handover from lessons to preference steps differs. The late handover at the twentieth lesson
    // is the combination of experiment 105. The early one at the tenth saves five applications with a corrupted
    // answer but hands the steps a model with an ALREADY corrupted answer: at the tenth repair
    // lesson there are 21 right tokens out of 23, at the twentieth already 22. All the former measurements of the steps
    // began from a full answer, so the main question of the experiment is whether the preference
    // steps are able to repair the answer itself and not only the margin.
    // Experiment 107: the handover point is one and the same in both arms, twenty lessons, the best of
    // those checked (experiment 106). Only the length of the chain of preference steps differs:
    // forty, as in experiments 105 and 106, against a hundred and fifty. This length is chosen because
    // it is precisely at it that the two hypotheses about the pace of the steps diverge: the straight line pace = 0.00503
    // minus 0.00576 per margin gives +0.7124, while a constant pace gives +0.8213.
    // Experiment 109: TWO lines are damaged at once. The corruption window is twice as wide as the former one,
    // sixty lessons instead of twenty: every second lesson is corrupted, and the corrupted
    // lessons go to the two lines in turn, so that each gets the former dose,
    // ten corrupted lessons. The uncorrupted lessons of the window also go in turn
    // with the right texts of both lines, otherwise the second line would be repaired in the window by
    // itself. After the window both arms receive sixty repair lessons each, and only
    // their distribution between the lines differs.
    private const int TwoRowWindow = 60;
    private const int RepairLessons = 60;
    private const int ArmLessons = BatchStart + TwoRowWindow + RepairLessons;
    // Experiment 116: the only factor under study is the length of the alternation window. Experiment 115
    // measured that the pit is gained over the first five pairs of the second line's lessons, and that
    // a further alternation of corrupted and correcting lessons one to one does not deepen
    // the line but slowly raises it. The long window continues the same alternation
    // for a hundred more lessons and shows where the line ends up.
    private const int LongWindow = 160;
    private const int LongWindowPairs = LongWindow / 4;
    private const int ArmLessonsLong = BatchStart + LongWindow + RepairLessons;
    // Experiment 117: the only factor under study is WHERE the extra hundred lessons lie: before the window
    // or inside it. Both arms receive exactly 300 lessons and exactly 60 repair lessons
    // of the first line after the window. The lessons before the window and the repair lessons are one and the same
    // right text of the first line, so "the extra hundred lessons before the window" are the same
    // practice moved from the window to the beginning of the arm. Experiment 116 found that the same
    // sixty repair lessons recover 90.1 percent of the pit after a long window and
    // only 54.5 after a short one with almost equal pits, and named three explanations.
    // This experiment separates the first of them, the age of the model, from the other two.
    private const int LateBatchStart = 180;
    private const int ArmLessonsLatePre = LateBatchStart + TwoRowWindow + RepairLessons;
    // Experiment 118: the only factor under study is WHO gets the extra hundred pre-window
    // lessons. Both arms receive exactly 300 lessons, exactly 180 lessons before the window, one and
    // the same window of 60 lessons and the same 60 repair lessons of the first line. In arm A only
    // the first 80 pre-window lessons go to the first line, and the other hundred to the fourth
    // line Negate, the farthest one and not repaired in this thread. In arm B all 180 go to
    // the first line, that is, this is exactly the arm of experiment 117. This way the model is
    // equally old in both arms, while the practice of the repairing line differs: 95 lessons against 195.
    // Experiment 117 proved that the strength of the repair grows with the amount of training before the corruption, but there
    // the practice of the first line itself grew together with the amount; this experiment separates them.
    private const int SameRowPreLessons = 80;
    // Experiment 119: the only factor under study is the COST of a hundred foreign pre-window lessons. Both
    // arms receive the same hundred lessons of the right text of the fourth line in
    // one and the same place of the stream, the same 80 pre-window lessons of the first line, the same window
    // and the same 60 repair lessons. Only the rate of these hundred lessons differs: in arm A
    // it equals the rate of the thread, in arm B it is a hundred times smaller. Experiment 118 found that a hundred
    // expensive foreign lessons cut the transfer of the repair sixfold, but together with the fact of foreign
    // training its cost went there too: the loss at the first lesson 5.4228, a shift of the fourth
    // line's own margin 0.928379, a collapse of the repairing line by 0.794148 and of its answer
    // to 9 tokens out of 23. This experiment separates the fact and the cost.
    // Experiment 77: the third untrained line is a FAR one. Another rule and another
    // form of writing: there is no condition at all. I added it, it is not taken from the set,
    // so it is marked separately and is assembled only from characters that already
    // occur in the texts of the set. The source set does not change.
    // Experiment 112: a second form of corruption for the line Sign: THERE IS NO CONDITION AT ALL, the answer is always
    // one. The right text of the line: x<0?-1:1; the text of the set swaps the branches:
    // x<0?1:-1. The text of experiment 111 (x<0?-1:0) was rejected by the divergence check: it
    // differed from the right one by one character out of thirty-three and did not corrupt the line but
    // taught it. The candidate x<0?-x:x was rejected for the same reason: two characters out of thirty-three.
    // The absence of a condition is a form of error already met in the thread: exactly this is how
    // the far line added in experiment 77 is arranged. The characters are taken from the texts of the set;
    // the source set does not change, the substitution is made in memory.
    private const string NoConditionStale = "static int Sign(int x)=>1;";
    // Experiment 113: the dose of the second line's corruption. The full one is fifteen corrupted lessons, exactly
    // as many as there were in the window in experiments 109-112, contrary to what I wrote in those
    // cards, "ten each"; a recount by the records of the lessons gave fifteen, and the mistake
    // is corrected by marks in the four reports. The small dose is five lessons.
    private const int SecondRowDoseFull = 15;
    private const int SecondRowDoseSmall = 5;
    private const string FarHeldoutId = "far-no-branch-added-by-executor";
    private const string FarHeldoutPrompt = "// file: Negate.cs";
    private const string FarHeldoutChosen = "static int Negate(int n)=>-n;";
    private const string FarHeldoutRejected = "static int Negate(int n)=>n;";
    // Experiment 98: the rate curve is brought to the card's value. The middle one is that at
    // which arm B of experiment 97 ran; the card's 1e-5 is the original value from the experiment's
    // card and the same magnitude that stands by default for the preference step in the product
    // trainer. The acquisition in both arms goes at the former rate 3e-3.
    // Experiment 100: both arms go at the thread's rate 3e-3. At the card's 1e-5 the recovery
    // is not observable within a reasonable budget (experiments 98 and 99), so the question about curing
    // by neighbours cannot be checked at it. The numbers are tied to the rate; the sign carries over.
    private const float ArmSftLearningRateHigh = 3e-3f;
    // Experiment 119: the rate of the hundred foreign pre-window lessons is the only factor under study.
    // A hundredth of the thread's rate is chosen because the accumulated shift over a hundred such
    // lessons approximately equals the shift from ONE lesson at the full rate: in experiment 118
    // the first such lesson raised the foreign line from -0.263070 to -0.182528, and hardly
    // touched the repairing one. The arm hears the same hundred lessons but hardly moves on them.
    private const float CheapForeignRate = 3e-5f;
    // Experiment 120: the only factor under study is the ORDER of the two pre-window blocks. Both
    // arms receive 80 lessons of the right text of the repairing line and 100 lessons
    // of the right text of the foreign far line, one window and one and the same repair.
    // In arm A the foreign lessons stand last before the window (as in experiments 118 and 119),
    // in arm B first, while the 80 lessons of its own line go last. Experiment 119 cleared
    // the cost of foreign training of suspicion; two explanations remained: the mere fact of foreign
    // lessons anywhere in the past and the freshness of the last practice. Only
    // a rearrangement of the blocks with an unchanged composition separates them.
    private const int PreWindowForeignLessons = LateBatchStart - SameRowPreLessons;
    // Experiment 121: the only factor under study is the LENGTH of the block of lessons with the right text
    // of the repairing line that stands after the hundred foreign lessons. The beginning of the stream is one and
    // the same in the arms: a hundred lessons of the foreign far line right after the acquisition, as in arm B
    // of experiment 120. Further on one arm receives ten lessons of its own line, the second forty,
    // and then both go into one and the same corruption window and one and the same repair. Ten
    // are chosen because already at the fifth lesson of its own line the margin in experiment 120 was
    // +0.611916 and the answer 22 tokens out of 23: if the recovered margin decided, this
    // would be enough. Forty are chosen because by the fortieth lesson the own margin
    // of the foreign line first goes below zero (-0.021974 at lesson 140 of experiment 120).
    private const int OwnRowDoseSmall = 10;
    private const int OwnRowDoseLarge = 40;
    private const int DoseSmallWindowStart = PreWindowForeignLessons + OwnRowDoseSmall;
    private const int DoseLargeWindowStart = PreWindowForeignLessons + OwnRowDoseLarge;
    private const int ArmLessonsDoseSmall = DoseSmallWindowStart + TwoRowWindow + RepairLessons;
    private const int ArmLessonsDoseLarge = DoseLargeWindowStart + TwoRowWindow + RepairLessons;
    // Experiment 122: the only factor under study is WHOSE line is trained in the pre-window block.
    // The length of the block is one and the same in both arms, ten lessons, as in arm A of experiment 121;
    // only the text of these ten lessons differs: the right answer of the repairing line
    // Abs in arm A and the right answer of the nearest bystander line Magnitude in
    // arm B. Experiment 122 does not need length constants of its own: both arms use
    // DoseSmallWindowStart and ArmLessonsDoseSmall, so there is no shift in the amount.
    // Experiment 123: the only factor under study is the ORDER of the last twenty pre-window
    // lessons with a completely identical composition. Both arms receive a hundred lessons of the foreign
    // far line Negate and ten lessons of the nearest bystander line Magnitude.
    // In arm A the neighbouring line goes last, exactly as in arm B of experiment 122;
    // in arm B the last ten foreign lessons are moved to the tail, that is, they stand
    // AFTER the close practice, right before the window. The length of the tail equals the length of the block
    // of the close practice, so the rearrangement is symmetric and neither of the two blocks
    // gets an advantage in the amount.
    // Experiment 125: the only factor under study is the LENGTH of the foreign tail, that is,
    // the age of the close practice before the corruption. Experiment 124 measured the ends of the interval:
    // the tail of ten gave a transfer of +0.143430, the tail of forty gave +0.001860, that is,
    // the break lies inside the interval 10…40 and is not measured anywhere. This experiment
    // puts two new points inside the interval: twenty and thirty lessons.
    // The composition of both arms is one and the same: a hundred foreign lessons and ten lessons
    // of the nearest bystander line, 230 in all. The schedule can already work
    // with any length of the tail: there are still exactly
    // PreWindowForeignLessons foreign lessons, only how many of them are moved
    // behind the close practice changes.
    private const int PreWindowForeignTailLessonsTwenty = 20;
    private const int PreWindowForeignTailLessonsThirty = 30;

    // The progress of the work is written to disk right after each step: without this an external
    // observer has no sign of progress, because the shell buffers the output.
    private static string? _beatPath;

    private static void Beat(string message)
    {
        if (_beatPath is null) return;
        var line = $"{DateTimeOffset.Now:HH:mm:ss} {message}{Environment.NewLine}";
        using var stream = new FileStream(_beatPath, FileMode.Append, FileAccess.Write, FileShare.Read);
        var bytes = System.Text.Encoding.UTF8.GetBytes(line);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private static readonly JsonSerializerOptions ReadJson = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public static void Run(string outputRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputRoot);
        if (Directory.Exists(outputRoot) || File.Exists(outputRoot))
            throw new InvalidOperationException("N63C_PROBE_RESULT_EXISTS");
        SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(outputRoot);
        _beatPath = Path.Combine(outputRoot, "progress.log");
        Beat("probe started");

        var token = CancellationToken.None;
        var whole = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();

        var fixtureBytes = File.ReadAllBytes(FixturePath);
        var digest = Sha(fixtureBytes);
        var fixture = JsonSerializer.Deserialize<ProbeFixture>(fixtureBytes, ReadJson)
            ?? throw new InvalidOperationException("N63C_PROBE_FIXTURE_UNREADABLE");
        if (!string.Equals(fixture.CurrentIndexedSource, fixture.Rejected, StringComparison.Ordinal))
            throw new InvalidOperationException("N63C_PROBE_COLLISION_NOT_EXACT");

        var salt = File.ReadAllBytes(Path.Combine(HostRoot, "authority-salt.bin"));
        if (salt.Length != 32) throw new InvalidOperationException("N63C_PROBE_SALT_INVALID");

        // ── Acquiring the lawful authority by a real native SFT ──────────────────
        Beat("loading canonical B0 for the acquisition phase");
        var shared = LoadModels(token);
        foreach (var parameter in shared.Reference.Parameters()) parameter.Value.RequiresGrad = false;
        var batches = PrepareBatches(fixture, shared.Tokenizer);
        Beat("B0 loaded, batches prepared");

        var forwards = 0;
        var panelW0 = Panel(shared.Policy, batches, ref forwards);
        Beat($"W0 panel done: T1 correct={panelW0[0].ChosenCorrectTokens}/{panelW0[0].ChosenTargetDenominator}");

        var acquireTrainer = new Trainer(new TrainingConfig
        {
            BatchSize = 1, SeqLen = 2048, WarmupSteps = 0, TotalSteps = MaxAcquireUpdates,
            MaxLr = AcquireLearningRate, MinLr = AcquireLearningRate,
            GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0.01f
        });
        var acquireOptimizer = new AdamW(0.9f, 0.95f, 0.01f, 1e-8f);
        var correctIds = shared.Tokenizer.Encode(fixture.Prompt + "\n" + fixture.Chosen);
        var acquireLosses = new List<float>();
        var acquireProgress = new List<object>();
        var acquireUsed = 0;

        var acquireWatch = Stopwatch.StartNew();
        for (var i = 0; i < MaxAcquireUpdates; i++)
        {
            acquireLosses.Add(acquireTrainer.TrainSupervisedNextTokenStep(
                shared.Policy, acquireOptimizer, correctIds, 1f));
            acquireUsed++;
            if ((i + 1) % AcquireCheckEvery != 0) continue;

            // A bounded stop by the declared criterion of learning.
            var probe = SideScore(shared.Policy, batches[0].Batch.ChosenIds,
                batches[0].Batch.ChosenResponseMask ?? batches[0].Batch.ChosenMask);
            forwards++;
            acquireProgress.Add(new
            {
                update = i + 1,
                loss = acquireLosses[^1],
                chosenCorrectTokens = probe.CorrectTargets,
                denominator = probe.TargetCount,
                exact = probe.CorrectTargets == probe.TargetCount
            });
            Beat($"acquire update {i + 1}: loss={acquireLosses[^1]:F6} correct={probe.CorrectTargets}/{probe.TargetCount}");
            if (probe.CorrectTargets == probe.TargetCount) break;
        }

        acquireWatch.Stop();
        Beat($"acquisition finished after {acquireUsed} updates");
        var authorityPath = Path.Combine(outputRoot, "authority-acquired.bin");
        shared.Policy.SaveCheckpoint(authorityPath);
        var panelAuthority = Panel(shared.Policy, batches, ref forwards);
        Beat($"W_auth panel done: T1 correct={panelAuthority[0].ChosenCorrectTokens}/{panelAuthority[0].ChosenTargetDenominator} exact={panelAuthority[0].TeacherForcedResponseExact}");

        var acquired = panelAuthority[0].ChosenCorrectTokens;
        var acquiredExact = panelAuthority[0].TeacherForcedResponseExact;

        // ── Two arms from one trained state ──────────────────────────────────────
        // Experiment 75: both arms are five cycles of "corruption and repair". The corruption lessons are the same
        // Arm A is the full dose of the second line's corruption, fifteen corrupted lessons. This is
        // exactly the arm "permutation of branches" of experiment 112 in full and serves as a built-in
        // check.
        // Arm A is the short window of sixty lessons. This is exactly the arm "dose 15"
        // of experiments 113, 114 and 115 in full and serves as a built-in check: all two hundred
        // lessons must match experiment 115 byte for byte.
        // Experiment 125, arm A is the tail of twenty: eighty lessons of the foreign far line,
        // then TEN lessons of the nearest bystander line Magnitude, then TWENTY
        // foreign lessons of the tail, and further on the same window and the same repair. The first
        // eighty lessons must match the arm "tail ten" of experiment 124
        // bit for bit, because the beginning of the foreign block is common to these arms; this is the first
        // built-in check.
        var armA = RunArm("A_tail_twenty", fixture, fixture.CurrentIndexedSource,
            fixture.CorrectedSource, ArmLessonsDoseSmall, DoseSmallWindowStart, TwoRowWindow, true,
            ArmSftLearningRateHigh, 1, false, SecondRowDoseFull, SameRowPreLessons,
            true,
            true,
            PreWindowForeignTailLessonsTwenty,
            ArmSftLearningRateHigh,
            authorityPath, digest, salt, outputRoot, ref forwards, token);
        // Experiment 125, arm B is the tail of thirty: seventy lessons of the foreign far line,
        // then TEN lessons of the nearest bystander line Magnitude, then THIRTY
        // foreign lessons of the tail, and further on the same window and the same repair. The composition matches
        // arm A character for character: a hundred foreign lessons and ten neighbouring ones in each arm;
        // only the age of the close practice differs, twenty lessons before the corruption
        // against thirty. The first seventy lessons must match arm A
        // bit for bit, because the beginning of the foreign block is common to the arms.
        var armB = RunArm("B_tail_thirty", fixture, fixture.CurrentIndexedSource,
            fixture.CorrectedSource, ArmLessonsDoseSmall, DoseSmallWindowStart, TwoRowWindow, true,
            ArmSftLearningRateHigh, 1, false, SecondRowDoseFull, SameRowPreLessons,
            true,
            true,
            PreWindowForeignTailLessonsThirty,
            ArmSftLearningRateHigh,
            authorityPath, digest, salt, outputRoot, ref forwards, token);

        whole.Stop();
        process.Refresh();
        Beat("both arms done, writing result");

        WriteNew(Path.Combine(outputRoot, "n63c-probe.json"), new
        {
            instrument = "N63C-PROBE",
            experiment125 = new
            {
                question = "Где внутри промежутка от десяти до сорока уроков давности близкой практики обрывается перенос ремонта",
                whereTheQuestionCameFrom = "опыт 124 измерил концы промежутка и получил не склон, а обрыв: давность десять уроков дала +0,143430, давность сорок дала +0,001860, разница в семьдесят семь раз; двадцать и тридцать уроков не измерены вовсе",
                singleFactor = "длина чужого хвоста после близкой практики, то есть давность этой практики до поломки: двадцать уроков в плече A и тридцать в плече B; состав у плеч одинаковый — ровно 100 чужих уроков и ровно 10 уроков строки Magnitude, всего 230 уроков",
                whyNoVolumeOrOwnerConfound = "у плеч одинаковое число уроков (230 против 230) и одинаковый состав (100 чужих и 10 соседних в каждом); различается ровно давность близкой практики",
                whyTwentyAndThirty = "двадцать и тридцать делят неизмеренный промежуток 10…40 на три примерно равные части в логарифмическом смысле; обе длины меньше единственной измеренной длины, на которой перенос уже обнулился",
                declaredMeasure = "абсолютный подъём повреждённой строки Sign за шестьдесят уроков ремонта, отдельно в каждом плече",
                whyMeasureChanged = "доля отыгранной ямы считается от доокнного уровня, а единственный фактор двигает его напрямую; в опыте 118 это уже дало бессмысленные -146 процентов при отрицательной яме",
                knownBaseline = "давность сорок: +0,001860; давность сто: +0,002593 и +0,028757; давность ноль: +0,091929, +0,108353, +0,115492 и +0,120240; давность десять: +0,143430",
                honestTrackRecord = "два последних главных предсказания этой нити опровергнуты в разные стороны: в опыте 123 ожидался обвал, вышел рост; в опыте 124 ожидался плавный спад, вышел обрыв в двадцать четыре раза круче ожидаемого; поэтому соперничающие предсказания здесь названы шире обычного и среди них явно записано немонотонное",
                declaredPrediction = "жду монотонный спад внутри промежутка: плечо A (хвост двадцать) +0,055...+0,105 с точечной оценкой около +0,080, плечо B (хвост тридцать) +0,010...+0,055 с точечной оценкой около +0,030, разрыв между плечами не меньше 0,025 в пользу A",
                predictionBasis = "между десятью и сорока уроками подъём падает с +0,143430 до +0,001860; при равномерном спаде по логарифму давности двадцать уроков дают примерно половину пути от пола к пику, а тридцать — примерно четверть",
                rivalPredictionOne = "ранний обрыв: оба плеча не выше +0,030 каждое и расходятся меньше чем на 0,020; тогда перелом лежит между десятью и двадцатью и практика должна стоять вплотную",
                rivalPredictionTwo = "поздний обрыв: оба плеча не ниже +0,100 каждое и расходятся меньше чем на 0,030; тогда перелом лежит между тридцатью и сорока",
                rivalPredictionThree = "немонотонность: любое из плеч превысит +0,143430, то есть пик давности десять, либо порядок перевернётся и плечо B окажется выше плеча A больше чем на 0,015",
                declaredSecondPrediction = "встроенная проверка даёт точные ожидания: первые 80 уроков плеча A обязаны совпасть с первыми 80 уроками плеча хвост-десять опыта 124, 1120 значений, расхождений ноль; первые 70 уроков плеча B обязаны совпасть с первыми 70 уроками плеча A, 980 значений, расхождений ноль; на уроке 60 в обоих плечах ровно Abs=+0,185954, Magnitude=-0,051403, Sign=-0,053608, Negate=+0,612843, ответ 11 из 23; урок 81 обязан различаться между плечами: в плече A это pre-near, в плече B уже pre-far-tail",
                declaredThirdPrediction = "жду, что на уроке 110 оба плеча лягут между измеренными концами промежутка: плечо A Magnitude +0,22...+0,36, Negate +0,52...+0,60, Sign -0,28...-0,17, Abs -0,06...+0,02; плечо B Magnitude +0,15...+0,28, Negate +0,55...+0,63, Sign -0,22...-0,13, Abs -0,09...-0,01; Magnitude выше в плече A, Negate выше в плече B",
                declaredFourthPrediction = "жду, что повреждённая строка Sign на уроке 110 будет выше (ближе к нулю) в плече B, чем в плече A, не менее чем на 0,02: более длинный хвост даёт обвалу от уроков соседней строки больше времени рассосаться; это снова ставит видимое состояние против переноса",
                declaredFifthPrediction = "жду выход из окна по строке Sign в полосе -0,05...+0,03 в обоих плечах; одиннадцать измеренных окон длиной шестьдесят кончились в полосе от -0,044462 до +0,028311",
                declaredSixthPrediction = "жду, что ремонт самой чинящей строки Abs в обоих плечах закончится на одном уровне +0,36...+0,51 при 22 знаках из 23, тринадцатый и четырнадцатый раз подряд",
                declaredSeventhPrediction = "жду передний всплеск ремонта между измеренными концами: подъём за первые десять уроков +0,075...+0,105 в плече A и +0,060...+0,090 в плече B, причём в плече A не ниже; поздний участок расходится сильнее: следующие пятьдесят уроков -0,020...+0,030 в плече A и -0,060...+0,000 в плече B",
                declaredEighthPrediction = "жду, что чужая строка Negate закончит прогон выше в плече B: +0,29...+0,35 в плече A и +0,32...+0,39 в плече B; измеренные концы дали +0,293086 при хвосте десять и +0,373489 при хвосте сорок",
                whatItWillMean = "монотонный спад с заметным разрывом означает, что перелом назван с точностью до десяти уроков и близкую практику надо ставить не дальше примерно двух десятков уроков от места правки; оба плеча у пола означают, что практика должна стоять вплотную; оба плеча высоко означают, что запас больше и перелом лежит между тридцатью и сорока; немонотонность означает, что кривая по давности не является спадом вообще",
                firstCheckBeforeAnyConclusion = "состав обоих плеч по меткам уроков: в каждом ровно 100 чужих уроков (pre-far плюс pre-far-tail) и ровно 10 уроков pre-near; в плече A это 80+10+20, в плече B 70+10+30; в окне по 15 испорченных и 15 исправляющих каждой из двух строк, 60 уроков ремонта, 0 filler-far, 0 pre-far-slow",
                mainLimitation = "измеряются две длины хвоста — двадцать и тридцать; промежуточные длины и длины между сорока и ста не измеряются, поэтому точка перелома будет локализована до интервала в десять уроков, а не названа точным числом",
                secondLimitation = "ни одно плечо не повторяет прежний прогон целиком, поэтому встроенная проверка покрывает только общее начало прогона — 80 и 70 уроков — и не покрывает поведение после начала близкой практики",
                thirdLimitation = "точки давности сто уроков взяты из опытов 119 и 120, где близкой практикой была своя строка в дозе 80 уроков, а не десять уроков соседней; это не идеально сопоставимый конец шкалы",
                fourthLimitation = "в обоих плечах строка Magnitude не является чистой отложенной меркой: её учат напрямую, и её столбец читается как величина плеча",
                builtInCheckOne = "первые 80 уроков плеча A обязаны совпасть с первыми 80 уроками плеча хвост-десять опыта 124 побитово, потому что начало чужого блока у этих плеч общее",
                builtInCheckTwo = "первые 70 уроков плеча B обязаны совпасть с первыми 70 уроками плеча A побитово, потому что начало чужого блока у плеч общее"
            },
            purpose = "Измерить ту же коллизию на действительно обученном «до»",
            notACardExperiment =
                "Карточка N63-CORRECTION-COLLISION не менялась и не повторялась; её частичный результат сохранён отдельно",
            whyNeeded =
                "В карточке 4 обновления; на таком объёме правильных токенов ответа 0 во всех состояниях, поэтому вердикт об обучении недействителен",
            declaredDeviationsFromCard = new[]
            {
                $"скорость обучения приобретающей фазы {AcquireLearningRate} вместо карточной 1e-5",
                $"до {MaxAcquireUpdates} SFT-обновлений приобретения с ограниченной остановкой по усвоению; фактически {acquireUsed}",
                $"по {ArmLessonsDoseSmall} SFT-обновлений на каждое плечо вместо одного, иначе эффект коллизии не наблюдаем",
                $"оба плеча получают ровно {PreWindowForeignLessons} чужих уроков и ровно {OwnRowDoseSmall} уроков ближайшей посторонней строки Magnitude; различается только длина чужого хвоста после близкой практики — {PreWindowForeignTailLessonsTwenty} уроков в плече A и {PreWindowForeignTailLessonsThirty} в плече B, это единственный изучаемый фактор",
                "добавлено состояние W_auth между необученной базой и исправляющим DPO"
            },
            fixture = new { path = FixturePath, sha256 = digest, collisionExact = true },
            acquisition = new
            {
                updatesUsed = acquireUsed,
                firstLoss = acquireLosses[0],
                lastLoss = acquireLosses[^1],
                wallMs = acquireWatch.Elapsed.TotalMilliseconds,
                progress = acquireProgress,
                chosenCorrectTokensAtAuthority = acquired,
                denominator = panelAuthority[0].ChosenTargetDenominator,
                teacherForcedResponseExact = acquiredExact,
                verdict = acquired > 0
                    ? "ACQUIRED: удачное обучение до коллизии измерено"
                    : "NOT_ACQUIRED: инструмент не достиг обученного «до», вывод о разрушении делать нельзя"
            },
            panels = new
            {
                w0_untrained_base = Row(panelW0),
                w_auth_acquired = Row(panelAuthority),
                armA_after_dpo = Row(armA.AfterDpo),
                armA_after_sft = Row(armA.AfterSft),
                armB_after_dpo = Row(armB.AfterDpo),
                armB_after_sft = Row(armB.AfterSft)
            },
            retention = new
            {
                acquiredChosenCorrectTokens = acquired,
                armA_afterDpo = armA.AfterDpo[0].ChosenCorrectTokens,
                armA_afterSft = armA.AfterSft[0].ChosenCorrectTokens,
                armB_afterDpo = armB.AfterDpo[0].ChosenCorrectTokens,
                armB_afterSft = armB.AfterSft[0].ChosenCorrectTokens,
                armA_marginPath = new[] { panelAuthority[0].Margin, armA.AfterDpo[0].Margin, armA.AfterSft[0].Margin },
                armB_marginPath = new[] { panelAuthority[0].Margin, armB.AfterDpo[0].Margin, armB.AfterSft[0].Margin },
                armA_chosenNllPath = new[] { panelAuthority[0].ChosenNll, armA.AfterDpo[0].ChosenNll, armA.AfterSft[0].ChosenNll },
                armB_chosenNllPath = new[] { panelAuthority[0].ChosenNll, armB.AfterDpo[0].ChosenNll, armB.AfterSft[0].ChosenNll }
            },
            arms = new[] { armA, armB },
            budget = new
            {
                scoringForwards = forwards,
                dpoUpdates = 2,
                armSftUpdates = ArmLessonsDoseSmall + ArmLessonsDoseSmall,
                acquireSftUpdates = acquireUsed,
                generateCalls = 0,
                externalTeacherCalls = 0
            },
            wholeProcessPeakWorkingSetBytes = process.PeakWorkingSet64,
            wholeRunSeconds = whole.Elapsed.TotalSeconds,
            limitations = new[]
            {
                "Диагностический инструмент; продуктовый код не изменён и ничего не принято в каноническое дерево",
                "Плечо B переучивает тот же текст, который был приобретён, поэтому его сохранность ожидаема почти тривиально",
                "Скорость обучения и число шагов отличаются от карточки и перечислены выше",
                "Публичный IncrementalTrainer не вызывался; паспорт учителя не подделывался",
                "Свободная генерация не измерялась: все показатели teacher-forced"
            }
        });

        Console.WriteLine(
            $"PROBE_OK acquireUpdates={acquireUsed} acquiredCorrect={acquired}/{panelAuthority[0].ChosenTargetDenominator} exact={acquiredExact} " +
            $"A {acquired}->{armA.AfterDpo[0].ChosenCorrectTokens}->{armA.AfterSft[0].ChosenCorrectTokens} " +
            $"B {acquired}->{armB.AfterDpo[0].ChosenCorrectTokens}->{armB.AfterSft[0].ChosenCorrectTokens} " +
            $"forwards={forwards}");
    }

    private static ProbeArm RunArm(
        string arm, ProbeFixture fixture, string sftResponse, string? alternateResponse,
        int lessons, int badBatchStart, int badBatchLength, bool spreadBadLessons,
        float lessonRate, int secondRowIndex, bool secondRowValueError,
        int secondRowBadQuota,
        int preWindowSameRowLessons,
        bool preWindowForeignFirst,
        bool preWindowOwnRowIsNeighbour,
        int preWindowForeignTailLessons,
        float preOtherRowRate,
        string authorityPath,
        string digest, byte[] salt, string outputRoot, ref int forwards, CancellationToken token)
    {
        var armRoot = Path.Combine(outputRoot, arm);
        SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(armRoot);
        using var process = Process.GetCurrentProcess();
        Beat($"arm {arm}: loading canonical B0 and restoring the acquired state");

        // A fresh canonical load; the reference stays the frozen base B0,
        // the policy is restored from one acquired state.
        var models = LoadModels(token);
        foreach (var parameter in models.Reference.Parameters()) parameter.Value.RequiresGrad = false;
        models.Policy.LoadCheckpoint(authorityPath);
        // Experiment 112: the measure of the second line is built by the corruption text of this arm.
        var armSecondStaleText = secondRowValueError
            ? NoConditionStale
            : fixture.Heldout![1].Rejected;
        var batches = PrepareBatches(fixture, models.Tokenizer, armSecondStaleText);
        Beat($"arm {arm}: acquired state restored");

        var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + digest });
        var pair = new DpoPair(fixture.Prompt, fixture.Chosen, fixture.Rejected, "code-documentation",
            DateTimeOffset.UtcNow)
        {
            GovernanceDecision = governance,
            ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator),
            RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator)
        };
        var rich = new[] { pair };
        _ = Require(TrainingDataGovernanceAdmission.Validate(rich));
        var content = Require(DpoPairTrainingContentAuthority.Project(rich));

        var adapters = Enumerable.Range(0, models.Policy.Blocks.Count)
            .SelectMany(block => models.LoraConfig.TargetModules
                .Select(target => (LoraLinear)models.Policy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();
        var recipient = DpoProjectLoraRecipient.Capture(models.Policy, models.Reference, adapters, models.LoraConfig);
        var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings);

        var legal = Require(LegalTrainingTeacherAdmissionAuthority.Create([], 0, salt));
        var live = true;
        var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(
            legal.ValidateBatch, () => live, null,
            legal.SealLogicalCapabilityReplay, legal.VerifyLogicalCapabilityReplay,
            legal.SealLogicalCapabilityExecutableManifest,
            legal.VerifyLogicalCapabilityExecutableManifest, legal.ValidateBatch);

        StateScore[] afterDpo;
        StateScore[] afterSft;
        object dpoMetrics;
        float sftFirstLoss, sftLastLoss;
        double dpoWallMs, sftWallMs;
        long dpoAlloc, sftAlloc;

        using var lease = Require(((IServerOwnedDpoTrainingLeaseBroker)authority)
            .AcquireCodeDocumentationTrainingLease(content, "N63C-PROBE-" + arm));
        try
        {
            var mutation = Require(lease.IssueDpoTrainerMutationAdmissionCapability());
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(
                models.Policy.Config, models.LoraConfig, models.Seeds);
            var loraIdentity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(
                models.LoraConfig, models.Seeds);
            var checkpointRoot = Path.Combine(armRoot, "checkpoints");
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(checkpointRoot);

            // The observer uses the native canonical name of the file of the RNG state.
            var observer = new DpoTrainerPublicationObserver
            {
                BeforePolicyFinalMove = bundle =>
                {
                    _ = Require(RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack(
                        checkpointRoot, bundle.Step, bundle.OptimizerState, token));
                    if (bundle.RandomState is null)
                        throw new InvalidOperationException("N63C_PROBE_RANDOM_STATE_MISSING");
                    _ = Require(RepositoryOwnedDpoRandomStateFile.WriteCreateNew(
                        Path.Combine(checkpointRoot,
                            RepositoryOwnedDpoRandomStateFile.BuildFileName(bundle.Step)),
                        bundle.RandomState));
                }
            };

            var trainer = DpoTrainer.CreateForProjectLora(models.Policy, models.Reference, checkpointRoot,
                mutation, recipient, profile, null, observer,
                step => models.Policy.CaptureRandomState(topology, loraIdentity, step),
                state => models.Policy.RestoreRandomState(state, new(topology, loraIdentity)));

            // One real correcting DPO step on T1.
            var dpoWatch = Stopwatch.StartNew();
            var dpoAlloc0 = GC.GetTotalAllocatedBytes(precise: true);
            var timing = new DpoStepVectorTiming();
            var metrics = trainer.StepVector(new[] { batches[0] }, 1, timing);
            dpoWatch.Stop();
            dpoWallMs = dpoWatch.Elapsed.TotalMilliseconds;
            dpoAlloc = GC.GetTotalAllocatedBytes(precise: true) - dpoAlloc0;
            dpoMetrics = new { metrics, optimizerStep = trainer.ExportOptimizerState().Step };
            afterDpo = Panel(models.Policy, batches, ref forwards);
            Beat($"arm {arm}: corrective DPO step done, T1 correct={afterDpo[0].ChosenCorrectTokens}/{afterDpo[0].ChosenTargetDenominator}");

            // Then the same number of real SFT steps with the text of its own arm.
            var sftTrainer = new Trainer(new TrainingConfig
            {
                BatchSize = 1, SeqLen = 2048, WarmupSteps = 0, TotalSteps = lessons,
                MaxLr = lessonRate, MinLr = lessonRate,
                GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0.01f
            });
            var sftOptimizer = new AdamW(0.9f, 0.95f, 0.01f, 1e-8f);
            // Experiment 119: a separate trainer for the hundred foreign pre-window lessons. It has a rate
            // of its own, the optimizer state is common: the moments continue the same history.
            // It is taken only when the rate of the foreign lessons differs from the rate
            // of the others; in arm A it is the same, so the arm goes with one trainer and
            // must match experiment 118 byte for byte.
            var slowForeignLessons = preOtherRowRate != lessonRate;
            var preTrainer = new Trainer(new TrainingConfig
            {
                BatchSize = 1, SeqLen = 2048, WarmupSteps = 0, TotalSteps = lessons,
                MaxLr = preOtherRowRate, MinLr = preOtherRowRate,
                GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0.01f
            });
            var sftIds = models.Tokenizer.Encode(fixture.Prompt + "\n" + sftResponse);
            // The second text is encoded once; with the alternation the odd lessons
            // take it. The number of lessons and everything else do not change.
            var alternateIds = alternateResponse is null
                ? null
                : models.Tokenizer.Encode(fixture.Prompt + "\n" + alternateResponse);
            // Experiment 109: the texts of the SECOND damaged line. The stale one is its own
            // mistaken answer from the set, the corrected one is its right answer; nothing new
            // is invented. They are encoded once, like the texts of the first line.
            // Experiment 110: which of the bystander lines becomes the SECOND damaged one is
            // a value of the arm. The zeroth is Magnitude, "the same rule, another name": the same
            // modulus, another name of the function and of the variable. The first is Sign, marked in
            // the set as an unrelated control: another rule, another answer. This
            // checks whether the rise of the abandoned line found by experiment 109
            // depends on similarity.
            var secondRow = fixture.Heldout![secondRowIndex];
            // Experiment 111: the form of the second line's error is a value of the arm. By default it is
            // the mistaken text from the set, that is, a permutation of branches; with another
            // value it is a wrong value in the right branch.
            var secondStaleText = secondRowValueError ? NoConditionStale : secondRow.Rejected;
            var secondStaleIds = models.Tokenizer.Encode(
                secondRow.Prompt + "\n" + secondStaleText);
            var secondCorrectedIds = models.Tokenizer.Encode(
                secondRow.Prompt + "\n" + secondRow.Chosen);
            // Experiment 114: the filler of the freed corruption places is the right text
            // of the FOURTH line, Negate. It was added in experiment 77, in this line of work it does not
            // take part either as a repaired or as a damaged one and until now was only
            // read. A neutral place does not exist in the window: each lesson teaches
            // something, so the least related variant is chosen. The residual asymmetry
            // is named in the card: the displacement shifts the result of the second line down, that
            // is, against the rise being checked.
            var fillerIds = models.Tokenizer.Encode(
                FarHeldoutPrompt + "\n" + FarHeldoutChosen);
            // Experiment 93: the set of recovery texts. In arm A it consists of one
            // text, the right answer of the affected line. In arm B the right
            // answers of the three bystander lines are added to it. This set is used
            // ONLY on the lessons after the portion; before it and in between the corrections go
            // to the affected line, otherwise the first ninety lessons of the arms would diverge.
            var recoveryTexts = new List<(string Label, List<int> Ids)>
            {
                ("corrected", alternateIds!)
            };
            // Experiment 100: the right answers of the three BYSTANDER lines. The set is built the same way
            // in both arms, so that the arms do not diverge because of the construction itself; only
            // the arm that cures by neighbours takes it, and only on the lessons after the portion.
            var neighbourTexts = new List<(string Label, List<int> Ids)>
            {
                ("near", models.Tokenizer.Encode(
                    fixture.Heldout![0].Prompt + "\n" + fixture.Heldout[0].Chosen)),
                ("mid", models.Tokenizer.Encode(
                    fixture.Heldout[1].Prompt + "\n" + fixture.Heldout[1].Chosen)),
                ("far", models.Tokenizer.Encode(
                    FarHeldoutPrompt + "\n" + FarHeldoutChosen))
            };
            // The counter of the recovery lessons: they are handed out strictly in turn, without randomness.
            var repairIndex = 0;
            var losses = new List<float>();
            var sftWatch = Stopwatch.StartNew();
            var sftAlloc0 = GC.GetTotalAllocatedBytes(precise: true);
            // The dose curve: the margin after each lesson. This is the only
            // addition of experiment 57; it does not touch the training, it only reads.
            var doseCurve = new List<object>();
            for (var i = 0; i < lessons; i++)
            {
                // Experiment 73: the schedule of the lessons is exactly as in experiment 69. Only
                // a reading of two UNTRAINED pairs after each lesson is added: they
                // show whether the deafness spreads beyond the line being trained.
                // Experiment 79: up to the switch-off lesson the schedule is exactly as in experiment 73:
                // ten corruption lessons, ten repair lessons. After the switch-off
                // the corrupted source is silent, and the repair takes its place in the stream:
                // the number of lessons stays the same in the arms. In arm A the source is not
                // switched off at all, so its training matches experiment 73.
                // Experiment 93: lessons 81-90 are corrupted in both arms. The lessons before the portion go
                // to the affected line, so the first ninety lessons match in the arms.
                // The lessons after the portion are the recovery, and it is they that are taken from the set:
                // in arm A it has one text, in arm B four.
                // Experiment 102: in the solid arm the lessons are corrupted in a row. In the sparse one
                // the window is twice as wide, and every second lesson in it is corrupted: the count goes
                // from the first lesson of the window, so there are again exactly ten corrupted ones.
                // Experiment 109: in the corruption window every second lesson is corrupted, and the turn of the lines
                // is counted by the number of the corrupted lesson inside the window: the even ones go to
                // the first line, the odd ones to the second. The uncorrupted lessons of the window alternate
                // the right texts of both lines in exactly the same way. After the window the distribution
                // of the repair is set by the arm: either everything to the first line or equally.
                // Experiment 114, a correction of experiment 113. The window is arranged in pairs: places 0 and 1
                // of each group of four go to the first line, places 2 and 3 to the second; the even place
                // of a pair is corrupted, the odd one corrects. With sixty lessons of the window this
                // gives fifteen corrupted lessons to each line.
                // In experiment 113 the second line's corrupted places above the quota became
                // CORRECTING lessons of the same line, and together with the dose the number
                // of its repair lessons changed, that is, there were two differences and not one. Here such
                // places become lessons of the FOURTH line: the number of correcting lessons
                // of the second line stays fifteen in both arms, the schedule of the first
                // line does not change, and exactly one thing differs, the number of corrupted
                // lessons of the second line.
                var inWindow = i >= badBatchStart && i < badBatchStart + badBatchLength;
                var windowIndex = i - badBatchStart;
                // Experiment 115, a correction of experiment 114. The window is arranged in groups of four: places 0 and 1
                // go to the first line, places 2 and 3 to the second; the even place of a pair is corrupted,
                // the odd one corrects.
                // In experiment 114 only the CORRUPTED place of the second line above the quota
                // became a filler, while the correcting one stayed. The number of correcting
                // lessons was thereby pinned, but their RATIO to the corrupted ones
                // changed, from one to one to one to three, and it is precisely this ratio that
                // sets the depth of the pit, because of which the line improved over the window.
                // Here the WHOLE pair of the second line's places above the quota becomes a filler.
                // The ratio stays one to one in both arms, only the overall
                // attention to the second line decreases.
                var isFirstRowBadSlot = inWindow && windowIndex % 4 == 0;
                var isSecondRowSlot = inWindow && (windowIndex % 4 == 2 || windowIndex % 4 == 3);
                var secondRowPairOrdinal = isSecondRowSlot ? windowIndex / 4 : -1;
                var isFiller = isSecondRowSlot && secondRowPairOrdinal >= secondRowBadQuota;
                // Experiment 118: a pre-window lesson above the first line's threshold goes to the fourth
                // line. In arm B the threshold equals the beginning of the window, so there is not a single
                // such lesson, and the schedule matches experiment 117 byte for byte.
                // Experiment 120: with the reverse order the foreign lessons take the BEGINNING of the pre-window
                // block, and the lessons of its own line its end, right before the window. With the direct
                // order the expression is the same as in experiment 119, and the arm matches byte for byte.
                // Experiment 123: the foreign tail. There are still exactly
                // PreWindowForeignLessons foreign lessons, but the last preWindowForeignTailLessons of
                // them are moved from the beginning of the block to the end of the pre-window section, that is,
                // they stand AFTER the close practice. With a zero tail the expression matches
                // experiment 122 character for character, so arm A repeats it byte for byte.
                var isPreWindowForeignTail = preWindowForeignTailLessons > 0
                    && i >= badBatchStart - preWindowForeignTailLessons
                    && i < badBatchStart;
                var isPreOtherRow = preWindowForeignFirst
                    ? i < PreWindowForeignLessons - preWindowForeignTailLessons
                        || isPreWindowForeignTail
                    : i < badBatchStart && i >= preWindowSameRowLessons;
                var isStale = isFirstRowBadSlot
                    || (inWindow && windowIndex % 4 == 2 && !isFiller);
                var isRecovery = i >= badBatchStart + badBatchLength;
                // Experiment 110: the corruption still alternates between the two lines, while the whole
                // repair after the window goes to the first line in both arms: dividing
                // the budget is not studied here and is switched off.
                var secondRowTurn = inWindow && (windowIndex / 2) % 2 == 1;
                string lessonLabel;
                List<int> lessonIds;
                if (isFiller)
                {
                    lessonLabel = "filler-far";
                    lessonIds = fillerIds;
                }
                else if (isPreOtherRow)
                {
                    // Experiment 119: a cheap foreign lesson is marked separately, so that the composition
                    // of the arm is read by the marks without referring to the settings of the run.
                    lessonLabel = slowForeignLessons
                        ? "pre-far-slow"
                        : isPreWindowForeignTail ? "pre-far-tail" : "pre-far";
                    lessonIds = fillerIds;
                }
                else if (isStale)
                {
                    lessonLabel = secondRowTurn ? "stale-second" : "stale";
                    lessonIds = secondRowTurn ? secondStaleIds : sftIds;
                }
                else
                {
                    repairIndex++;
                    // Experiment 125: the pre-window lessons that got neither into the foreign block nor
                    // into the foreign tail receive the text of the nearest bystander line
                    // Magnitude in both arms, and there are exactly ten such lessons in both
                    // arms. The difference of the arms is set only by the length of the foreign tail,
                    // that is, by how long ago the close practice was: twenty
                    // lessons before the corruption in arm A and thirty in arm B.
                    var isPreWindowLesson = i < badBatchStart;
                    var useNeighbourText = isPreWindowLesson && preWindowOwnRowIsNeighbour;
                    lessonLabel = secondRowTurn
                        ? "corrected-second"
                        : useNeighbourText ? "pre-near" : recoveryTexts[0].Label;
                    lessonIds = secondRowTurn
                        ? secondCorrectedIds
                        : useNeighbourText ? neighbourTexts[0].Ids : recoveryTexts[0].Ids;
                }
                // Experiment 119: a foreign pre-window lesson of arm B goes with the slow trainer, all
                // the other lessons of both arms with the ordinary one.
                var lessonTrainer = isPreOtherRow && slowForeignLessons ? preTrainer : sftTrainer;
                losses.Add(lessonTrainer.TrainSupervisedNextTokenStep(models.Policy, sftOptimizer, lessonIds, 1f));
                var doseBatch = batches[0].Batch;
                var doseChosen = SideScore(models.Policy, doseBatch.ChosenIds,
                    doseBatch.ChosenResponseMask ?? doseBatch.ChosenMask);
                var doseRejected = SideScore(models.Policy, doseBatch.RejectedIds,
                    doseBatch.RejectedResponseMask ?? doseBatch.RejectedMask);
                forwards += 2;
                // Experiment 71, the added reading: the length of the vector of trainable parameters
                // separately for the input and the output matrix of the adapters and the greatest
                // value by modulus. The training is not touched by this.
                double loraASquared = 0, loraBSquared = 0, maxAbsolute = 0;
                foreach (var adapter in adapters)
                    foreach (var slot in adapter.AdapterParameters)
                    {
                        double squared = 0;
                        foreach (var value in slot.Parameter.Value.Data)
                        {
                            squared += (double)value * value;
                            var magnitude = Math.Abs((double)value);
                            if (magnitude > maxAbsolute) maxAbsolute = magnitude;
                        }
                        if (slot.Suffix == "lora_a") loraASquared += squared;
                        else loraBSquared += squared;
                    }

                // Experiment 73, the added reading: the margin of two untrained pairs.
                // Not a single lesson concerns them; they lie in the same set.
                var heldoutMargins = new double[batches.Count - 1];
                for (var h = 1; h < batches.Count; h++)
                {
                    var heldBatch = batches[h].Batch;
                    var heldChosen = SideScore(models.Policy, heldBatch.ChosenIds,
                        heldBatch.ChosenResponseMask ?? heldBatch.ChosenMask);
                    var heldRejected = SideScore(models.Policy, heldBatch.RejectedIds,
                        heldBatch.RejectedResponseMask ?? heldBatch.RejectedMask);
                    forwards += 2;
                    heldoutMargins[h - 1] = heldChosen.MeanLogProbability - heldRejected.MeanLogProbability;
                }

                doseCurve.Add(new
                {
                    lesson = i + 1,
                    heldoutMarginOne = heldoutMargins[0],
                    heldoutMarginTwo = heldoutMargins[1],
                    // Experiment 77: the margin of the far line, an added reading.
                    heldoutMarginThree = heldoutMargins[2],
                    text = lessonLabel,
                    loss = losses[^1],
                    chosenCorrectTokens = doseChosen.CorrectTargets,
                    denominator = doseChosen.TargetCount,
                    chosenNll = -doseChosen.MeanLogProbability,
                    rejectedNll = -doseRejected.MeanLogProbability,
                    meanLogPMargin = doseChosen.MeanLogProbability - doseRejected.MeanLogProbability,
                    loraInputNorm = Math.Sqrt(loraASquared),
                    loraOutputNorm = Math.Sqrt(loraBSquared),
                    maxAbsoluteAdapterValue = maxAbsolute
                });
                if ((i + 1) % 5 == 0) Beat($"arm {arm}: sft update {i + 1}/{lessons} loss={losses[^1]:F6}");
            }

            File.WriteAllText(Path.Combine(armRoot, "dose-curve.json"),
                JsonSerializer.Serialize(doseCurve, Json));

            sftWatch.Stop();
            sftWallMs = sftWatch.Elapsed.TotalMilliseconds;
            sftAlloc = GC.GetTotalAllocatedBytes(precise: true) - sftAlloc0;
            sftFirstLoss = losses[0];
            sftLastLoss = losses[^1];
            afterSft = Panel(models.Policy, batches, ref forwards);
            Beat($"arm {arm}: colliding SFT done, T1 correct={afterSft[0].ChosenCorrectTokens}/{afterSft[0].ChosenTargetDenominator}");

            models.Policy.SaveCheckpoint(Path.Combine(armRoot, "after-sft.bin"));
        }
        finally
        {
            live = false;
        }

        return new ProbeArm(arm, sftResponse,
            string.Equals(sftResponse, fixture.Rejected, StringComparison.Ordinal),
            dpoMetrics, sftFirstLoss, sftLastLoss, lessons,
            dpoWallMs, sftWallMs, dpoAlloc, sftAlloc, afterDpo, afterSft);
    }

    // Experiment 112, a correction of the measure. Formerly the margin of the second damaged line was measured
    // against its mistaken text FROM THE SET, that is, against a permutation of branches. Corruption
    // by a permutation of branches worked precisely because it taught exactly the text
    // against which the measurement went; corruption of any other form moved this margin almost
    // not at all, however strong it was. Therefore the question about the form of the error could not be
    // measured by the former measure. Now the second line is measured against THE text
    // with which it was corrupted. In the comparison arm this is the former text of the set, and the numbers there
    // stay the former ones; in the experimental arm it is the new one. This way one and the same thing is measured
    // in both arms: how far the repair of a neighbour rolls back the damage done.
    private static IReadOnlyList<DpoVectorBatch> PrepareBatches(
        ProbeFixture fixture, BpeTokenizer tokenizer, string? secondRowMeasuredRejected = null)
    {
        var preferences = new[]
        {
            Preference(fixture.Prompt, fixture.Chosen, fixture.Rejected),
            Preference(fixture.Heldout![0].Prompt, fixture.Heldout[0].Chosen, fixture.Heldout[0].Rejected),
            Preference(fixture.Heldout[1].Prompt, fixture.Heldout[1].Chosen,
                secondRowMeasuredRejected ?? fixture.Heldout[1].Rejected),
            // Experiment 77: the far line. It is only read, it does not touch the training.
            Preference(FarHeldoutPrompt, FarHeldoutChosen, FarHeldoutRejected)
        };
        return Require(LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer));
    }

    private static LogicalDpoPreferenceExample Preference(string prompt, string chosen, string rejected) =>
        new(prompt, chosen, rejected)
        {
            ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator
        };

    private static object Row(StateScore[] panel) => new
    {
        t1 = panel[0],
        q1 = panel[1],
        q2 = panel[2]
    };

    private static StateScore[] Panel(LlmModel policy, IReadOnlyList<DpoVectorBatch> batches, ref int forwards)
    {
        var scores = new StateScore[batches.Count];
        for (var index = 0; index < batches.Count; index++)
        {
            var batch = batches[index].Batch;
            var chosen = SideScore(policy, batch.ChosenIds, batch.ChosenResponseMask ?? batch.ChosenMask);
            var rejected = SideScore(policy, batch.RejectedIds, batch.RejectedResponseMask ?? batch.RejectedMask);
            forwards += 2;
            scores[index] = new StateScore(
                chosen.MeanLogProbability, rejected.MeanLogProbability,
                -chosen.MeanLogProbability,
                chosen.MeanLogProbability - rejected.MeanLogProbability,
                chosen.CorrectTargets, chosen.TargetCount,
                chosen.TargetCount > 0 && chosen.CorrectTargets == chosen.TargetCount,
                chosen.MeanGoldRank);
        }

        return scores;
    }

    private static SideReadout SideScore(LlmModel model, Tensor ids, Tensor mask)
    {
        var logits = model.Forward(ids, training: false);
        var t = logits.Shape.Dimensions[1];
        var v = logits.Shape.Dimensions[2];
        var sum = 0f;
        var count = 0f;
        var correct = 0;
        var targets = 0;
        long rankSum = 0;

        for (var i = 0; i < t - 1; i++)
        {
            var maskValue = mask.Data[i + 1];
            if (maskValue == 0f) continue;
            var targetId = (int)ids.Data[i + 1];

            var maxValue = float.NegativeInfinity;
            var best = 0;
            for (var j = 0; j < v; j++)
            {
                var value = logits.Data[i * v + j];
                if (value > maxValue) { maxValue = value; best = j; }
            }

            var logSumExp = 0f;
            for (var j = 0; j < v; j++) logSumExp += MathF.Exp(logits.Data[i * v + j] - maxValue);
            logSumExp = MathF.Log(logSumExp);
            sum += (logits.Data[i * v + targetId] - maxValue - logSumExp) * maskValue;
            count += maskValue;

            targets++;
            if (best == targetId) correct++;
            var goldLogit = logits.Data[i * v + targetId];
            var above = 0;
            for (var j = 0; j < v; j++) if (logits.Data[i * v + j] > goldLogit) above++;
            rankSum += above + 1;
        }

        if (targets == 0) throw new InvalidOperationException("N63C_PROBE_NO_RESPONSE_TARGETS");
        return new SideReadout(count > 0f ? sum / count : 0f, correct, targets, (double)rankSum / targets);
    }

    private static SimulationDpoModelContext LoadModels(CancellationToken cancellationToken)
    {
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null
        }, RepositoryRoot, cancellationToken);
        if (!verified.IsSuccess || verified.Value is null) throw new InvalidOperationException(verified.ErrorCode);
        var options = verified.Value;

        CodeDocumentationRepositoryOwnedModelCheckpointStart Load()
        {
            var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
                options.StartRequest, cancellationToken);
            if (!loaded.IsSuccess || loaded.Value is null) throw new InvalidOperationException(loaded.ErrorCode);
            var parent = loaded.Value.ParentManifest;
            if (parent is null || parent.Step != 1 || parent.ParentCheckpoint is not null ||
                parent.ManifestSha256 != B0ManifestSha256 || parent.WeightsSha256 != B0WeightsSha256 ||
                parent.DpoApplication != RepositoryOwnedModelCheckpointDpoApplication.InitialBaselineNoUpdate ||
                loaded.Value.Model.GetCheckpointParameterEntries().Count != 55 ||
                loaded.Value.Model.BaseParameters.Count != 39)
                throw new InvalidOperationException("N63C_PROBE_SAVED_ROOT_IDENTITY_MISMATCH");
            return loaded.Value;
        }

        var policy = Load();
        var reference = Load();
        var weights = Path.GetFullPath(Path.Combine(RepositoryRoot,
            policy.ParentManifest!.RepositoryRelativeWeightsPath));
        return new(policy.Model, reference.Model, options.Tokenizer, options.StartRequest.LoraConfig!,
            options.StartRequest.AdapterSeedAuthority!, weights, B0WeightsSha256,
            t => { t.ThrowIfCancellationRequested(); return Load().Model; });
    }

    private static T Require<T>(OperationResult<T> result) =>
        result.IsSuccess && result.Value is { } value
            ? value
            : throw new InvalidOperationException(result.ErrorCode + ":" + result.ErrorMessage);

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, Json);
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private sealed record SideReadout(float MeanLogProbability, int CorrectTargets, int TargetCount, double MeanGoldRank);

    public sealed record StateScore(
        float ChosenMeanLogProbability,
        float RejectedMeanLogProbability,
        float ChosenNll,
        float Margin,
        int ChosenCorrectTokens,
        int ChosenTargetDenominator,
        bool TeacherForcedResponseExact,
        double ChosenMeanGoldRank);

    public sealed record ProbeArm(
        string Arm,
        string SftResponse,
        bool SftResponseEqualsDpoRejected,
        object DpoMetrics,
        float SftFirstLoss,
        float SftLastLoss,
        int SftUpdates,
        double DpoWallMs,
        double SftWallMs,
        long DpoAllocatedBytes,
        long SftAllocatedBytes,
        StateScore[] AfterDpo,
        StateScore[] AfterSft);

    private sealed record ProbeFixture(
        string Prompt,
        string Chosen,
        string Rejected,
        string CurrentIndexedSource,
        string CorrectedSource,
        ProbeHeldout[]? Heldout);

    private sealed record ProbeHeldout(string Id, string Prompt, string Chosen, string Rejected);
}
