// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// NEW CODE OF THE EXPERIMENT. This is not a copy of a product file.
//
// A frozen catalogue of exactly two skills assigned by passport
// P32-PRIMARY-01 (line 15 of the card): the skill of checking performs the steps
// [review, implement], the skill of building [implement, review].
//
// The condition of a skill (the field Condition) is the text by which the product score
// of the fitness of a skill (ScoreForKnn) compares the skill with the request. The passport sets
// only the steps of a skill, so the condition is derived EXACTLY from the own steps
// of the skill and is written symmetrically. Not a single row of the panel (neither the eight lessons nor
// the four examination inputs) is rewritten into the condition: otherwise the condition would carry
// the reference and the choice would become a substitution of the answer.

namespace P3201Experiment;

// One skill of the frozen catalogue: the identifier, the condition for the score
// of fitness and the declared steps.
public sealed record P3201Skill(string SkillId, string Condition, string[] Steps);

// The result of a real call of a skill: which steps are actually executed.
public sealed record P3201SkillInvocation(string SkillId, string[] ExecutedSteps);

// The frozen catalogue. The order of the elements is the former order of the catalogue; it
// also resolves a tie in both arms, because the descending ordering in
// .NET is stable and keeps the original order at equal keys.
public static class P3201Catalog
{
    public const string ReviewSkillId = "reviewSkill";
    public const string BuildSkillId = "buildSkill";

    public static readonly P3201Skill ReviewSkill = new(
        ReviewSkillId,
        "review step precedes implement step",
        ["review", "implement"]);

    public static readonly P3201Skill BuildSkill = new(
        BuildSkillId,
        "implement step precedes review step",
        ["implement", "review"]);

    // The former (frozen) order of the catalogue.
    public static readonly P3201Skill[] All = [ReviewSkill, BuildSkill];

    // The loading of a skill by the chosen identifier. This is a separate step of the chain
    // "chosen -> loaded -> steps": it proves that the chosen
    // identifier really resolved into an object of the catalogue.
    public static P3201Skill Load(string skillId)
    {
        foreach (var skill in All)
            if (string.Equals(skill.SkillId, skillId, StringComparison.Ordinal))
                return skill;
        throw new InvalidOperationException($"Навык не найден в замороженном каталоге: {skillId}");
    }

    // A real call of a skill: the steps are really executed in order.
    // This call spends the budget of "actual calls of a skill" (four
    // per arm).
    public static P3201SkillInvocation Invoke(P3201Skill skill)
    {
        var executed = new List<string>(skill.Steps.Length);
        foreach (var step in skill.Steps)
            executed.Add(step + ":done");
        return new P3201SkillInvocation(skill.SkillId, [.. executed]);
    }
}
