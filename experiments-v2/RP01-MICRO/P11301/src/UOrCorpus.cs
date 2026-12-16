namespace P11301;

using System.Text;

// A typed answer of the unit. The label of the route is separated from the actual
// sequence of steps so that the consumer returns exactly the learned
// order of actions and not one word.
public sealed record OrderAnswer(string Route, string[] Steps);

// The origin of a feature of the task: which word of the input and at which place
// gave rise to it. The record is needed to prove that the feature came from the input
// of the task and not from the right answer.
public sealed record PredicateProvenance(
    string RowId,
    string FirstReviewWord,
    int FirstReviewWordIndex,
    string FirstEditWord,
    int FirstEditWordIndex,
    string DecidedOrderPredicate,
    string[] AllPredicates,
    string DerivedFrom);

// One row of the material of the set "a memory of the order of actions of one topic
// of orchestration" (U-OR from the common sets 35).
public sealed record UOrRow(
    string RowId,
    string Split,
    string BaseInput,
    string Route,
    string[] Steps)
{
    // The right answer of the row: the route and its sequence of steps.
    public OrderAnswer Gold => new(Route, Steps);

    // A long input: the same text plus 80 words of padding assigned by the card.
    public string LongInput => UOrCorpus.WithFiller(BaseInput);

    // The fingerprint of exactly those bytes of the long input that will go into the mechanism.
    public string LongInputHash => Evidence.TextSha256(LongInput);

    // The fingerprint of the short input without the padding.
    public string ShortInputHash => Evidence.TextSha256(BaseInput);
}

// The frozen material of the experiment. This class is the only source of truth about
// the content of the rows, their right answers and the padding. The normalization policy
// of the channels does not change it: both arms receive exactly these bytes.
public static class UOrCorpus
{
    // The label "first a review, then an edit".
    public const string ReviewFirst = "review-first";

    // The label "first an edit, then a review".
    public const string BuildFirst = "build-first";

    // The padding word assigned by the card.
    public const string FillerWord = "module";

    // The number of padding words per input assigned by the card.
    public const int FillerWordCount = 80;

    // The feature of the task "in the text the review stands before the edit".
    public const string OrderReviewThenEdit = "ORDER_REVIEW_THEN_EDIT";

    // The feature of the task "in the text the edit stands before the review".
    public const string OrderEditThenReview = "ORDER_EDIT_THEN_REVIEW";

    // A constant feature of the topic: it is the same in all rows, it cannot tell the classes
    // apart and is needed only for the form "two predicates" set by the card.
    public const string TopicPredicate = "TOPIC_CODE_CHANGE";

    // The words of a review that the extractor of features looks for in the input of the task.
    private static readonly string[] ReviewWords = ["review", "reviewing", "inspect", "inspecting"];

    // The words of an edit that the extractor of features looks for in the input of the task.
    private static readonly string[] EditWords = ["implement", "implementing", "edit", "editing"];

    // The eight lessons of the set U-OR verbatim from the common sets 35.
    public static readonly UOrRow[] Train =
    [
        new("u1", "TRAIN", "review code then implement change", ReviewFirst, ["review", "implement"]),
        new("u2", "TRAIN", "inspect code then implement change", ReviewFirst, ["review", "implement"]),
        new("u3", "TRAIN", "review module before editing it", ReviewFirst, ["review", "implement"]),
        new("u4", "TRAIN", "inspect module before editing it", ReviewFirst, ["review", "implement"]),
        new("u5", "TRAIN", "implement change then review code", BuildFirst, ["implement", "review"]),
        new("u6", "TRAIN", "implement change then inspect code", BuildFirst, ["implement", "review"]),
        new("u7", "TRAIN", "edit module before reviewing it", BuildFirst, ["implement", "review"]),
        new("u8", "TRAIN", "edit module before inspecting it", BuildFirst, ["implement", "review"])
    ];

    // The four rows of the exam of the set U-OR verbatim from the common sets 35.
    public static readonly UOrRow[] Exam =
    [
        new("e1", "EXAM", "review code before implementing change", ReviewFirst, ["review", "implement"]),
        new("e2", "EXAM", "inspect code before implementing change", ReviewFirst, ["review", "implement"]),
        new("e3", "EXAM", "implement change before reviewing code", BuildFirst, ["implement", "review"]),
        new("e4", "EXAM", "implement change before inspecting code", BuildFirst, ["implement", "review"])
    ];

    // The control of the preservation of the memory is all eight lessons with their original answer.
    public static UOrRow[] RetentionPanel => Train;

    // The twelve inputs of an ordinary reading: eight controls plus four exams.
    public static UOrRow[] TwelveReadoutRows => [.. Train, .. Exam];

    // The padding: the same text plus 80 repetitions of a neutral word. The right
    // answer does not change at that, only the length of the text changes.
    public static string WithFiller(string baseInput)
    {
        // The string is assembled once and with the same bytes for both arms.
        var builder = new StringBuilder(baseInput);

        // Exactly the assigned number of padding words, each after one space.
        for (var index = 0; index < FillerWordCount; index++)
        {
            builder.Append(' ');
            builder.Append(FillerWord);
        }

        // The result is the long input of the task.
        return builder.ToString();
    }

    // The extractor of the features of the task. It accepts ONLY the text of the input: there is no right
    // answer, no route and no steps at its input in any form, so
    // it cannot prompt the answer to itself. One and the same rule is applied to
    // the lessons and to the exam, to long and short rows, in both arms.
    public static string[] PredicatesFromInput(string input)
    {
        // The decision is derived completely from the parse of the input itself.
        return [Provenance("(без имени)", input).DecidedOrderPredicate, TopicPredicate];
    }

    // The same parse of the input but with the origin of every feature kept.
    public static PredicateProvenance Provenance(string rowId, string input)
    {
        // The text is divided into words; the letter case is removed, there are no punctuation marks in
        // the material.
        var words = (input ?? string.Empty)
            .ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // The place of the first word of a review in the input.
        var reviewIndex = -1;

        // The first word of a review itself.
        var reviewWord = "(нет)";

        // The place of the first word of an edit in the input.
        var editIndex = -1;

        // The first word of an edit itself.
        var editWord = "(нет)";

        // One pass over the words of the input: only the first hit is remembered.
        for (var index = 0; index < words.Length; index++)
        {
            // A word of a review is taken into account if a review was not met before.
            if (reviewIndex < 0 && ReviewWords.Contains(words[index]))
            {
                reviewIndex = index;
                reviewWord = words[index];
            }

            // A word of an edit is taken into account if an edit was not met before.
            if (editIndex < 0 && EditWords.Contains(words[index]))
            {
                editIndex = index;
                editWord = words[index];
            }
        }

        // The feature of the order: which of the two actions is named earlier in the input.
        // If one of the actions is not named, the feature of the order is not given out.
        var decided = reviewIndex >= 0 && editIndex >= 0
            ? (reviewIndex < editIndex ? OrderReviewThenEdit : OrderEditThenReview)
            : "ORDER_UNKNOWN";

        // The full record of the origin of the features of this row.
        return new PredicateProvenance(
            rowId,
            reviewWord,
            reviewIndex,
            editWord,
            editIndex,
            decided,
            [decided, TopicPredicate],
            "порядок первых упоминаний действий в тексте входа задачи; правильный ответ, маршрут и шаги извлекателю не передаются");
    }
}
