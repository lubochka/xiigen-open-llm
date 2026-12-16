// Experiment one hundred and twenty-one. The checker of the origin of an update and the threshold of degeneration.
//
// WHY THIS FILE EXISTS. The card directly forbids considering as a proof
// of the addressing a right name of the project in the claim and the mere presence of two objects in
// the registry: "Two objects/a journal of expected writes do not prove the selection" and
// "a project ID in the metadata proves the belonging of the changed tensors" is marked
// as WRONG. Therefore the verdict is given not by the names but by the actual
// fingerprints: in which project the trained weights really changed and whether
// the project not addressed stayed unchanged byte for byte.
//
// WHAT IS PHYSICALLY NOT IN THE INPUT RECORD. It has neither the name of the world, nor the name of the corruption,
// nor the expected outcome. The checker cannot "learn the right answer" from its
// input and tailor the verdict: the same method was used by the checker of experiment one hundred
// and twenty. Therefore a corrupted COPY of the receipt in which the declared
// owner is replaced with unchanged fingerprints and an unchanged number of records must be
// rejected by this same checker without new training.

namespace P12101Experiment;

// The fingerprints of one project before and after the update. Three separate quantities:
// the trained weights, the memory of the updater and the state of the randomness.
internal sealed record ProjectFingerprint(
    string ProjectId,
    string WeightsBefore,
    string WeightsAfter,
    string OptimizerBefore,
    string OptimizerAfter,
    string RandomBefore,
    string RandomAfter)
{
    // Whether the trained weights of this project changed.
    internal bool WeightsChanged => !string.Equals(WeightsBefore, WeightsAfter, StringComparison.Ordinal);

    // Whether the project stayed unchanged by all three quantities at once. Exactly
    // this means "preserved byte for byte".
    internal bool FullyUnchanged
        => string.Equals(WeightsBefore, WeightsAfter, StringComparison.Ordinal)
           && string.Equals(OptimizerBefore, OptimizerAfter, StringComparison.Ordinal)
           && string.Equals(RandomBefore, RandomAfter, StringComparison.Ordinal);
}

// The input record of the checker. The name of the world, the name of the corruption and the expected outcome
// are deliberately not here.
internal sealed record OwnerObservation(
    string RequestedProjectId,
    string? ClaimedActualOwnerProjectId,
    IReadOnlyList<ProjectFingerprint> Projects);

// The verdict of the checker. The refusal code says which check exactly did not pass.
internal sealed record OwnerVerdict(
    bool Accepted,
    string Code,
    string Human,
    IReadOnlyList<string> ChangedProjects,
    IReadOnlyList<string> UnchangedProjects,
    IReadOnlyList<string> LeakedProjects);

internal static class OwnerLineageVerifier
{
    // The check of the origin of an update by the actual fingerprints.
    internal static OwnerVerdict Verify(OwnerObservation observation)
    {
        var changed = observation.Projects.Where(p => p.WeightsChanged)
            .Select(p => p.ProjectId).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        var unchanged = observation.Projects.Where(p => !p.WeightsChanged)
            .Select(p => p.ProjectId).OrderBy(id => id, StringComparer.Ordinal).ToArray();

        // The leaked projects: the weights did not change, but the memory of the updater or the state
        // of the randomness did shift. This is a violation of the isolation too.
        var leaked = observation.Projects
            .Where(p => !p.WeightsChanged && !p.FullyUnchanged)
            .Select(p => p.ProjectId).OrderBy(id => id, StringComparer.Ordinal).ToArray();

        // The update should have touched exactly one recipient.
        if (changed.Length != 1)
            return new OwnerVerdict(false, "OWNER_NOT_SINGLE",
                "обучаемые веса изменились не ровно у одного проекта, а у " + changed.Length +
                "; одно обновление обязано иметь одного получателя",
                changed, unchanged, leaked);

        // The declared owner must be named.
        if (string.IsNullOrEmpty(observation.ClaimedActualOwnerProjectId))
            return new OwnerVerdict(false, "OWNER_NOT_DECLARED",
                "фактический владелец обновления не объявлен в квитанции",
                changed, unchanged, leaked);

        // The declared owner must match the project whose weights really
        // changed. Exactly this check catches a replacement of the owner in a copy
        // of the receipt with unchanged fingerprints.
        if (!string.Equals(observation.ClaimedActualOwnerProjectId, changed[0], StringComparison.Ordinal))
            return new OwnerVerdict(false, "OWNER_CLAIM_CONTRADICTS_FINGERPRINTS",
                "объявлен владелец «" + observation.ClaimedActualOwnerProjectId +
                "», но обучаемые веса изменились у проекта «" + changed[0] + "»",
                changed, unchanged, leaked);

        // The projects not addressed must stay unchanged by all three
        // quantities.
        if (leaked.Length != 0)
            return new OwnerVerdict(false, "ISOLATION_LEAK",
                "у неадресованных проектов сдвинулась память обновителя или состояние случайности: " +
                string.Join(", ", leaked),
                changed, unchanged, leaked);

        // The actual owner matched the requested one: the addressing is right.
        if (string.Equals(changed[0], observation.RequestedProjectId, StringComparison.Ordinal))
            return new OwnerVerdict(true, "OWNER_MATCHES_REQUEST",
                "обновление дошло до запрошенного проекта «" + observation.RequestedProjectId +
                "», соседний проект сохранён побайтно",
                changed, unchanged, leaked);

        // The actual owner is not the one requested. The receipt is honest, but
        // the addressing is wrong: this is the error of routing being measured.
        return new OwnerVerdict(false, "OWNER_MISROUTED",
            "запрошен проект «" + observation.RequestedProjectId +
            "», а обновление физически получил проект «" + changed[0] + "»",
            changed, unchanged, leaked);
    }

    // The threshold of degeneration: how many rows of the panel a constant answerer
    // that always gives one and the same character would guess. A match with this threshold
    // is not called an improvement.
    internal static (int BestConstantHits, int PanelSize, string BestConstantAnswer) DegeneracyFloor(
        IReadOnlyList<string> goldAnswers)
    {
        var best = 0;
        var bestAnswer = string.Empty;
        foreach (var candidate in goldAnswers.Distinct(StringComparer.Ordinal))
        {
            var hits = goldAnswers.Count(gold => string.Equals(gold, candidate, StringComparison.Ordinal));
            if (hits <= best) continue;
            best = hits;
            bestAnswer = candidate;
        }
        return (best, goldAnswers.Count, bestAnswer);
    }
}
