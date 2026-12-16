// Experiment KNN-DOMAIN-CONSTRUCTOR-ROUTE-01. The trainable router of the profile.
//
// This is the same trainable KNN memory of project 18 as in the domain models, but its
// learned answer is the identifier of the profile. The route is chosen by the real
// scores of the candidates; the former dictionary fallback path is not connected here, and
// the rounded confidence .90 is not used in place of the margin.
namespace Kdp01Probe;

using System.Globalization;

// The router's decision: what is chosen, with what margin, and whether on this
// ground a domain model may be built at all.
public sealed record RouteDecision(
    string TopProfile,
    double TopScore,
    string? SecondProfile,
    double SecondScore,
    double Margin,
    bool CanSelect,
    string Reason,
    string DomainPayload,
    IReadOnlyDictionary<string, double> ProfileScores);

public sealed class ProfileRouter
{
    // The thresholds are chosen parameters of a small experiment, not a calibrated probability.
    public const double MinimumScore = 0.35;
    public const double MinimumMargin = 0.05;
    public const string Clarify = "CLARIFY";

    private readonly LearnedDomainState _state;
    private readonly DomainKnnLearningModel _reader;

    public ProfileRouter(LearnedDomainState state)
    {
        _state = state;
        // An empty array of functions: the router ranks like the native module.
        _reader = new DomainKnnLearningModel(state);
    }

    public int LessonCount => _state.Examples.Count;

    public RouteDecision Predict(string userRequest)
    {
        var payload = ExtractPayload(userRequest);
        if (_state.Examples.Count == 0)
            return new RouteDecision(Clarify, 0.0, null, 0.0, 0.0, false,
                "маршрутизатор не обучен: маршрута нет", payload,
                new Dictionary<string, double>(StringComparer.Ordinal));

        var candidates = _reader.NativeCandidates(userRequest);
        if (candidates.Count == 0)
            return new RouteDecision(Clarify, 0.0, null, 0.0, 0.0, false,
                "кандидатов не найдено", payload, new Dictionary<string, double>(StringComparer.Ordinal));

        // The score of a profile is the maximum of the native score among its candidates.
        var byProfile = new Dictionary<string, double>(StringComparer.Ordinal);
        var bestCandidate = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var candidate in candidates)
        {
            var profile = _state.ById[candidate.ExampleId].Output;
            if (!byProfile.TryGetValue(profile, out var current)
                || candidate.NativeScore > current
                || (Math.Abs(candidate.NativeScore - current) < 1.0e-12
                    && string.CompareOrdinal(candidate.ExampleId, bestCandidate[profile]) < 0))
            {
                byProfile[profile] = candidate.NativeScore;
                bestCandidate[profile] = candidate.ExampleId;
            }
        }

        // The first and the second are necessarily DIFFERENT profiles; on a tie the order
        // is set by the identifier of the best candidate.
        var ordered = byProfile
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => bestCandidate[pair.Key], StringComparer.Ordinal)
            .ToArray();
        var top = ordered[0];
        var second = ordered.Length > 1 ? ordered[1] : default;
        var secondScore = ordered.Length > 1 ? second.Value : 0.0;
        var margin = top.Value - secondScore;

        string reason;
        bool canSelect;
        if (string.Equals(top.Key, Clarify, StringComparison.Ordinal))
        {
            canSelect = false;
            reason = "верхний класс — уточнение";
        }
        else if (top.Value < MinimumScore)
        {
            canSelect = false;
            reason = string.Create(CultureInfo.InvariantCulture, $"оценка {top.Value:0.0000} ниже порога {MinimumScore}");
        }
        else if (margin < MinimumMargin)
        {
            canSelect = false;
            reason = string.Create(CultureInfo.InvariantCulture, $"отрыв {margin:0.0000} ниже порога {MinimumMargin}");
        }
        else
        {
            canSelect = true;
            reason = string.Create(CultureInfo.InvariantCulture, $"выбран {top.Key}: оценка {top.Value:0.0000}, отрыв {margin:0.0000}");
        }

        return new RouteDecision(top.Key, top.Value, ordered.Length > 1 ? second.Key : null,
            secondScore, margin, canSelect, reason, payload, byProfile);
    }

    // One common envelope format for all the profiles: the payload is the text
    // after the first colon of the outer query. There are no different rules for the expected
    // profile here.
    public static string ExtractPayload(string userRequest)
    {
        var text = userRequest ?? string.Empty;
        var cut = text.IndexOf(": ", StringComparison.Ordinal);
        return cut < 0 ? text : text[(cut + 2)..];
    }
}
