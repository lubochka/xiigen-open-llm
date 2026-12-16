// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using AgentInfrastructure.Logical;

namespace DesignConversionDomain;

public sealed class DesignConversionDomainMarker;

// The relative rectangle of one scene element: what the critic judges.
//
// Why it is named as a separate record. The layout critic gave a verdict with NO
// geometry at its input at all: its input contract had only the quality check results and references to
// the evidence. An experiment measured the consequence directly: with a substituted input the critic gave one and the same
// answer on all four scenes (exactly the degeneracy threshold), while with the actual relative
// rectangles it told them apart. That is, what decided was not the critic but the presence or absence of a bridge between
// the scene and it.
//
// Why the coordinates are RELATIVE. Relative fractions do not depend on the canvas size, so one
// and the same analysis is good for different output sizes, and the comparison does not break because of scale.
public sealed record DesignConversionRelativeGeometry(
    string ElementId,        // The identity of the scene element to which the rectangle belongs.
    double RelativeLeft,     // The left edge as a fraction of the canvas width.
    double RelativeTop,      // The top edge as a fraction of the canvas height.
    double RelativeWidth,    // The width as a fraction of the canvas width.
    double RelativeHeight,   // The height as a fraction of the canvas height.
    // Element is the same element in the PIXELS of the actual candidate, with the role (button or overlay),
    // the layer and the reference to the viewport. The canvas fractions stay a record for the evidence, while the memory
    // of the critic computes in pixels: a shift of 10 in a canvas 1000 wide turns into the fraction 0.01 and
    // gives another feature text, that is, the fractions alone are not fit for the memory.
    //
    // The argument is optional and stands LAST with the value "null", so every former call
    // with five arguments compiles as before, and a historical packet without geometry gives exactly
    // the former answer.
    DesignConversionSceneElementGeometry? Element = null);

public sealed record DesignConversionCriticUnitInput(
    SubmittedDesignConversionRequest Request,
    IReadOnlyList<RenderQaResultRecord> QaResults,
    IReadOnlyList<DesignConversionQaComparisonArtifact> ComparisonArtifacts,
    IReadOnlyList<string> AiTeacherEvidenceRefs,
    IReadOnlyDictionary<string, string> DeterministicEvidenceRefs,
    // SceneGeometry: the geometry of the scene that the critic judges.
    //
    // The argument is optional and stands last with the value "null", so the only
    // current construction of the input works without edits, and historical packets without geometry
    // stay byte for byte as before: access to the geometry does not become mandatory for them.
    IReadOnlyList<DesignConversionRelativeGeometry>? SceneGeometry = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    internal DesignConversionDpoPolicyRuntimePair? DpoPolicyRuntimePair
    {
        get;
        init;
    }
}

public sealed record DesignConversionCriticUnitOutput(
    string OutputId,
    VisualVerdict Verdict,
    IReadOnlyList<string> QaEvidenceRefs,
    IReadOnlyList<string> AiTeacherEvidenceRefs,
    bool DeterministicLogicClaimedAsLearning);

public sealed record DesignConversionImproverUnitInput(
    SubmittedDesignConversionRequest Request,
    VisualVerdict CriticVerdict,
    DesignConversionImprovementCandidate Candidate,
    IReadOnlyList<string> QaEvidenceRefs,
    IReadOnlyList<string> AiTeacherEvidenceRefs);

public sealed record DesignConversionImproverUnitOutput(
    string OutputId,
    DesignConversionImprovementCandidate Candidate,
    DesignConversionImprovementOutput Output,
    IReadOnlyList<string> QaEvidenceRefs,
    IReadOnlyList<string> AiTeacherEvidenceRefs,
    bool DeterministicLogicClaimedAsLearning);

public interface IDesignConversionCriticUnit
    : ILogicalUnit<DesignConversionCriticUnitInput, DesignConversionCriticUnitOutput>
{
}

public interface IDesignConversionImproverUnit
    : ILogicalUnit<DesignConversionImproverUnitInput, DesignConversionImproverUnitOutput>
{
}
