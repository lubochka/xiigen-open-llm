// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using AgentInfrastructure.Logical;
using DesignConversionDomain;

// Acceptance cases of the transfer based on experiment one hundred and twenty-three: the path by which the geometry of a scene
// reaches the visual critic of a layout.
//
// What the experiment measured. The critic gave a verdict WITHOUT having the geometry at its input at all: with a substituted
// input it answered one and the same thing on all four scenes (exactly the degeneracy threshold), while with
// the actual relative rectangles it distinguished them. This means that what was missing was not the critic's
// intelligence but the bridge between the scene and the critic.
//
// What these cases do NOT assert. The critic has not become trained and is not called so here in
// any form: by measurement it is an honest untrained scaffold, and the change adds only the input
// path plus honest warnings. The trained memory still does not consume the geometry:
// this needs a separate experiment on independent families of geometry, which does not exist yet.
//
// Which cases are red on the former logic and which ones are guards:
//   red: "the geometry is visible in the evidence", "an unfit row is named", "an empty list
//            is named empty", "a scaffold is named a scaffold when the geometry is seen", "the flow
//            carries the geometry to the critic": on the former code all of them could not even be expressed,
//            because the geometry field did not exist;
//   guards (green both before and after): "without geometry the composition of the answer is the former one" and "the geometry does not
//            move the score and the decision": they guard the measured numbers of past packets.
public sealed class VisualCriticSeesSceneGeometryTests
{
    // Case 1 (a reproduction of the former rule as a function of the input and not a copy of the new code).
    //
    // The former composition of the evidence depended on the set of references of the quality check: this
    // is proven by a second input: another set gives another answer. And it did NOT depend on
    // the geometry: with respect to the geometry the former behaviour was constant, and this is precisely the defect and not
    // an invented input.
    [Fact]
    public void PriorRule_DependsOnQaRefsAndIsConstantWithRespectToGeometry()
    {
        var geometry = new[] { Row("header", 0.0, 0.0, 1.0, 0.1) };

        // The dependence on the first argument: two different inputs, two different answers.
        var firstInput = DesignConversionRuntimeScaffoldCriticUnit.PriorEvidenceRefsWithoutGeometry(
            ["render-qa-result:a"],
            geometry);
        var secondInput = DesignConversionRuntimeScaffoldCriticUnit.PriorEvidenceRefsWithoutGeometry(
            ["render-qa-result:b"],
            geometry);
        Assert.Equal(["render-qa-result:a"], firstInput);
        Assert.Equal(["render-qa-result:b"], secondInput);
        Assert.NotEqual(firstInput, secondInput);

        // Constancy with respect to the geometry: whatever is passed, the answer is one and the same.
        var withGeometry = DesignConversionRuntimeScaffoldCriticUnit.PriorEvidenceRefsWithoutGeometry(
            ["render-qa-result:a"],
            geometry);
        var withoutGeometry = DesignConversionRuntimeScaffoldCriticUnit.PriorEvidenceRefsWithoutGeometry(
            ["render-qa-result:a"],
            null);
        var withOtherGeometry = DesignConversionRuntimeScaffoldCriticUnit.PriorEvidenceRefsWithoutGeometry(
            ["render-qa-result:a"],
            [Row("footer", 0.0, 0.9, 1.0, 0.1)]);
        Assert.Equal(withGeometry, withoutGeometry);
        Assert.Equal(withGeometry, withOtherGeometry);
        Assert.DoesNotContain(withGeometry, reference => reference.StartsWith("scene-geometry", StringComparison.Ordinal));
    }

    // Case 2 (red on the former logic). The geometry passed is VISIBLE in the evidence
    // of the verdict and in the evidence of the unit, while the former rule on the same input would not return it.
    [Fact]
    public async Task SuppliedGeometry_IsVisibleInVerdictEvidenceWherePriorRuleReturnedNone()
    {
        var geometry = new[]
        {
            Row("header", 0.0, 0.0, 1.0, 0.125),
            Row("card", 0.0625, 0.25, 0.5, 0.3333333)
        };

        var result = await RunCriticAsync(geometry);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        var verdictRefs = result.Value!.Output.Verdict.EvidenceRefs;
        Assert.Contains("scene-geometry:header=0,0,1,0.125", verdictRefs);
        Assert.Contains("scene-geometry:card=0.0625,0.25,0.5,0.333333", verdictRefs);
        Assert.Contains(
            DesignConversionRuntimeScaffoldCriticUnit.SceneGeometrySuppliedEvidence,
            verdictRefs);
        Assert.Contains(
            $"{DesignConversionRuntimeScaffoldCriticUnit.SceneGeometryRowCountEvidencePrefix}2/2",
            verdictRefs);
        Assert.Contains(
            DesignConversionRuntimeScaffoldCriticUnit.SceneGeometrySuppliedEvidence,
            result.Value.EvidenceIds);

        // The same difference, visible on the go: on the same input the former rule does not give the geometry.
        var priorRefs = DesignConversionRuntimeScaffoldCriticUnit.PriorEvidenceRefsWithoutGeometry(
            result.Value.Output.QaEvidenceRefs,
            geometry);
        Assert.DoesNotContain(priorRefs, reference => reference.StartsWith("scene-geometry", StringComparison.Ordinal));
        Assert.Contains(verdictRefs, reference => reference.StartsWith("scene-geometry:", StringComparison.Ordinal));
    }

    // Case 3 (a guard). Without geometry the composition of the answer is exactly the former one: not one reference
    // to the geometry, the warnings are exactly the two that were there. This way the historical packets and
    // the measured numbers of the experiment stay untouched.
    [Fact]
    public async Task AbsentGeometry_LeavesEvidenceAndWarningsExactlyAsBefore()
    {
        var result = await RunCriticAsync(null);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(
            [
                "RUNTIME_SCAFFOLD_NOT_LEARNED_CRITIC",
                DesignConversionRuntimeScaffoldCriticUnit.InputEvidenceOnlyWarning
            ],
            result.Value!.Warnings);
        Assert.DoesNotContain(
            result.Value.EvidenceIds,
            reference => reference.StartsWith("scene-geometry", StringComparison.Ordinal) ||
                         reference.Contains("SCENE_GEOMETRY", StringComparison.Ordinal));
        Assert.DoesNotContain(
            result.Value.Output.Verdict.EvidenceRefs,
            reference => reference.StartsWith("scene-geometry", StringComparison.Ordinal) ||
                         reference.Contains("SCENE_GEOMETRY", StringComparison.Ordinal));
    }

    // Case 4 (red on the former logic). An unfit row is NAMED with the reason and the place and not
    // condemned silently: an empty identity, a not-a-number and a side without an area are named separately, and
    // the fit rows still stay visible.
    [Fact]
    public async Task UnusableGeometryRows_AreNamedWithReasonInsteadOfSilentJudgement()
    {
        var geometry = new[]
        {
            Row("good", 0.1, 0.1, 0.2, 0.2),
            Row("   ", 0.0, 0.0, 0.5, 0.5),
            Row("broken-number", double.NaN, 0.0, 0.5, 0.5),
            Row("flat", 0.0, 0.0, 0.5, 0.0)
        };

        var result = await RunCriticAsync(geometry);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        var verdictRefs = result.Value!.Output.Verdict.EvidenceRefs;
        Assert.Contains("scene-geometry:good=0.1,0.1,0.2,0.2", verdictRefs);
        Assert.Contains("scene-geometry-unusable:1:empty-element-id", verdictRefs);
        Assert.Contains("scene-geometry-unusable:2:non-finite-number", verdictRefs);
        Assert.Contains("scene-geometry-unusable:3:non-positive-size", verdictRefs);
        Assert.Contains(
            $"{DesignConversionRuntimeScaffoldCriticUnit.SceneGeometryRowCountEvidencePrefix}1/4",
            verdictRefs);
        Assert.Contains(
            DesignConversionRuntimeScaffoldCriticUnit.SceneGeometryUnusableRowWarning,
            result.Value.Warnings);
        Assert.DoesNotContain(
            DesignConversionRuntimeScaffoldCriticUnit.SceneGeometryNoUsableRowWarning,
            result.Value.Warnings);
    }

    // Case 5 (red on the former logic). The geometry is visible, and exactly for this reason it is said directly
    // that the critic has remained an untrained scaffold: the scaffold warning has not gone anywhere,
    // an honest "sees but is not trained" has been added, and the claim of being trained is still false.
    [Fact]
    public async Task SeenGeometry_DoesNotTurnTheScaffoldIntoATrainedCritic()
    {
        var result = await RunCriticAsync([Row("header", 0.0, 0.0, 1.0, 0.125)]);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(
            [
                "RUNTIME_SCAFFOLD_NOT_LEARNED_CRITIC",
                DesignConversionRuntimeScaffoldCriticUnit.InputEvidenceOnlyWarning,
                DesignConversionRuntimeScaffoldCriticUnit.SceneGeometrySeenButStillScaffoldWarning
            ],
            result.Value!.Warnings);
        Assert.False(result.Value.Output.DeterministicLogicClaimedAsLearning);
        Assert.Contains("DESIGN_CONVERSION_CRITIC_RUNTIME_SCAFFOLD", result.Value.EvidenceIds);
        Assert.Contains("DETERMINISTIC_LOGIC_CLAIMED_AS_LEARNING_FALSE", result.Value.EvidenceIds);
        Assert.Equal(
            DesignConversionRuntimeScaffoldCriticUnit.Role,
            result.Value.UnitRole);
    }

    // Case 6 (a guard). The geometry moves NEITHER the score NOR the decision "passed or did not
    // pass" NOR the list of defects: they are still given only by the summary of the results of the quality
    // check. This is what protects the measured numbers from an edit after the fact.
    [Fact]
    public async Task Geometry_DoesNotMoveScoreOrPassedOrDefects()
    {
        var withoutGeometry = await RunCriticAsync(null);
        var withGeometry = await RunCriticAsync(
        [
            Row("header", 0.0, 0.0, 1.0, 0.125),
            Row("broken", double.PositiveInfinity, 0.0, 0.5, 0.5)
        ]);

        Assert.True(withoutGeometry.IsSuccess, withoutGeometry.ErrorMessage);
        Assert.True(withGeometry.IsSuccess, withGeometry.ErrorMessage);
        Assert.Equal(withoutGeometry.Value!.Output.Verdict.Score, withGeometry.Value!.Output.Verdict.Score);
        Assert.Equal(withoutGeometry.Value.Output.Verdict.Passed, withGeometry.Value.Output.Verdict.Passed);
        Assert.Equal(withoutGeometry.Value.Confidence, withGeometry.Value.Confidence);
        Assert.Equal(
            withoutGeometry.Value.Output.Verdict.Defects.Select(defect => defect.DefectId),
            withGeometry.Value.Output.Verdict.Defects.Select(defect => defect.DefectId));
    }

    // Case 7 (red on the former logic). An empty list that is passed is NOT presented as a geometry
    // that was seen: it is named empty by a separate mark and a separate warning, and there is no mark
    // "the geometry arrived".
    [Fact]
    public async Task EmptyGeometryList_IsNamedEmptyAndNotCountedAsSeenGeometry()
    {
        var result = await RunCriticAsync([]);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Contains(
            DesignConversionRuntimeScaffoldCriticUnit.SceneGeometrySuppliedWithoutRowsEvidence,
            result.Value!.Output.Verdict.EvidenceRefs);
        Assert.DoesNotContain(
            DesignConversionRuntimeScaffoldCriticUnit.SceneGeometrySuppliedEvidence,
            result.Value.Output.Verdict.EvidenceRefs);
        Assert.Contains(
            DesignConversionRuntimeScaffoldCriticUnit.SceneGeometrySuppliedWithoutRowsWarning,
            result.Value.Warnings);
        Assert.DoesNotContain(
            DesignConversionRuntimeScaffoldCriticUnit.SceneGeometrySeenButStillScaffoldWarning,
            result.Value.Warnings);
    }

    // Case 8 (red on the former logic). The whole path: the geometry passed into the input
    // of the flow reaches the critic through the real production path and not only through
    // a direct call of the unit in the test.
    [Fact]
    public async Task RoutingFlow_CarriesSceneGeometryThroughToTheCritic()
    {
        var flow = new DesignConversionRoutingFlow();
        var flowInput = new DesignConversionRuntimeFlowInput(
            Request: CreateRequest(),
            QaResults: [CreateQaResult()],
            ComparisonArtifacts: [],
            AiTeacherEvidenceRefs: [],
            DeterministicEvidenceRefs: new Dictionary<string, string> { ["fixture"] = "scene-geometry" },
            SceneGeometry: [Row("hero", 0.25, 0.5, 0.5, 0.25)]);

        var result = await flow.RunAsync(
            flowInput,
            runId: "run-scene-geometry",
            flags: new LogicalExecutionFlags(),
            metadata: new Dictionary<string, object>());

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Contains(
            "scene-geometry:hero=0.25,0.5,0.5,0.25",
            result.Value!.CriticOutput.Verdict.EvidenceRefs);
        Assert.Contains(
            DesignConversionRuntimeScaffoldCriticUnit.SceneGeometrySuppliedEvidence,
            result.Value.CriticOutput.Verdict.EvidenceRefs);
        Assert.False(result.Value.CriticOutput.DeterministicLogicClaimedAsLearning);
    }

    private static DesignConversionRelativeGeometry Row(
        string elementId,
        double left,
        double top,
        double width,
        double height)
        => new(elementId, left, top, width, height);

    private static async Task<AgentInfrastructure.OperationResult<LogicalUnitResult<DesignConversionCriticUnitOutput>>> RunCriticAsync(
        IReadOnlyList<DesignConversionRelativeGeometry>? sceneGeometry)
    {
        var unit = new DesignConversionRuntimeScaffoldCriticUnit();
        var input = new DesignConversionCriticUnitInput(
            Request: CreateRequest(),
            QaResults: [CreateQaResult()],
            ComparisonArtifacts: [],
            AiTeacherEvidenceRefs: [],
            DeterministicEvidenceRefs: new Dictionary<string, string> { ["fixture"] = "scene-geometry" },
            SceneGeometry: sceneGeometry);

        return await unit.ExecuteAsync(new LogicalUnitRequest<DesignConversionCriticUnitInput>(
            RunId: "run-scene-geometry",
            UnitId: DesignConversionRuntimeScaffoldCriticUnit.UnitId,
            UnitRole: DesignConversionRuntimeScaffoldCriticUnit.Role,
            DomainTag: DesignConversionRuntimeScaffoldCriticUnit.DomainTag,
            Input: input,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>()));
    }

    private static RenderQaResultRecord CreateQaResult()
    {
        var expected = CreateImage("expected", 1440, 900);
        var actual = CreateImage("actual", 1440, 900);
        return new RenderQaResultRecord(
            ResultId: "qa-result-geometry-001",
            RequestId: "design-request-geometry-001",
            Expected: expected,
            Actual: actual,
            Verdict: new VisualVerdict(
                VerdictId: "qa-verdict-geometry",
                Score: 0.73,
                Defects:
                [
                    new VisualDefect(
                        DefectId: "qa-verdict-geometry:spacing",
                        Category: "spacing",
                        Severity: "major",
                        Description: "Spacing evidence supplied by render QA input.",
                        X: 24,
                        Y: 40,
                        Width: 120,
                        Height: 32,
                        EvidenceImageIds: ["expected", "actual"])
                ],
                EvidenceRefs: ["verdict-evidence:qa-verdict-geometry"],
                Passed: false),
            Metrics: new Dictionary<string, double> { ["visual_distance"] = 0.21 },
            Warnings: []);
    }

    private static RenderQaImageRecord CreateImage(string id, int width, int height)
        => new(
            ImageId: id,
            Label: id,
            Resolution: new RenderQaResolution($"res-{width}x{height}", width, height, 1.0),
            Uri: $"artifact://{id}.png",
            Sha256: $"sha256:{id}",
            Metadata: new Dictionary<string, string>());

    private static SubmittedDesignConversionRequest CreateRequest()
        => new(
            RequestId: "design-request-geometry-001",
            SourceKind: DesignConversionSourceKind.Figma,
            Html: "<main class=\"card\">Hello</main>",
            Css: ".card{display:grid;}",
            DesignTreePayload: new DesignTreePayload(
                PayloadId: "tree-current",
                Format: "figma-json",
                Content: "{\"type\":\"FRAME\"}",
                Sha256: "sha256:tree-current",
                Metadata: new Dictionary<string, string>()),
            OriginalTreePayload: new DesignTreePayload(
                PayloadId: "tree-original",
                Format: "original-json",
                Content: "{\"type\":\"FRAME\"}",
                Sha256: "sha256:tree-original",
                Metadata: new Dictionary<string, string>()),
            Screenshots: [new DesignRenderArtifact("shot-001", "screenshot", 1440, 900, "artifact://shot.png", "sha256:shot", new Dictionary<string, string>())],
            DesignRenders: [new DesignRenderArtifact("render-001", "design-render", 1440, 900, "artifact://render.png", "sha256:render", new Dictionary<string, string>())],
            Budget: new DesignConversionBudgetMetadata(
                UserId: "user-redacted",
                Tier: "pro",
                MaxImprovementCandidates: 3,
                MaxRenderQaRuns: 4,
                BudgetUsd: 1.50m,
                Metadata: new Dictionary<string, string>()),
            Provenance: new Dictionary<string, string> { ["source"] = "scene-geometry-acceptance" });
}
