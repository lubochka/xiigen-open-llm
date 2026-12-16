// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using P11501Experiment;

// What is checked here, in human terms.
//
// This is the section about the checkers and the final validity: plan one hundred and thirty-nine, section
// R117-01; audit one hundred and thirty-eight, findings F03 and F05.
//
// What was wrong, by the code. The mandatory controls were written into the evidence, while
// the outcome was set by a string constant. In the experiment's file
// experiments-v2/RP01-MICRO/P11501/Program.cs before this change there stood:
//   line 658: execution_status = "COMPLETED"
//   line 659: learning_validity = "VALID_FOR_NAMED_UNIT"
//   lines 747-748: the same two constants in the second state file
// The change of the fingerprint of the frozen weights was computed on line 639, on a divergence
// added a warning on line 641, got into a field on line 671, and was not part of the final
// validity at all. The outcome of the hypothesis on line 725 depended on exactly three
// values (the parity of the scores, the parity of the order, the fall in the number of text stemming calls) and
// looked neither at the honest receipt, nor at the rejection of the corrupted one, nor at exceeding
// the degeneracy threshold, nor at the freezing of the weights.
//
// The second: the comparison of the arms went by a common prefix. The loop on line 860 was
// for (i < Math.Min(left.Count, right.Count)), while the number of compared rows on line 910
// was written by the same Math.Min. So a shortened panel did not break the parity and was not even
// visible in the number of rows. The identities of the queries were not compared at all: the rows
// were matched by position, so a permutation and a duplicate passed. The full text
// of the answer (SelectedOutput) was never compared, so the same chosen document with
// another answer passed. The confidence was compared as Math.Abs(a - b) > 1e-12 without
// a check of finiteness, while for "not a number" this comparison is false, that is, "not a number" was silently
// considered a match.
//
// What it became. The outcome is computed by the comparison itself: the finalizer receives a trusted list
// of the mandatory controls from the experiment's passport, not from the answer being checked, and any of
// five circumstances (an absence, an unknown state, a failure, a duplicate, an extra identity
// outside the assignment) separately revokes the validity. The full comparison of the panels requires
// an equal number of rows, an exact sequence of query identities and the full text
// of the answer, and does not consider a common prefix a match.
//
// An important subtlety, named directly. A control is passed when the observation matched
// an expectation SET IN ADVANCE, and not when "all the original logical fields are true".
// The negative control "the corrupted receipt is accepted" has the expectation FALSE: it is passed
// exactly when the example corrupted in advance is correctly rejected. The requirement "everything
// is true" would break precisely this control.
//
// What this change does NOT cure, and I do not claim it. First: the false terminality
// of the launchers (finding F07); the fix is assigned to section R117-02, here it is not
// closed, I did not change the launch shells. Second: the independent expected version of the snapshot from
// finding F03; only its parts about finiteness and exact sets inside
// the full comparison of the panels are closed here; the trusted expected version of the provenance stays with
// the provenance checker. Third: this is not a scientific recomputation of the experiment, I did not rewrite
// the saved raw evidence.
//
// The numbers of the base case are taken from the already saved attempt
// experiments-v2/RP01-MICRO/P11501/results/attempt-0001/metrics.json: the freezing of the weights is
// true, the honest receipt is accepted, the corrupted one is NOT accepted, the parity of the scores and of the order is
// true, the blind accuracy is 0.5 against the constant responder's share of 0.25.
//
// The checks call the CURRENT functions, compiled both into the experiment's host and here: there is not a single
// copy of the rule in the test. There are zero accesses to a model and to training.
//
// About the red run on the former logic. Red in substance, that is, on the former code they
// were bound to fail: "an absent mandatory control revokes the outcome", "an unknown
// state of a mandatory control revokes the outcome" and "a shortened panel is rejected":
// the former outcome was a string constant and did not change in any of these cases, while
// the shortened panel passed by the common prefix. The positive control "an honest
// saved run passes" is green both before and after.
//
// There was no run: the build and the tests are forbidden by the policy in this environment; I did not launch them and
// do not call them green.
public sealed class P11501MandatoryControlFinalizerTests
{
    /// <summary>The experiment's identity from the passport, not from the answer being checked.</summary>
    private const string ExperimentId = "P115-PRIMARY-01";

    /// <summary>The attempt fixed by a path constant in the experiment's host.</summary>
    private const string AttemptId = "attempt-0001";

    /// <summary>The trusted list of mandatory controls in exactly the same composition as in the experiment's host.</summary>
    private static MandatoryControlAssignment Assignment()
        => new(
            ExperimentId,
            AttemptId,
            new[]
            {
                "encoder_stayed_frozen",
                "honest_receipt_accepted",
                "damaged_receipt_accepted",
                "panel_identity_full",
                "scores_identical",
                "ranking_identical",
                "accuracy_above_degeneracy"
            });

    /// <summary>
    /// The observations of an honest saved run. The values are taken from the saved attempt;
    /// the negative control has the expectation false, and an observation of false passes it.
    /// </summary>
    private static List<MandatoryControlObservation> SavedHonestObservations()
        => new()
        {
            new MandatoryControlObservation("encoder_stayed_frozen", true, true, "отпечатки весов до и после"),
            new MandatoryControlObservation("honest_receipt_accepted", true, true, "честная расписка"),
            new MandatoryControlObservation("damaged_receipt_accepted", false, false, "заранее испорченная расписка отклонена"),
            new MandatoryControlObservation("panel_identity_full", true, true, "полная сверка панелей"),
            new MandatoryControlObservation("scores_identical", true, true, "оценки кандидатов"),
            new MandatoryControlObservation("ranking_identical", true, true, "порядок кандидатов"),
            new MandatoryControlObservation("accuracy_above_degeneracy", true, true, "0,5 против 0,25")
        };

    /// <summary>One panel row: one candidate, the named document and the full text of the answer.</summary>
    private static QueryReadout Row(string queryId, string selectedId, string output, double confidence)
        => new(
            queryId,
            "вопрос " + queryId,
            "v1",
            new[] { new ScoredCandidate(selectedId, 0.5, 0.5, 0.5, 0.0, 0.5, 0) },
            selectedId,
            output,
            0.5,
            confidence,
            1,
            1,
            1,
            1.0,
            1);

    /// <summary>An honest panel of two rows, the same in both arms.</summary>
    private static List<QueryReadout> HonestPanel()
        => new()
        {
            Row("r1", "doc-1", "первый полный ответ", 0.75),
            Row("r2", "doc-2", "второй полный ответ", 0.5)
        };

    // POSITIVE CONTROL, green both before and after. An honest saved run passes
    // all seven mandatory controls, and the validity stays as before.
    [Fact]
    public void SavedHonestRunPassesEveryMandatoryControlAndKeepsTheValidVerdict()
    {
        var verdict = MandatoryControlFinalizer.Finalize(Assignment(), SavedHonestObservations());

        Assert.True(verdict.MeasurementValid);
        Assert.Equal(MandatoryControlFinalizer.ValidLearningValidity, verdict.LearningValidity);
        Assert.Empty(verdict.MissingCheckIds);
        Assert.Empty(verdict.UnknownCheckIds);
        Assert.Empty(verdict.FailedCheckIds);
        Assert.Empty(verdict.DuplicateCheckIds);
        Assert.Empty(verdict.UnassignedCheckIds);
    }

    // RED on the former logic. An absent mandatory control must change the outcome:
    // the former constant did not change with any absence.
    [Fact]
    public void MissingMandatoryControlRevokesTheVerdict()
    {
        var observations = SavedHonestObservations();
        observations.RemoveAll(observation => observation.CheckId == "encoder_stayed_frozen");

        var verdict = MandatoryControlFinalizer.Finalize(Assignment(), observations);

        Assert.False(verdict.MeasurementValid);
        Assert.NotEqual(MandatoryControlFinalizer.ValidLearningValidity, verdict.LearningValidity);
        Assert.Equal(MandatoryControlFinalizer.InvalidLearningValidity, verdict.LearningValidity);
        Assert.Contains("encoder_stayed_frozen", verdict.MissingCheckIds);
        Assert.Empty(verdict.UnknownCheckIds);
        Assert.Empty(verdict.FailedCheckIds);
    }

    // RED on the former logic. An unknown state of a mandatory control must
    // change the outcome and must differ from a refusal: the absence of a record is not a success.
    [Fact]
    public void UnknownMandatoryControlStateRevokesTheVerdictAndIsNotCalledAFailure()
    {
        var observations = SavedHonestObservations();
        var index = observations.FindIndex(observation => observation.CheckId == "panel_identity_full");
        observations[index] = observations[index] with { ObservedOutcome = null };

        var verdict = MandatoryControlFinalizer.Finalize(Assignment(), observations);

        Assert.False(verdict.MeasurementValid);
        Assert.Equal(MandatoryControlFinalizer.InvalidLearningValidity, verdict.LearningValidity);
        Assert.Contains("panel_identity_full", verdict.UnknownCheckIds);
        Assert.DoesNotContain("panel_identity_full", verdict.FailedCheckIds);
        Assert.Empty(verdict.MissingCheckIds);
    }

    // RED on the former logic. A shortened panel is rejected, and a common prefix
    // is not considered a match: the former loop by Math.Min let exactly this case through.
    [Fact]
    public void TruncatedPanelIsRejectedAndNoCommonPrefixCountsAsAMatch()
    {
        var left = HonestPanel();
        var right = HonestPanel();
        right.RemoveAt(1);

        var panel = PanelIdentity.Compare(left, right);

        Assert.False(panel.Identical);
        Assert.Equal(2, panel.LeftRows);
        Assert.Equal(1, panel.RightRows);
        Assert.Contains(panel.Reasons, reason => reason.Contains("число строк панели различается"));

        var observations = SavedHonestObservations();
        var index = observations.FindIndex(observation => observation.CheckId == "panel_identity_full");
        observations[index] = observations[index] with { ObservedOutcome = panel.Identical };
        var verdict = MandatoryControlFinalizer.Finalize(Assignment(), observations);

        Assert.False(verdict.MeasurementValid);
        Assert.Contains("panel_identity_full", verdict.FailedCheckIds);
    }

    // The subtlety of the expectation: a correct rejection of a negative control is a success, while
    // the requirement "all the original logical fields are true" would break precisely it.
    [Fact]
    public void CorrectlyRejectedDamagedReceiptIsAPassedControlWhileAcceptingItFails()
    {
        var honest = SavedHonestObservations();
        var negative = honest.Single(observation => observation.CheckId == "damaged_receipt_accepted");
        Assert.False(negative.ExpectedOutcome);
        Assert.False(negative.ObservedOutcome);
        Assert.True(negative.Accepted);

        var wronglyAccepted = SavedHonestObservations();
        var index = wronglyAccepted.FindIndex(observation => observation.CheckId == "damaged_receipt_accepted");
        wronglyAccepted[index] = wronglyAccepted[index] with { ObservedOutcome = true };

        var verdict = MandatoryControlFinalizer.Finalize(Assignment(), wronglyAccepted);

        Assert.False(verdict.MeasurementValid);
        Assert.Contains("damaged_receipt_accepted", verdict.FailedCheckIds);
    }

    // An exact set of identities: a duplicate and an extra identity outside the assignment revoke
    // the validity too, because it is the set that is compared and not only the presence of the needed names.
    [Fact]
    public void DuplicateAndUnassignedCheckIdsBreakTheExactSet()
    {
        var duplicated = SavedHonestObservations();
        duplicated.Add(new MandatoryControlObservation("scores_identical", true, true, "повторная запись того же контроля"));
        var duplicateVerdict = MandatoryControlFinalizer.Finalize(Assignment(), duplicated);
        Assert.False(duplicateVerdict.MeasurementValid);
        Assert.Contains("scores_identical", duplicateVerdict.DuplicateCheckIds);

        var extra = SavedHonestObservations();
        extra.Add(new MandatoryControlObservation("nice_to_have_check", true, true, "контроль, которого в назначении нет"));
        var extraVerdict = MandatoryControlFinalizer.Finalize(Assignment(), extra);
        Assert.False(extraVerdict.MeasurementValid);
        Assert.Contains("nice_to_have_check", extraVerdict.UnassignedCheckIds);
    }

    // The identities of the queries are compared: a permutation and a duplicate inside a panel are rejected,
    // although the number of rows and the composition of documents are the former ones.
    [Fact]
    public void PermutedOrDuplicatedQueryIdIsRejected()
    {
        var left = HonestPanel();
        var permuted = new List<QueryReadout> { left[1], left[0] };
        var permutedVerdict = PanelIdentity.Compare(left, permuted);
        Assert.False(permutedVerdict.Identical);
        Assert.Contains(permutedVerdict.Reasons, reason => reason.Contains("опознание запроса различается"));

        var duplicated = new List<QueryReadout> { left[0], left[0] };
        var duplicatedVerdict = PanelIdentity.Compare(left, duplicated);
        Assert.False(duplicatedVerdict.Identical);
        Assert.Contains(duplicatedVerdict.Reasons, reason => reason.Contains("встречается"));
    }

    // The same chosen document with another full answer text is rejected: the former
    // comparison looked only at the document's identity and did not read the answer itself.
    [Fact]
    public void SameSelectedDocumentWithADifferentFullAnswerIsRejected()
    {
        var left = HonestPanel();
        var right = new List<QueryReadout>
        {
            Row("r1", "doc-1", "первый полный ответ", 0.75),
            Row("r2", "doc-2", "второй полный ответ, подменённый", 0.5)
        };

        var panel = PanelIdentity.Compare(left, right);

        Assert.False(panel.Identical);
        Assert.Contains(panel.Reasons, reason => reason.Contains("полный текст ответа различается"));
    }

    // A confidence of "not a number" and an infinity are no longer considered a match: formerly
    // the comparison by the absolute difference was false for "not a number" and passed silently.
    [Fact]
    public void NonFiniteConfidenceIsNotAMatch()
    {
        var left = new List<QueryReadout> { Row("r1", "doc-1", "ответ", double.NaN) };
        var right = new List<QueryReadout> { Row("r1", "doc-1", "ответ", double.NaN) };

        var notANumber = PanelIdentity.Compare(left, right);
        Assert.False(notANumber.Identical);
        Assert.Contains(notANumber.Reasons, reason => reason.Contains("не является конечным числом"));

        var infinite = PanelIdentity.Compare(
            new List<QueryReadout> { Row("r1", "doc-1", "ответ", double.PositiveInfinity) },
            new List<QueryReadout> { Row("r1", "doc-1", "ответ", double.PositiveInfinity) });
        Assert.False(infinite.Identical);
    }

    // Honest panels match entirely: a positive control of the comparison itself, green both
    // before and after, so that strictness does not turn into a refusal on correct data.
    [Fact]
    public void HonestPanelsAreIdenticalInFull()
    {
        var panel = PanelIdentity.Compare(HonestPanel(), HonestPanel());

        Assert.True(panel.Identical);
        Assert.Empty(panel.Reasons);
        Assert.Equal(2, panel.LeftRows);
        Assert.Equal(2, panel.RightRows);
    }
}
