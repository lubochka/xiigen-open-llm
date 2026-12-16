// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Typed trained-router signal for normal skill selection.
//
// Who holds trainable authority here. The route decision belongs to a trained unit
// at the permitted `ILogicalUnit<TInput,TOutput>` level:
// `AgentInfrastructure.Logical.KnnLogicalUnit<string, RouteDecision>`. It has
// a training entry (`Train`), its own trained state (BPE vocabulary, nearest-neighbor
// index, accepted lessons), and a state-reading entry (`ExecuteAsync`).
// This file is NOT a new trainable mechanism and does not become an authority: it
// only carries the trained unit's existing answer to skill selection and
// checks that this transfer is valid.
//
// What forms the deterministic baseline here. Jaccard similarity of word predicates and
// the 0.40 threshold in `SkillRetriever` remain the deterministic baseline
// (eval/baseline, an internal detail). They are not claimed as a trained capability
// and do not change in this slice.
//
// Why validation is mandatory. The signal comes from outside selection, so it may
// name a nonexistent skill, come from a different training domain or model,
// or carry a meaningless score. Any such signal must be rejected
// BEFORE returning the skill list, rather than converted into maximum priority.
namespace AgentAlgorithms.Skills;

// The trained router's answer as read by skill selection:
// which skill trained memory named, with what score, from which model and
// domain. The score is a ranking score, NOT the probability of a correct
// answer.
public sealed record LearnedSkillRouteSignal(string SkillId, double Score, string ModelId, string DomainId);

// Selected consumer configuration: the model and domain for
// which the consumer has already selected a route. A signal is valid only within it.
public sealed record SkillRouteConfiguration(string ModelId, string DomainId);

// Bind a trained-router signal to the selected configuration.
// The same inspection serves two paths: the normal consumer receives
// a typed refusal without an exception, while direct skill selection with
// an invalid signal receives an invalid-argument exception.
public static class LearnedSkillRouteSignalBinder
{
    // Lower bound of a valid signal score: a score below zero is meaningless.
    public const double MinimumScore = 0.0;

    // Upper bound of a valid signal score: a score above one would make
    // one signal stronger than any conceivable deterministic baseline.
    public const double MaximumScore = 1.0;

    // Refusal code: the score is not a finite number within [0,1].
    public const string ScoreOutOfRangeCode = "LEARNED_SKILL_ROUTE_SCORE_OUT_OF_RANGE";

    // Refusal code: the named skill is absent from the skill catalogue.
    public const string UnknownSkillCode = "LEARNED_SKILL_ROUTE_SKILL_UNKNOWN";

    // Refusal code: the signal's model or domain does not match the selected configuration.
    public const string ConfigurationMismatchCode = "LEARNED_SKILL_ROUTE_CONFIGURATION_MISMATCH";

    // Refusal code: the signal was supplied without a selected configuration, leaving nothing to bind it to.
    public const string ConfigurationMissingCode = "LEARNED_SKILL_ROUTE_CONFIGURATION_MISSING";

    // Key through which the normal consumer passes the trained-router signal.
    public const string SignalMetadataKey = "learned_skill_route.signal";

    // Key through which the normal consumer passes the selected configuration.
    public const string ConfigurationMetadataKey = "learned_skill_route.configuration";

    // Key where the consumer records whether the learned signal was applied.
    public const string AppliedMetadataKey = "learned_skill_route.applied";

    // Key where the consumer records an explicit refusal instead of silently falling back.
    public const string RefusalMetadataKey = "learned_skill_route.refusal_code";

    // Bind the signal to the selected configuration and return either an allowed
    // signal or an explicit refusal. An absent signal is a valid case:
    // skill selection then retains its original behavior without a learned term.
    public static OperationResult<LearnedSkillRouteSignal?> Bind(
        LearnedSkillRouteSignal? signal,
        SkillRouteConfiguration? configuration)
    {
        // An absent signal is allowed and means "no learned term."
        if (signal is null)
            return OperationResult<LearnedSkillRouteSignal?>.Ok(null);

        // The shared inspection returns the first refusal reason code found, or none.
        var refusalCode = Inspect(signal, configuration);

        // A detected reason becomes a typed refusal: the consumer must
        // report it and must not call a silent fallback a training result.
        if (refusalCode is not null)
            return OperationResult<LearnedSkillRouteSignal?>.Fail(Describe(refusalCode, signal, configuration), refusalCode);

        // The signal passed validation and may participate in ranking.
        return OperationResult<LearnedSkillRouteSignal?>.Ok(signal);
    }

    // Shared signal inspection. Check order is fixed: score first, because
    // a meaningless score is a distinct defect class that must not be hidden
    // behind a configuration mismatch.
    public static string? Inspect(LearnedSkillRouteSignal signal, SkillRouteConfiguration? configuration)
    {
        // A null signal reference does not reach this inspection: the caller handles it.
        ArgumentNullException.ThrowIfNull(signal);

        // The score must be finite: NaN and infinities are rejected.
        if (double.IsNaN(signal.Score) || double.IsInfinity(signal.Score))
            return ScoreOutOfRangeCode;

        // The score must lie within [0,1], like confidence in the original experiment.
        if (signal.Score < MinimumScore || signal.Score > MaximumScore)
            return ScoreOutOfRangeCode;

        // An empty skill identifier does not identify an existing skill.
        if (string.IsNullOrWhiteSpace(signal.SkillId))
            return UnknownSkillCode;

        // A signal is allowed only for a skill that actually exists in the catalogue.
        if (!CatalogueContainsSkill(signal.SkillId))
            return UnknownSkillCode;

        // Without a selected configuration, the signal cannot be bound to a model and domain.
        if (configuration is null)
            return ConfigurationMissingCode;

        // Empty configuration fields also prevent proving a match.
        if (string.IsNullOrWhiteSpace(configuration.ModelId) || string.IsNullOrWhiteSpace(configuration.DomainId))
            return ConfigurationMissingCode;

        // The signal's model must match the selected configuration's model.
        if (!string.Equals(signal.ModelId, configuration.ModelId, StringComparison.Ordinal))
            return ConfigurationMismatchCode;

        // The signal's domain must match the selected configuration's domain.
        if (!string.Equals(signal.DomainId, configuration.DomainId, StringComparison.Ordinal))
            return ConfigurationMismatchCode;

        // All conditions hold: there is no refusal reason.
        return null;
    }

    // Check whether the named skill exists in the skill catalogue by name.
    public static bool CatalogueContainsSkill(string skillId)
    {
        // Enumerate the entire catalogue: mandatory skills also count as existing skills.
        foreach (var trigger in SkillTriggerLibrary.All)
        {
            // Compare names exactly: a similar name does not identify another skill.
            if (string.Equals(trigger.SkillName, skillId, StringComparison.Ordinal))
                return true;
        }

        // No catalogue skill has this name.
        return false;
    }

    // Human-readable refusal explanation for reports and exception text.
    public static string Describe(string refusalCode, LearnedSkillRouteSignal signal, SkillRouteConfiguration? configuration)
    {
        // For each refusal reason, the text names both the observed value and the expectation.
        return refusalCode switch
        {
            // The score is outside the allowed interval or is not a number at all.
            ScoreOutOfRangeCode =>
                $"Оценка обученного сигнала должна быть конечным числом в отрезке [{MinimumScore}, {MaximumScore}]; получено {signal.Score}.",

            // The named skill is absent from the catalogue.
            UnknownSkillCode =>
                $"Обученный сигнал назвал навык «{signal.SkillId}», которого нет в каталоге навыков.",

            // The configuration was not supplied or is empty.
            ConfigurationMissingCode =>
                "Обученный сигнал подан без выбранной модели и предметной темы, поэтому привязать его не к чему.",

            // The signal's model or domain does not belong to the selected configuration.
            ConfigurationMismatchCode =>
                $"Обученный сигнал относится к модели «{signal.ModelId}» и теме «{signal.DomainId}», "
                + $"а выбраны модель «{configuration?.ModelId}» и тема «{configuration?.DomainId}».",

            // An unexpected refusal code is not hidden behind a generic phrase.
            _ => $"Обученный сигнал отвергнут по причине «{refusalCode}»."
        };
    }
}
