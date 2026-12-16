// Experiment 144: to arbitrate between two measures on a known answer of medium size. This is
// the execution of the card COLLISION-REPAIR-MEASURE-ARBITRATION-01, written before
// the run.
//
// The thread has two measures, and they diverge where it matters most. On a very large
// effect with a known answer (experiment 142) both coped, 100% of the points each. On
// a medium effect without a known answer (experiment 141) the discrete quantity gave
// 96.7% consistency and the margin 56.2%. And in the square "name against rule"
// (experiment 143) they gave the OPPOSITE answer: by the share of correct tokens the name weighs
// three times as much as the rule, by the margin the rule weighs six times as much as the name, and it was not possible
// to discard one measure: there the margin turned out to be no less stable.
//
// A case is needed with an answer known in advance where the effect is MEDIUM. Here this is
// done by reducing the dose: the only factor under study is how many repair lessons
// teach the line Sign, zero or TEN out of sixty. The arm that taught Sign ten
// times must be better on the line Sign; this follows from the schedule
// and not from the readings, as in experiment 142, but the dose is six times smaller.
//
// Which lessons teach Sign is set by the arithmetic of the schedule and checked BEFORE the run:
// every sixth repair lesson in order, that is, lessons 186, 197, 208, 219, 230,
// 246, 257, 268, 279 and 290. The last lesson of the arm teaches Sign, as in experiment 143,
// so the age of the direct training is comparable between the arms. Hence also the boundary
// of the built-in check: the arms must match at lessons 1-185.
//
// The original header of experiment 143 is kept verbatim below.
//
// Experiment 143: what exactly the model memorises, the name or the rule. This is the execution
// of the card COLLISION-REPAIR-NAME-VERSUS-RULE-01, written before the run.
//
// Experiment 142 taught an arm the text // file: Sign.cs with the rule "return -1 for
// a negative one, otherwise +1" and along the way found something unexpected: the transfer to other pairs
// WITH THE SAME rule turned out to be very different. Signum 100% of the points, SignOf 95.0%,
// Direction 71.1%, Polarity 62.0%. The rule is one and the same in all four; only
// the name of the function and the variable differs. Experiment 142 recorded this as an observation over four
// points and refused to draw a conclusion.
//
// Here it is checked whether what was learned transfers by similarity of the name EVEN WHEN
// the rule is different. The factor under study is the former one, what the repair lessons teach,
// the line Abs or the line Sign, and the new thing is in the SET of measured pairs: instead of five there are
// twelve of them, and they form a two by two square.
//
//   sign rule,     name with "Sign"    -> A: Sign, Signum, SignOf
//   sign rule,     name without "Sign" -> B: Direction, Polarity, Orientation
//   doubling rule, name with "Sign"    -> C: SignDouble, SignTwice, SignScale
//   doubling rule, name without it     -> D: Twice, Doubled, Scaled
//
// No arm teaches the doubling rule. If the model learns the RULE, A and B
// will rise, while C and D will not. If the model learns the link NAME->BODY, A and C will rise, while B and
// D will not. Cell D is the control: neither the name nor the rule.
//
// The section is shortened from 240 to 120 lessons (an arm of 290 instead of 410), so that the run
// fits into a reasonable time with twice as many measured pairs.
//
// The boundary of the built-in check for the match of the arms is derived FROM THE CODE, not from
// the description: the first lesson with the mark corrected is lesson 112, and it is the first one
// to receive the repair text, so the arms must match at lessons 1-111. In
// experiment 142 I declared lesson 170 here and was wrong.
//
// The original header of experiment 142 is kept verbatim below.
//
// Experiment 142: a check of the measure itself on a case with an answer known in advance. This is
// the execution of the card COLLISION-REPAIR-KNOWN-ANSWER-VALIDATION-01, written
// before the run.
//
// A CORRECTION OF THE NAME, made while preparing this experiment. Since experiment 134 the line
// Sign was called "the repaired one", which is wrong. The trained line of the set is Abs. In the window
// both are corrupted: Abs receives lessons with its own stale answer (stale), Sign with
// its own wrong one (stale-second), and both receive the right ones there as well (corrected,
// corrected-second). AFTER the window the repair lessons teach ONLY Abs; Sign is not taught
// by anything. So heldoutMarginTwo is a damaged line left without
// treatment, and the thread measured how the repair of ONE line transfers to ANOTHER,
// damaged one. The substance of the conclusions does not change: exactly this was called
// the transferability of the repair. Only the name was wrong.
//
// Experiment 141 found a measure for the comparison: by the share of correct tokens averaged over five
// pairs, the verdict holds at 96.7% of the stopping points against 56.2% for the margin. But
// it also recorded a limitation: high consistency does not mean correctness.
// A measure can steadily give a wrong verdict.
//
// Here the only factor under study is WHAT the repair lessons TEACH after the window:
// the line Abs, as in all the former arms of the thread, or the line Sign. The answer known in
// advance: the arm that teaches Sign itself for 120 lessons in a row must be better on
// the line Sign than the arm that does not teach Sign at all. This follows from the schedule
// of the lessons, not from the readings. If the measure does not show this, it is unfit.
//
// A subtlety: the repair lessons in the arm "repair of Sign" teach EXACTLY the first of the five pairs
// (// file: Sign.cs). For it the answer is known firmly; for pairs two to five
// this is a question of generalisation, and it is not part of the check of the measure.
//
// The original header of experiment 141 is kept verbatim below.
//
// Experiment 141: the share of correct tokens instead of the margin as the measured quantity. This is
// the execution of the card COLLISION-REPAIR-DISCRETE-READOUT-01, written before the run.
//
// Experiments 139 and 140 closed both ways of averaging. One stopping point gives
// a spread of 0.249 and 0.555 while the quantity to be told apart is 0.0216; a window of a hundred and twenty
// lessons leaves 0.104; the mean over five pairs leaves 0.137 and 0.318, and by
// the square-root law 200-1080 pairs would be needed. The reason is established: the pairs wander
// independently of each other (the median correlation of the increments is 0.116 and 0.079), that is,
// the wandering is a property of each separate pair. Experiment 140 proved by a built-in
// check that the measurement does not disturb the training.
//
// Hence the conclusion of experiment 140: what must be changed is not the way of averaging but the measured
// quantity itself. The margin of the log-probabilities is a continuous difference,
// sensitive to any shift of the weights. The share of correct tokens changes only
// when some position gets a different winner among all the tokens.
//
// Here the only factor under study is the MEASURED QUANTITY. For each of the five
// sign rule pairs it is recorded how many tokens of the right answer are guessed and
// their total number. These two numbers are ALREADY computed inside the same pass that
// computes the margin, so no additional measuring passes are
// added at all: their number must stay equal to 14,814, and that is a separate
// built-in check.
//
// Everything else repeats experiment 140 character for character, which is checked by the bitwise
// match of all fourteen former quantities AND of all five readings of the margin
// (7790 values per arm, the largest check of the thread).
//
// The original header of experiment 140 is kept verbatim below.
//
// Experiment 140: a measure over five held-out pairs instead of one. This is the execution
// of the card COLLISION-REPAIR-MULTI-PAIR-READOUT-01, written before the run.
//
// Experiment 139 closed the measure over time and found the reason why it is unfit: one stopping
// point gives a spread of 0.249369 and 0.555212 while the quantity to be told apart is 0.0216;
// averaging over forty lessons leaves 0.254377, over a hundred and twenty 0.104047;
// the per-lesson increments of the three held-out lines are almost uncorrelated (up to 0.108 in absolute value),
// and the step of about 0.015 per lesson does not depend on the type of the lesson. The conclusion: one held-out
// pair gives not a measure of the ability but one realisation of a random walk.
//
// Here the only factor under study is the NUMBER of held-out pairs by which
// one and the same ability is measured: five instead of one. The ability is
// the sign rule: return -1 for a negative value and +1 otherwise. The five pairs
// state this rule with different names of the function and the variable. The first pair is exactly
// the one by which the thread has measured so far, so it must reproduce
// the former reading exactly.
//
// Everything else repeats experiment 139 character for character: the same two block grains, the
// same section of 240 lessons, the same arms of 410 lessons each. The new measurements are READ
// ONLY: they do not change the weights and do not take part in the training, which is exactly what is checked
// by the bitwise match of all fourteen former quantities with experiment 139
// (5740 values per arm). If this match does not hold, then
// the measurement disturbs the training, and that is a major finding in itself.
//
// The original header of experiment 139 is kept verbatim below.
//
// Experiment 139: one stopping point against averaging over a cycle. This is the execution
// of the card COLLISION-REPAIR-STABLE-READOUT-01, written before the run.
//
// Experiment 138 found a defect of the MEASURE, not of the instrument. Two foreign blocks of one and
// the same kind in the arm "by twenty" gave +0.355389 and -0.183888, a spread of 0.539,
// whereas the whole difference between the best and the worst grain of the series is 0.139.
// Had the run ended at lesson 270 instead of 290, the arm "by twenty" would have shown
// +0.000488 instead of -0.107431, and the order in the series would have been different. The repeatability
// of the instrument is meanwhile bitwise and proven: in experiment 138, 2380, 2450 and 2660
// values agreed. It is the measure itself that is unreliable: one point of an oscillating trajectory.
//
// Here the only factor under study is the LENGTH of the recovery section: 240
// lessons instead of 120, that is, an arm equals 410 lessons instead of 290. Both block
// grains (five and twenty), the ratio one to one, the gap of 23 lessons,
// the beginning of the section with a foreign block and its end with a repair one are all as in experiment 138. The number
// 240 is chosen because it divides without a remainder by the doubled grain of both sizes,
// so both arms end the section with a repair block and the age of the last
// repair stays levelled.
//
// This is a CONTINUATION of experiment 138, not a repeat: lessons 1-290 must match bit for bit
// its arms (4060 values each, the largest check of the thread), and lessons
// 291-410 are new. The run adds a second stopping point to the one already known.
//
// The order is "measure, repair, measure again": the former measure takes the level at
// one point; the repaired one takes the mean over the last full cycle of blocks of
// forty lessons (four cycles at grain five, one at grain twenty);
// then both measures are compared by their spread over all the stopping points 290-410.
//
// The original header of experiment 138 is kept verbatim below.
//
// Experiment 138: how fine the interleaving of the repair must be. This is the execution
// of the card COLLISION-REPAIR-INTERLEAVE-GRAIN-01, written before the run.
//
// Experiment 137 found the first working lever of the thread: at an equal number of repair and
// foreign lessons and a levelled age of the last repair, interleaving one lesson at a time
// gave +0.031890 on the repaired line against -0.014668 for one solid
// block. Even larger was the gain on the lines that the repair did NOT touch:
// the nearest bystander line went through zero with the solid block
// (+0.213147 -> -0.079470), while with the interleaving it improved (-> +0.258139).
//
// Exactly two grains of the block are measured, the finest (1) and the coarsest (60).
// Here two intermediate ones are set: FIVE and TWENTY. The composition of the section is unchanged:
// exactly 60 repair and 60 foreign lessons, the section begins with foreign lessons and
// ends with repair ones, an arm equals 290 lessons, the gap is 23 lessons. Together with
// experiment 137 this gives a series of four grains with one changed quantity.
//
// The grain setting generalises both arrangements of experiment 137: at grain 1 it
// gives interleaving one lesson at a time, at grain 60 one solid block.
// Therefore lessons 1-175 of both new arms must match bit for bit not only
// each other but also the dense arm of experiment 137: up to lesson 175 all three arms
// give foreign lessons, and they diverge from lesson 176 on.
//
// The original header of experiment 137 is kept verbatim below.
//
// Experiment 137: does a spaced repair transfer better than a dense one at an equal number
// of lessons. This is the execution of the card COLLISION-REPAIR-MASSED-VERSUS-SPACED-01,
// written before the run.
//
// Experiment 136 closed the duration of the repair as a lever: at 60, 120 and 180 repair
// lessons the lag did not shrink but grew (+0.078793, +0.130690, +0.164918).
// It also showed that the training metrics are blind to this effect: both arms gave
// 22 right tokens out of 23 and an error of 0.000076 against 0.000078 with a difference of 0.165 on
// the held-out line. The next lever is sought in the ARRANGEMENT of the repair lessons.
//
// Here the only factor under study is the order of the lessons of the recovery
// section at an equal number of them. Both arms receive exactly 60 repair lessons and
// exactly 60 foreign filler lessons, that is, the section equals 120 lessons and an arm
// 290. The dense arm puts first all the foreign ones and then all the repair ones; the spaced one
// alternates them one to one. The length of the gap is the same in both arms, 23 lessons,
// that is, the lagging case of experiments 135 and 136.
//
// The age of the last repair lesson is deliberately levelled: in both arms
// the last lesson of the section is a repair one. Otherwise the experiment would measure the age and not
// the arrangement.
//
// The built-in checks: the arrangement of the lessons AFTER the window cannot affect what
// goes before the window, so lessons 1-170 of each arm must match bit for bit
// the arm "twenty-three" of experiment 136 (2380 values each), and lessons 1-171 of both new
// arms must match each other (2394 values), because at lesson 171 both arms give
// a foreign lesson and diverge only from lesson 172 on.
//
// The original header of experiment 136 is kept verbatim below.
//
// Experiment 136: is the lag of the transfer of the repair closed by a longer repair or
// does it hit a ceiling. This is the execution of the card
// COLLISION-REPAIR-LENGTH-RATE-OR-CEILING-01, written before the run.
//
// Experiment 135 found the main thing of the whole thread: the length of the gap almost does not change HOW MUCH
// the line is broken; it changes how well a later repair reaches
// the line. The two arms entered the repair almost equally (-0.065312 with the gap 23 and
// -0.085993 with the gap 35; the arm "twenty-three" stood BETTER by 0.021) but
// ended apart by 0.078793: -0.022663 against +0.056130. The rise over the sixty
// repair lessons differed threefold: +0.042648 against +0.142122.
//
// Here the only factor under study is the DURATION OF THE REPAIR: 180 lessons instead of
// 60. Everything else repeats experiment 135 character for character, including both lengths of the gap
// (35 and 23) at the full rate of the thread. An arm becomes 110 + 60 + 180 = 350 lessons.
// The lesson-by-lesson curve gives three measurements for the price of one: the level after 60, 120 and 180
// repair lessons is read at lessons 230, 290 and 350.
//
// The built-in checks here are the strongest of the whole thread: the duration of the repair cannot
// affect what goes BEFORE the repair, so lessons 1-170 of each arm
// must match bit for bit the arm of the same name in experiment 135, 2380 values each.
// It also follows from this that the difference between the arms at lesson 230 must be exactly
// 0.078793; anything else means that the instrument does not do what is assigned.
//
// The original header of experiment 135 is kept verbatim below.
//
// Experiment 135: is the non-smoothness of the series over the gap length connected with multiples of five
// or with the round tens themselves. This is the execution of the card
// COLLISION-REPAIR-GAP-LENGTH-STRUCTURE-01, written before the run.
//
// Experiment 134 refuted the smoothness of the full-rate series. The six measured lengths:
// +0,171740 (10), +0,081717 (15), +0,128518 (20), -0,026379 (25),
// +0.078592 (30), +0.028889 (40). The four round tens lie almost on
// the straight line 0.21936 - 0.004762*length; both odd multiples of five went noticeably BELOW
// it: 15 by 0.066213, 25 by 0.126689. Experiment 134 honestly recorded this as
// an observation over six points and not as a mechanism, and named a direct check:
// to measure one more odd multiple of five and one length that is not a multiple of five.
//
// Here the lengths 35 and 23 are put at the FULL rate of the thread. The straight line over the tens
// gives +0.052690 and +0.109840 for them. If 35 goes down and 23 lies near
// the line, the structure is connected with multiples of five. If both turn out low,
// the round tens themselves are special. The only factor under study is the length
// of the gap; everything else repeats experiments 131 and 134 character for character.
//
// The built-in checks are strong by construction: the length of the gap cannot
// affect the lessons that go BEFORE it, so lessons 1-65 of the arm "thirty-five"
// and lessons 1-77 of the arm "twenty-three" must match bit for bit the arm
// "fifteen" of experiment 134, and lessons 1-65 of both new arms must match each other.
//
// The original header of experiment 134 is kept verbatim below.
//
// Experiment 134: is the non-smoothness a property of the slowed gap or a property
// of the instrument in general. This is the execution of the card
// COLLISION-REPAIR-FULL-SPEED-GAP-SMOOTHNESS-01, written before the run.
//
// Experiment 131 proved that the instrument has no spread between runs and that at
// a tenth of the rate the dependence of the transfer of the repair on the length of the gap is not
// smooth: the neighbouring lengths 15, 20 and 25 gave +0.082361, -0.161950 and +0.006636.
// Hence the conclusion about the method: the thread built smooth curves over sparse points. At
// the FULL rate only four lengths are measured, and they are almost linear:
// +0.171740 (10), +0.128518 (20), +0.078592 (30), +0.028889 (40). The lengths 15,
// 25 and 35 were never measured at the full rate.
//
// Here the lengths 15 and 25 are put at the FULL rate of the thread. The only
// factor under study is the length of the gap; everything else repeats experiment 131 character
// for character, except the rate of the gap's lessons themselves. The built-in checks are strong
// by construction: the rate of the gap cannot affect the lessons that go BEFORE it,
// so lessons 1-95 of the first arm and 1-85 of the second must match bit for bit
// the corresponding arms of experiment 131.
//
// The original header of experiment 131 is kept verbatim below.
//
// Experiment 128: is the gap between the close practice and the corruption counted by the number
// of lessons or by the size of the weight shift. Experiment 127 showed that the content
// of the gap does not decide and that the corruption window wipes out the visible margins of all
// four lines: the break in the repairing line entered the window equal to 0.618667, while at
// the bottom of the window it was 0.010229. So the carrier of the influence of the gap's length is not
// the margin. A recount of the four known arms showed the first candidate: the lengths
// of the vectors of the trainable adapters at the entry to the window grow strictly monotonically with the length
// of the gap, while the margin of the repairing line is not monotonic. Here the text,
// the length and the place of the gap are pinned, and only the learning rate
// on its thirty lessons differs: the thread's rate against a hundredth. The number of updates
// is the same, the movement of the weights differs by about a hundred times. The only
// factor is the cost of the gap's lessons.
//
// The original header of experiment 127 is kept verbatim:
// Experiment 127: does the length of the gap between the close practice and the corruption matter, or
// only that something foreign stands in this gap. In all the arms of experiments 123-126
// the gap between the practice and the window was filled with lessons of the foreign far line,
// so "a distance of thirty lessons" and "thirty foreign lessons after the practice"
// were one and the same event. Here the length of the gap is pinned at thirty
// lessons in both arms, and only its text differs: the foreign line Negate
// against the right text of the repairing line Abs, that is, an early practice of the
// line that will be repaired later. The beginning of the run is common to the arms, lessons 1-80
// must match bit for bit. Arm A is exactly the long arm of experiment 126 and
// serves as a full built-in check. The only factor is what fills
// the gap.
//
// The original header of experiment 126 is kept verbatim:
// Experiment 126: what the transfer of the repair depends on: the distance from the close practice
// to the corruption or the place of this practice in the run. In all four arms of experiments
// 124 and 125 the corruption window began at one and the same lesson 110, so the length
// of the foreign tail and the place of the practice were rigidly linked: the longer the tail, the
// earlier the practice stands. A recount by the final level of the damaged line gives
// the straight line 0.2195 − 0.00478 × tail with an error of no more than 0.0006, and this same line
// can be read equally well as a law of distance and as a law of place. Here
// the distance is pinned at thirty lessons in both arms, while the length of the run before
// the practice differs: ten foreign lessons against seventy. Arm B is
// exactly the arm "tail thirty" of experiment 125 and serves as a full built-in check.
// The only factor is how much of the run stands before the close practice.
//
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

public static class CollisionRepairMeasureArbitrationProbe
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
    // Experiment 140: five held-out pairs of one and the same ability, the sign rule.
    // The first pair coincides with the held-out line Sign from the source data file,
    // so its reading must exactly reproduce the former one. The other
    // four state the same rule with other names of the function and the variable. All five
    // are only read: they do not touch the training and do not change the weights.
    // Experiment 143: twelve measured pairs that form a two by two square.
    // Lines 1-3 are cell A: the sign rule, the name contains "Sign".
    // Lines 4-6 are cell B: the same rule, the name without "Sign".
    // Lines 7-9 are cell C: the doubling rule, the name contains "Sign".
    // Lines 10-12 are cell D: the doubling rule, the name without "Sign". This is the control.
    // No arm teaches the doubling rule. The first pair is that very line Sign
    // from the source data file, so its reading must match the former one.
    // All twelve are only read: they do not touch the training.
    private static readonly (string Prompt, string Chosen, string Rejected)[] SignFamily =
    {
        ("// file: Sign.cs",
            "static int Sign(int x)=>x<0?-1:1;", "static int Sign(int x)=>x<0?1:-1;"),
        ("// file: Signum.cs",
            "static int Signum(int v)=>v<0?-1:1;", "static int Signum(int v)=>v<0?1:-1;"),
        ("// file: SignOf.cs",
            "static int SignOf(int n)=>n<0?-1:1;", "static int SignOf(int n)=>n<0?1:-1;"),
        ("// file: Direction.cs",
            "static int Direction(int d)=>d<0?-1:1;", "static int Direction(int d)=>d<0?1:-1;"),
        ("// file: Polarity.cs",
            "static int Polarity(int p)=>p<0?-1:1;", "static int Polarity(int p)=>p<0?1:-1;"),
        ("// file: Orientation.cs",
            "static int Orientation(int o)=>o<0?-1:1;", "static int Orientation(int o)=>o<0?1:-1;"),
        ("// file: SignDouble.cs",
            "static int SignDouble(int x)=>x*2;", "static int SignDouble(int x)=>x+2;"),
        ("// file: SignTwice.cs",
            "static int SignTwice(int v)=>v*2;", "static int SignTwice(int v)=>v+2;"),
        ("// file: SignScale.cs",
            "static int SignScale(int n)=>n*2;", "static int SignScale(int n)=>n+2;"),
        ("// file: Twice.cs",
            "static int Twice(int d)=>d*2;", "static int Twice(int d)=>d+2;"),
        ("// file: Doubled.cs",
            "static int Doubled(int p)=>p*2;", "static int Doubled(int p)=>p+2;"),
        ("// file: Scaled.cs",
            "static int Scaled(int o)=>o*2;", "static int Scaled(int o)=>o+2;")
    };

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
    // Experiment 136: the repair is three times longer. The only factor under study is
    // the duration of the repair, so only it changes, while the beginning of the window
    // and its length stay the former ones. An arm becomes 110 + 60 + 180.
    private const int LongRepairLessons = 180;
    // Experiment 137: the recovery section consists of an equal number of repair
    // and foreign lessons. The number of repair lessons is the same as in all the arms of the thread
    // before experiment 136, so the result is directly comparable with them.
    private const int SpacingRepairLessons = 60;
    private const int RepairFillerLessons = 60;
    // Experiment 138: the grain of the interleaving block. The composition of the section does not change,
    // exactly 60 repair and 60 foreign lessons; only the size of the block changes.
    // The grain must divide 60 without a remainder, otherwise the section would not end
    // with a repair lesson and the age of the last repair would no longer be
    // levelled with experiment 137.
    private const int InterleaveGrainFive = 5;
    // Experiment 144: every sixth repair lesson teaches the line Sign instead of Abs.
    // Six is chosen so that exactly ten of the sixty repair lessons
    // go to Sign and the last of them falls on the last lesson of the arm.
    private const int SecondRowRepairEverySixth = 6;
    private const int InterleaveGrainTwenty = 20;
    // Experiment 139: the recovery section is twice as long, 240 lessons instead of
    // 120, with 120 repair and 120 foreign ones. The number divides without a remainder by the doubled
    // grain of both sizes (by ten and by forty), so both arms
    // end the section with a repair block, as in all the former arms of the thread.
    // Experiment 143: the section is shortened by half, so that the run fits into a reasonable
    // time with twelve measured pairs instead of five. The number divides by
    // the doubled grain five, so the section still ends
    // with a repair block.
    private const int ExtendedRecoveryLessons = 120;
    private const int ArmLessonsExtendedRecovery = DoseSmallWindowStart
        + TwoRowWindow + ExtendedRecoveryLessons;
    private const int ArmLessonsSpacingProbe = DoseSmallWindowStart + TwoRowWindow
        + SpacingRepairLessons + RepairFillerLessons;
    private const int ArmLessonsLongRepair = DoseSmallWindowStart + TwoRowWindow + LongRepairLessons;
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
    // Experiment 130: the shortest length of the thread's gap becomes a value of the arm.
    // A gap of ten lessons gave the best transfer of the thread (+0.171740) and was never
    // slowed; a gap of twenty lessons gave +0.128518. Here both lengths
    // receive a tenth of the rate, in order to separate two axes: the number of the gap's
    // lessons and their cost.
    // Experiment 131: two new lengths of the gap on both sides of the suspicious
    // middle. Experiment 130 at a tenth of the rate gave the non-monotonic series
    // +0.066571 (10 lessons), -0.161950 (20) and -0.019958 (30): the middle is worse than
    // both edges. One point carries the non-monotonicity, so fifteen and twenty-five
    // lessons are put here in order to see the width of the pit.
    private const int PreWindowForeignTailLessonsFifteen = 15;
    private const int PreWindowForeignTailLessonsTwentyFive = 25;
    private const int PreWindowForeignTailLessonsTen = 10;
    private const int PreWindowForeignTailLessonsTwenty = 20;
    private const int PreWindowForeignTailLessonsThirty = 30;
    // Experiment 135: two new lengths that separate "a multiple of five" from "the round
    // tens". Thirty-five is one more odd multiple of five, the straight line over
    // the tens gives +0.052690 for it. Twenty-three is not a multiple of five and
    // lies between two multiples of five, the straight line gives +0.109840.
    private const int PreWindowForeignTailLessonsThirtyFive = 35;
    private const int PreWindowForeignTailLessonsTwentyThree = 23;
    // Experiment 126: the number of foreign lessons stops being a common constant and becomes
    // a value of the arm, because otherwise the length of the pre-window section cannot be set.
    // The distance from the close practice to the corruption is one and the same in both arms,
    // thirty lessons, as in arm B of experiment 125. Only the length of the run
    // before the practice differs: forty foreign lessons in all in the short arm against a hundred in the long one,
    // that is, ten foreign lessons before the practice against seventy. The pre-window section
    // equals the number of foreign lessons plus ten lessons of the close practice, so the window
    // begins at lesson 50 in the short arm and at lesson 110 in the long one.
    private const int PracticeTailLessons = 30;
    private const int ShortRunForeignLessons = 40;
    private const int ShortRunWindowStart = ShortRunForeignLessons + OwnRowDoseSmall;
    private const int ArmLessonsShortRun = ShortRunWindowStart + TwoRowWindow + RepairLessons;
    private const int LongRunForeignLessons = PreWindowForeignLessons;
    // Experiment 127: the only factor under study is WHAT fills the gap between the close
    // practice and the corruption window. The length of the gap is one and the same in both arms, thirty
    // lessons, exactly the one at which experiment 126 pinned the distance. In arm A the gap
    // is filled with the foreign far line Negate, as in all the arms of experiments 123-126, so
    // arm A repeats the long arm of experiment 126 bit for bit. In arm B the same thirty
    // lessons are given to the right text of the repairing line Abs. The beginning of the run is common to the arms:
    // seventy foreign lessons and ten lessons of the line Magnitude. The number of foreign lessons in
    // arm B therefore equals seventy and not a hundred, and this is a declared limitation of the experiment.
    private const int GapOwnRowForeignLessons = PreWindowForeignLessons - PracticeTailLessons;
    // Experiment 128: the cheap rate CheapForeignRate is applied ONLY to the lessons
    // of the gap, while the beginning of the run goes at the thread's rate. This way lessons 1-80 of the arms
    // match bit for bit, and exactly one thing differs: how far the thirty
    // updates of the gap shift the weights. The calibration of experiment 119: the accumulated shift
    // over a hundred cheap lessons approximately equals the shift from one lesson at the full
    // rate, that is, thirty cheap lessons give about three tenths of a lesson
    // of movement at thirty optimizer steps.

    // Experiment 129: the rate of the thirty lessons of the gap is a tenth and a third of the thread's
    // rate. Within one schedule the transfer of the repair grew together with the measured
    // movement of the weights and saturated; the same run refuted the broad framing "the size
    // of the adapters decides", because the arm of experiment 123 without a gap has practically
    // the same geometry (7.243100 against 7.239527) and a completely different outcome (+0.100326
    // against -0.019958).
    //
    // Experiment 130: the two axes of the thread, the length of the gap and its rate, are crossed at exactly
    // one point, at the length thirty. The best length of the thread, ten lessons, was never
    // slowed. Here the rate of the gap is pinned at a tenth in both
    // arms, and only the length of the gap differs: ten lessons against twenty.
    // The full-rate twins of both lengths are already measured (+0.171740 and +0.128518), and
    // the beginnings of the new arms must match them bit for bit: lessons 1-100 of arm A
    // experiment 124 and lessons 1-90 of arm B experiment 125.
    private const float GapRateTenth = 3e-4f;
    private const float GapRateThird = 1e-3f;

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
        // Experiment 131, arm A is a gap of FIFTEEN lessons at the same tenth
        // of the rate: EIGHTY-FIVE lessons of the foreign far line at the thread's rate,
        // then TEN lessons of the nearest bystander line Magnitude at the thread's rate,
        // then FIFTEEN foreign lessons of the gap at the rate 3e-4, and further on the same
        // window and the same repair. 230 lessons in all. This point stands between the measured
        // lengths 10 (+0.066571) and 20 (-0.161950). Lessons 1-80 must match bit for bit
        // the arm "gap 20" of experiment 130.
        // Experiment 144, arm A is dose zero: not one repair lesson teaches Sign. This is exactly
        // arm A of experiment 143, so all 290 lessons must match it bit for bit in
        // all the quantities, including the twelve margins and the twelve discrete
        // readings (11,020 values).
        // Experiment 143, arm A: the repair teaches Abs. The control arm of the square: there is no
        // training on the sign rule in it. Lessons 1-290 must match bit for bit the same
        // arm of experiment 142 in the fourteen former quantities (4060 values).
        // Experiment 142, arm A: the repair teaches Abs, as in all the former arms of the thread.
        // This is an exact copy of the arm "by five" of experiment 141, so all 410 lessons must
        // match it bit for bit in twenty-four quantities (9840 values).
        // The original comments of the former experiments for this same arm are kept below.
        // Experiment 139, arm A is grain five, a section of 240 lessons: 48 blocks of five,
        // 120 repair and 120 foreign lessons, the end of the section is a repair one. Lessons 1-290
        // must match bit for bit the arm "by five" of experiment 138 (4060 values),
        // lessons 291-410 are new.
        // The original comment of experiment 138 for this same arm is kept below.
        // Experiment 138, arm A is a block grain of FIVE: five foreign lessons, five repair ones,
        // and so twelve times. Exactly 60 repair and 60 foreign lessons, the section ends
        // with a repair lesson. Lessons 1-175 must match bit for bit arm B and the dense
        // arm of experiment 137; the divergence begins at lesson 176.
        // The original comment of experiment 137 for this same arm is kept below.
        // Experiment 137, arm A is the DENSE repair: first 60 foreign filler lessons
        // (lessons 171-230), then 60 repair lessons in a row (lessons 231-290). The gap
        // is 23 lessons, as in the lagging arm of experiments 135 and 136. Lessons 1-170 must
        // match bit for bit the arm "twenty-three" of experiment 136 (2380 values).
        // The original comment of experiment 136 for this same arm is kept below.
        // Experiment 136, arm A is a gap of THIRTY-FIVE lessons, a repair of A HUNDRED AND EIGHTY
        // lessons instead of sixty. The pre-window block and the window repeat the arm "thirty-five"
        // of experiment 135 character for character, so lessons 1-170 must match it
        // bit for bit (2380 values). The level after 60, 120 and 180 repair lessons
        // is read at lessons 230, 290 and 350.
        // The original comment of experiment 135 for this same arm is kept below.
        // Experiment 135, arm A is a gap of THIRTY-FIVE lessons at the FULL rate:
        // SIXTY-FIVE lessons of the foreign far line, then TEN lessons of the nearest
        // bystander line Magnitude, then THIRTY-FIVE foreign lessons of the gap,
        // all at 3e-3, and further on the same window and the same repair. 230 lessons in all. This is
        // the third odd multiple of five; the straight line over the tens gives +0.052690 for it.
        // Lessons 1-65 must match bit for bit the arm "gap 15" of experiment 134.
        // The original comment of experiment 134 for this same arm is kept below.
        // Experiment 134, arm A is a gap of FIFTEEN lessons at the thread's FULL rate:
        // EIGHTY-FIVE lessons of the foreign far line, then TEN lessons of the nearest
        // bystander line Magnitude, then FIFTEEN foreign lessons of the gap, all
        // at one and the same rate 3e-3, and further on the same window and the same repair. 230
        // lessons in all. This point stands between the measured full-rate lengths
        // 10 (+0.171740) and 20 (+0.128518); the middle of the straight line between them is +0.150129.
        // Lessons 1-95 must match bit for bit the arm "gap 15" of experiment 131:
        // the rate of the gap cannot affect the lessons that go before it.
        // The original comment of experiment 131 for this same arm is kept below.
        var armA = RunArm("A_dose_zero_sign_lessons", fixture, fixture.CurrentIndexedSource,
            fixture.CorrectedSource, ArmLessonsExtendedRecovery, DoseSmallWindowStart, TwoRowWindow, true,
            ArmSftLearningRateHigh, 1, false, SecondRowDoseFull, SameRowPreLessons,
            true,
            true,
            LongRunForeignLessons,
            PreWindowForeignTailLessonsTwentyThree,
            false,
            true,
            ArmSftLearningRateHigh,
            InterleaveGrainFive,
            false,
            0,
            RepairFillerLessons,
            authorityPath, digest, salt, outputRoot, ref forwards, token);
        // Experiment 131, arm B is a gap of TWENTY-FIVE lessons at the same tenth
        // of the rate: SEVENTY-FIVE foreign lessons at the thread's rate, then TEN lessons
        // of Magnitude, then TWENTY-FIVE foreign lessons of the gap at the rate 3e-4.
        // There is exactly one difference between the arms, the length of the gap. This point stands between
        // the measured lengths 20 (-0.161950) and 30 (-0.019958). Lessons 1-75 must
        // match bit for bit both arm A and the arm "gap 20" of experiment 130.
        // Experiment 144, arm B is dose ten: every sixth repair lesson teaches Sign, that
        // is, lessons 186, 197, 208, 219, 230, 246, 257, 268, 279 and 290. The other
        // fifty teach Abs. Lessons 1-185 must match arm A bit for bit.
        // Experiment 143, arm B: the repair teaches Sign. The difference between the arms in each
        // cell of the square is the measured quantity itself. Lessons 1-111 must match
        // arm A bit for bit: the first lesson with the mark corrected is the 112th.
        // Experiment 142, arm B: the repair teaches Sign, that is, exactly the line that
        // the first of the five pairs measures. The block grain is the same as in arm A, five.
        // The answer known in advance: this arm must be higher on the line Sign.
        // Lessons 1-170 must match arm A bit for bit: the choice of the repair text cannot
        // affect what goes before the window.
        // The original comments of the former experiments for this same arm are kept below.
        // Experiment 139, arm B is grain twenty, a section of 240 lessons: 12 blocks of
        // twenty, 120 repair and 120 foreign lessons, the end of the section is a repair one. This
        // arm oscillated more than all the others in experiment 138, so it is the one on which
        // the spread of the measure is checked. Lessons 1-290 must match bit for bit the arm "by twenty"
        // of experiment 138 (4060 values).
        // The original comment of experiment 138 for this same arm is kept below.
        // Experiment 138, arm B is a block grain of TWENTY: twenty foreign lessons, twenty
        // repair ones, and so three times. The same composition of the section, the same age of the last
        // repair. Lessons 1-190 match the dense arm of experiment 137, because both
        // begin the section with a long foreign block.
        // The original comment of experiment 137 for this same arm is kept below.
        // Experiment 137, arm B is the SPACED repair: a foreign and a repair lesson alternate
        // one to one over the whole section 171-290, that is, the same 60 repair and 60 foreign
        // lessons in another order. The last lesson of the section is a repair one, as in arm A.
        // Lessons 1-171 must match arm A bit for bit (2394 values), and lessons
        // 1-170 the arm "twenty-three" of experiment 136.
        // The original comment of experiment 136 for this same arm is kept below.
        // Experiment 136, arm B is a gap of TWENTY-THREE lessons, a repair of A HUNDRED AND EIGHTY
        // lessons. This arm lagged in experiment 135: a rise over the first sixty repair
        // lessons of +0.042648 against +0.142122. Lessons 1-170 must match bit for bit
        // the arm "twenty-three" of experiment 135 (2380 values), and the difference between the arms at
        // lesson 230 must be exactly 0.078793.
        // The original comment of experiment 135 for this same arm is kept below.
        // Experiment 135, arm B is a gap of TWENTY-THREE lessons at the FULL rate:
        // SEVENTY-SEVEN foreign lessons, then TEN lessons of Magnitude, then TWENTY-THREE
        // foreign lessons of the gap, all at 3e-3. The length is not a multiple of five and lies
        // between two multiples of five; the straight line over the tens gives +0.109840. There is exactly one
        // difference between the arms: the length of the gap. Lessons 1-77 must match bit for bit
        // the arm "gap 15" of experiment 134, and lessons 1-65 also arm A.
        // The original comment of experiment 134 for this same arm is kept below.
        // Experiment 134, arm B is a gap of TWENTY-FIVE lessons at the FULL rate:
        // SEVENTY-FIVE foreign lessons, then TEN lessons of Magnitude, then TWENTY-FIVE
        // foreign lessons of the gap, all at 3e-3. There is exactly one difference between
        // the arms: the length of the gap. This point stands between the measured full-rate
        // lengths 20 (+0.128518) and 30 (+0.078592); the middle of the straight line is +0.103555.
        // Lessons 1-85 must match bit for bit the arm "gap 25" of experiment 131,
        // and lessons 1-75 also arm A of this run.
        // The original comment of experiment 131 for this same arm is kept below.
        var armB = RunArm("B_dose_ten_sign_lessons", fixture, fixture.CurrentIndexedSource,
            fixture.CorrectedSource, ArmLessonsExtendedRecovery, DoseSmallWindowStart, TwoRowWindow, true,
            ArmSftLearningRateHigh, 1, false, SecondRowDoseFull, SameRowPreLessons,
            true,
            true,
            LongRunForeignLessons,
            PreWindowForeignTailLessonsTwentyThree,
            false,
            true,
            ArmSftLearningRateHigh,
            InterleaveGrainFive,
            false,
            SecondRowRepairEverySixth,
            RepairFillerLessons,
            authorityPath, digest, salt, outputRoot, ref forwards, token);

        whole.Stop();
        process.Refresh();
        Beat("both arms done, writing result");

        WriteNew(Path.Combine(outputRoot, "n63c-probe.json"), new
        {
            instrument = "N63C-PROBE",
            experiment144 = new
            {
                question = "Какая из двух мерок правильно упорядочивает плечи на известном ответе СРЕДНЕГО размера",
                whereTheQuestionCameFrom = "на очень крупном эффекте с известным ответом справились обе мерки по 100% точек (опыт 142); на среднем эффекте без известного ответа дискретная дала 96,7%, перевес 56,2% (опыт 141); а в квадрате имя против правила они дали противоположный ответ и отбросить одну не удалось (опыт 143). Нужен случай с известным ответом на среднем масштабе",
                singleFactor = "сколько уроков ремонта учат строке Sign: ноль или десять из шестидесяти. Доза уменьшена в шесть раз относительно опыта 143, чтобы эффект оказался средним",
                knownAnswer = "плечо, десять раз учившее Sign, обязано быть лучше по строке Sign, чем плечо, не учившее её ни разу. Это следует из расписания уроков, а не из показаний",
                doseSchedule = "каждый шестой урок ремонта по порядку: уроки 186, 197, 208, 219, 230, 246, 257, 268, 279 и 290. Арифметика расписания проверена до прогона. Последний урок плеча учит Sign, как в опыте 143, поэтому давность прямого обучения сопоставима",
                declaredMeasure = "средняя разница по паре Sign в долях верных токенов по точкам остановки 230-290 — проверка, что эффект действительно средний",
                declaredSecondMeasure = "согласованность вердикта по паре Sign для дискретной величины",
                declaredThirdMeasure = "то же для перевеса — главное сравнение опыта",
                declaredFourthMeasure = "то же по среднему из трёх пар клетки A и по всему квадрату",
                declaredFifthMeasure = "доза в сравнении с опытом 143: во сколько раз эффект от десяти уроков меньше эффекта от шестидесяти",
                knownBaseline = "опыт 143: шестьдесят уроков, учивших Sign, дали по паре Sign +0,244340 и согласованность 100%; клетки квадрата A +0,200814, B -0,024794, C +0,082485, D -0,068304",
                honestTrackRecord = "131 — ноль из пяти; 132, 134, 135, 136 — опровергнуто; 133 — сбылось, но причина найдена чтением кода; 137 — опровергнуто по правилу; 138 и 139 — сбылись; 140, 141, 142, 143 — опровергнуто. Итог: три попадания из тринадцати",
                declaredPrediction = "средняя разница по паре Sign в долях верных токенов лежит в полосе 0,01...0,12; согласованность дискретной величины по паре Sign не меньше 90%; согласованность перевеса по паре Sign меньше 90%",
                predictionBasis = "части вторая и третья опираются на опыт 141, где на среднем эффекте дискретная величина дала 96,7%, а перевес 56,2%. Часть первая — оценка дозы: шестьдесят уроков дали +0,244, значит десять при линейной зависимости дадут около +0,04, при затухающей меньше",
                predictionWeakness = "нить многократно находила, что зависимости в этом приборе не линейны и не монотонны, поэтому оценка дозы может не сбыться и адъюдикация окажется не на том масштабе. Третья часть прямо противоречит опыту 143, где перевес был устойчив; это и есть предмет спора",
                rivalPredictionOne = "обе мерки справляются: перевес тоже даёт не меньше 90%. Тогда провал перевеса в опыте 141 объясняется не размером эффекта, а чем-то ещё",
                rivalPredictionTwo = "ни одна не справляется: обе ниже 90%. Тогда средний масштаб недоступен нити вовсе",
                rivalPredictionThree = "эффект не средний: средняя разница вне полосы 0,01...0,12. Тогда адъюдикация прошла не на том масштабе",
                rivalPredictionFour = "прибор сломан: встроенная проверка даёт расхождение либо уроков с меткой corrected-sign не ровно десять",
                declaredSixthPrediction = "четыре встроенные проверки: уроки 1-290 плеча A совпадают с плечом A опыта 143 по всем величинам (11 020 значений); уроки 1-185 обоих плеч совпадают между собой (7030 значений); в плече B ровно десять уроков с меткой corrected-sign на назначенных местах, в плече A таких ноль; состав участка — 60 ремонтных и 60 чужих уроков, 24 блока по пять, конец ремонтный, всего 290 уроков",
                whatItWillMean = "дискретная побеждает — спор решён и квадрат опыта 143 читается по ней; обе справляются — провал перевеса в опыте 141 получает другое объяснение; ни одна — средний масштаб недоступен и квадрат придётся пометить неизмеренным; эффект не средний — ответ о дозе получен, спор отложен",
                mainLimitation = "известный ответ здесь — только знак разницы, а не её величина. Опыт не проверяет, кто вернее оценивает насколько",
                secondLimitation = "один уровень дозы — десять уроков из шестидесяти; других уровней в прогоне нет",
                thirdLimitation = "плечо B учит Abs пятьдесят раз вместо шестидесяти, поэтому плечи различаются не только дозой Sign. Неустранимо при постоянном числе уроков",
                fourthLimitation = "носитель известного ответа — одна пара Sign; остальные одиннадцать измеряются, но в адъюдикацию не входят",
                fifthLimitation = "точек остановки 61",
                sixthLimitation = "одна крупность блока — пять, одна длина промежутка 23, одна скорость обучения",
                seventhLimitation = "состояние оптимизатора у двух тренеров общее, как во всех плечах нити начиная с опыта 119",
                builtInCheckOne = "уроки 1-290 плеча A совпадают с плечом A опыта 143 по всем величинам",
                builtInCheckTwo = "уроки 1-185 обоих плеч совпадают побитово между собой; граница выведена из арифметики расписания и проверена до прогона",
                builtInCheckThree = "в плече B ровно десять уроков с меткой corrected-sign на уроках 186, 197, 208, 219, 230, 246, 257, 268, 279, 290; в плече A их ноль",
                builtInCheckFour = "состав участка: 60 ремонтных и 60 чужих уроков, 24 блока по пять, конец ремонтный, всего 290 уроков"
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
                $"по {ArmLessonsExtendedRecovery} SFT-обновлений в каждом плече вместо одного, иначе эффект коллизии не наблюдаем; длины плеч совпадают",
                $"оба плеча получают ровно {OwnRowDoseSmall} уроков ближайшей посторонней строки Magnitude и один и тот же доокнный блок из {LongRunForeignLessons} уроков; различается только ДЛИНА промежутка перед окном — {PreWindowForeignTailLessonsThirtyFive} уроков в плече A против {PreWindowForeignTailLessonsTwentyThree} в плече B, и оба промежутка идут на полной скорости нити {ArmSftLearningRateHigh}; это единственный изучаемый фактор",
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
                armSftUpdates = ArmLessonsExtendedRecovery * 2,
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
        int preWindowForeignLessons,
        int preWindowForeignTailLessons,
        bool preWindowGapIsOwnRow,
        bool slowRateAppliesToGapOnly,
        float preOtherRowRate,
        int repairBlockSize,
        bool repairTeachesSecondRow,
        int secondRowRepairEveryNth,
        int repairFillerLessons,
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
        // Experiment 140: the batches of the five sign rule pairs are built once per arm and
        // after that are only read at each lesson.
        var signFamilyBatches = PrepareSignFamilyBatches(models.Tokenizer);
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
            // Experiment 142: what the repair lessons teach after the window. By default it is the right
            // answer of the trained line Abs, as in all the former arms of the thread. With
            // another value it is the right answer of the damaged line Sign, that is,
            // exactly the text that is measured by the first of the five pairs. This gives
            // a case with an answer known in advance: direct training must raise
            // the measured pair.
            var recoveryTexts = new List<(string Label, List<int> Ids)>
            {
                ("corrected", repairTeachesSecondRow ? secondCorrectedIds : alternateIds!)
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
                // Experiment 123: the foreign tail. There are exactly preWindowForeignLessons foreign lessons,
                // but the last preWindowForeignTailLessons of them are moved from the beginning
                // of the block to the end of the pre-window section, that is, they stand AFTER the close
                // practice. With a zero tail the expression matches experiment 122 character
                // for character, so arm A of experiment 123 repeats it byte for byte.
                // Experiment 126: the number of foreign lessons became a value of the arm. With the value
                // PreWindowForeignLessons the expression is the former one, so the long arm
                // repeats experiment 125 bit for bit; the short arm receives forty.
                // Experiment 127: the gap before the window can be taken either by the foreign far
                // line, as in all the former arms, or by the right text of the repairing
                // line. The number of foreign lessons of the BEGINNING is counted separately, because with
                // its own gap there are no foreign lessons in it at all; with a foreign gap
                // the expression is the former one, and arm A matches experiment 126 bit for bit.
                var inPreWindowGap = preWindowForeignTailLessons > 0
                    && i >= badBatchStart - preWindowForeignTailLessons
                    && i < badBatchStart;
                var isPreWindowForeignTail = inPreWindowGap && !preWindowGapIsOwnRow;
                var isPreWindowOwnGap = inPreWindowGap && preWindowGapIsOwnRow;
                var preWindowForeignHeadLessons = preWindowForeignLessons
                    - (preWindowGapIsOwnRow ? 0 : preWindowForeignTailLessons);
                var isPreOtherRow = preWindowForeignFirst
                    ? i < preWindowForeignHeadLessons
                        || isPreWindowForeignTail
                    : i < badBatchStart && i >= preWindowSameRowLessons;
                var isStale = isFirstRowBadSlot
                    || (inWindow && windowIndex % 4 == 2 && !isFiller);
                var isRecovery = i >= badBatchStart + badBatchLength;
                // Experiment 137: the arrangement of the lessons of the recovery section. At
                // an equal number of repair and foreign lessons the dense arm puts
                // first all the foreign ones and then all the repair ones; the spaced one alternates
                // them one to one. In both cases the last lesson of the section is
                // a repair one, so the age of the last repair is the same and
                // the experiment measures the arrangement, not the age.
                var recoveryIndex = isRecovery
                    ? i - (badBatchStart + badBatchLength)
                    : -1;
                // Experiment 138: the section is divided into blocks of size repairBlockSize;
                // an even block by count is foreign, an odd one is a repair one. At
                // size 1 this is the interleaving one lesson at a time of experiment 137, at
                // size 60 it is one solid block of the same experiment, so the new
                // setting generalises both former arrangements without changing them.
                var isRepairFiller = isRecovery
                    && (recoveryIndex / repairBlockSize) % 2 == 0;
                // Experiment 144: the ordinal number of a repair lesson inside
                // the recovery section, counting from zero. The blocks go in pairs
                // "foreign, repair", so the number is computed by the arithmetic
                // of the schedule, without a counter: how many full pairs have passed, multiplied
                // by the size of the block, plus the place inside the current repair block.
                var repairOrdinal = isRecovery && !isRepairFiller
                    ? (recoveryIndex / (2 * repairBlockSize)) * repairBlockSize
                        + (recoveryIndex % (2 * repairBlockSize)) - repairBlockSize
                    : -1;
                // Every N-th repair lesson teaches the damaged line Sign instead of
                // the trained Abs. At zero there is not one such lesson, and the arm
                // behaves exactly like the former arms of the thread.
                var repairTeachesSignHere = secondRowRepairEveryNth > 0
                    && repairOrdinal >= 0
                    && (repairOrdinal + 1) % secondRowRepairEveryNth == 0;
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
                    // Experiment 128: the mark shows both the place of the lesson and its cost, so that the composition
                    // of the arm is read by the marks without referring to the settings of the run.
                    lessonLabel = isPreWindowForeignTail
                        ? (slowForeignLessons ? "pre-far-tail-slow" : "pre-far-tail")
                        : (slowForeignLessons && !slowRateAppliesToGapOnly
                            ? "pre-far-slow" : "pre-far");
                    lessonIds = fillerIds;
                }
                else if (isPreWindowOwnGap)
                {
                    // Experiment 127: a lesson of the gap in the arm "its own gap" goes with the same
                    // text with which the repair will go later and is marked separately, so that
                    // the composition of the arm is read by the marks without referring to the settings of the run.
                    lessonLabel = "pre-gap-own";
                    lessonIds = recoveryTexts[0].Ids;
                }
                else if (isStale)
                {
                    lessonLabel = secondRowTurn ? "stale-second" : "stale";
                    lessonIds = secondRowTurn ? secondStaleIds : sftIds;
                }
                else if (isRepairFiller)
                {
                    // Experiment 137: a foreign lesson INSIDE the recovery section.
                    // The text is the same as that of the foreign pre-window lessons, but the mark is its own,
                    // so that the composition of the section can be read from the marks without turning to
                    // the settings of the run.
                    lessonLabel = "repair-filler-far";
                    lessonIds = fillerIds;
                }
                else
                {
                    repairIndex++;
                    // Experiment 126: the pre-window lessons that got neither into the foreign block
                    // nor into the foreign tail receive the text of the nearest bystander
                    // line Magnitude in both arms, and there are exactly ten such lessons
                    // in both arms. The tail is also one and the same in both arms,
                    // thirty lessons. The difference of the arms is set only by how many
                    // foreign lessons stand BEFORE the practice: ten against seventy.
                    var isPreWindowLesson = i < badBatchStart;
                    var useNeighbourText = isPreWindowLesson && preWindowOwnRowIsNeighbour;
                    // Experiment 144: a repair lesson that falls under the dose teaches Sign and
                    // is marked separately, so that their number can be read from the marks.
                    lessonLabel = secondRowTurn
                        ? "corrected-second"
                        : useNeighbourText ? "pre-near"
                        : repairTeachesSignHere ? "corrected-sign"
                        : recoveryTexts[0].Label;
                    lessonIds = secondRowTurn
                        ? secondCorrectedIds
                        : useNeighbourText ? neighbourTexts[0].Ids
                        : repairTeachesSignHere ? secondCorrectedIds
                        : recoveryTexts[0].Ids;
                }
                // Experiment 119: a foreign pre-window lesson of arm B goes with the slow trainer, all
                // the other lessons of both arms with the ordinary one.
                // Experiment 128: the cheap rate can be applied to the whole foreign block,
                // as in experiment 119, or only to the lessons of the gap. The second case
                // leaves the beginning of the run at the thread's rate, so lessons 1-80
                // match the ordinary arm bit for bit.
                var useSlowTrainer = slowForeignLessons && isPreOtherRow
                    && (!slowRateAppliesToGapOnly || isPreWindowForeignTail);
                var lessonTrainer = useSlowTrainer ? preTrainer : sftTrainer;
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

                // Experiment 140: the readings of the five sign rule pairs at this same lesson.
                // Read only: the weights do not change, the training is not touched.
                var signFamilyMargins = new double[signFamilyBatches.Count];
                // Experiment 141: the share of correct tokens of the same pair. It is taken from the same
                // pass as the margin, so there is not a single new measurement.
                var signFamilyCorrect = new int[signFamilyBatches.Count];
                var signFamilyDenominator = new int[signFamilyBatches.Count];
                for (var p = 0; p < signFamilyBatches.Count; p++)
                {
                    var pairBatch = signFamilyBatches[p].Batch;
                    var pairChosen = SideScore(models.Policy, pairBatch.ChosenIds,
                        pairBatch.ChosenResponseMask ?? pairBatch.ChosenMask);
                    var pairRejected = SideScore(models.Policy, pairBatch.RejectedIds,
                        pairBatch.RejectedResponseMask ?? pairBatch.RejectedMask);
                    forwards += 2;
                    signFamilyMargins[p] = pairChosen.MeanLogProbability
                        - pairRejected.MeanLogProbability;
                    // Experiment 141: how many tokens of the right answer are guessed when
                    // the correct prefix is forced, and how many of them there are
                    // in all. Both numbers are already counted by this same pass.
                    signFamilyCorrect[p] = pairChosen.CorrectTargets;
                    signFamilyDenominator[p] = pairChosen.TargetCount;
                }

                doseCurve.Add(new
                {
                    lesson = i + 1,
                    heldoutMarginOne = heldoutMargins[0],
                    heldoutMarginTwo = heldoutMargins[1],
                    // Experiment 77: the margin of the far line, an added reading.
                    heldoutMarginThree = heldoutMargins[2],
                    // Experiment 140: five readings of one ability, in the same order
                    // as the pairs declared in the card.
                    signFamilyMargins,
                    // Experiment 141: the discrete reading of the same five pairs, in the same
                    // order. It is recorded next to the margin, so that both quantities
                    // can be compared on one and the same trajectory.
                    signFamilyCorrect,
                    signFamilyDenominator,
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

    // Experiment 140: a separate set of batches for the five sign rule pairs. It is built in the same way
    // as the main set and is used only for taking the readings.
    private static IReadOnlyList<DpoVectorBatch> PrepareSignFamilyBatches(BpeTokenizer tokenizer)
    {
        var preferences = new LogicalDpoPreferenceExample[SignFamily.Length];
        for (var index = 0; index < SignFamily.Length; index++)
            preferences[index] = Preference(SignFamily[index].Prompt,
                SignFamily[index].Chosen, SignFamily[index].Rejected);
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
