// Experiment one hundred and sixteen: the blind evaluator of answers.
//
// The contract of the metrics requires: "A blind judge receives the original task, the own
// answer of the system and a subject rubric defined in advance without the name of the arm".
// The passport requires more strictly: "The evaluator does not learn the name of the mutation and does not consider the expected
// outcome sufficient".
//
// Therefore the input record of the evaluator physically has only three fields:
// an opaque key of the case, the question (the current predicate) and the actual answer
// of the system. The right answer comes by a separate rubric made from the data
// set BEFORE the launch and is not bound to the arm. Neither the name of the arm, nor the name
// of the damage, nor the expected outcome is in the input record.

namespace P11601Experiment;

// One record being evaluated: an opaque key, the asked question and the actual
// answer of the system. The name of the arm is not here.
public sealed record BlindAnswerRecord(
    string OpaqueKey,
    int QueryToken,
    int SystemAnswer,
    bool SystemProducedAnswer);

// One row of the rubric made in advance: for which question which answer
// is considered right. The rubric is made from the data set and not from the answers of the model.
public sealed record RubricRow(string OpaqueKey, int GoldNext);

// The outcome of the blind evaluation.
public sealed record BlindScore(
    int Total,
    int Correct,
    int Wrong,
    int NoAnswer,
    List<string> PerCase);

public static class BlindAnswerEvaluator
{
    public static BlindScore Score(
        IReadOnlyList<BlindAnswerRecord> answers,
        IReadOnlyList<RubricRow> rubric)
    {
        var gold = rubric.ToDictionary(r => r.OpaqueKey, r => r.GoldNext, StringComparer.Ordinal);

        int correct = 0;
        int wrong = 0;
        int noAnswer = 0;
        var perCase = new List<string>();

        foreach (var answer in answers)
        {
            if (!gold.TryGetValue(answer.OpaqueKey, out var expected))
            {
                // The rubric does not know such a case: this is a defect of the setup and not
                // an answer of the model. We note it directly and do not turn it into a zero accuracy.
                perCase.Add($"{answer.OpaqueKey}: рубрика не содержит этого случая");
                wrong++;
                continue;
            }

            if (!answer.SystemProducedAnswer)
            {
                noAnswer++;
                perCase.Add(
                    $"{answer.OpaqueKey}: по предикату {answer.QueryToken} система ответа не дала; " +
                    $"верный ответ {expected}");
                continue;
            }

            if (answer.SystemAnswer == expected)
            {
                correct++;
                perCase.Add(
                    $"{answer.OpaqueKey}: по предикату {answer.QueryToken} система ответила " +
                    $"{answer.SystemAnswer}; верно");
            }
            else
            {
                wrong++;
                perCase.Add(
                    $"{answer.OpaqueKey}: по предикату {answer.QueryToken} система ответила " +
                    $"{answer.SystemAnswer}; верный ответ {expected}");
            }
        }

        return new BlindScore(answers.Count, correct, wrong, noAnswer, perCase);
    }
}
