// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace SemanticCompiler29;

// RouteClassifier: classify input into one of five canonical domains.
// E18: +15.2% — 95% domain accuracy on C# corpus.
// Uses predicate profile (E17 output) as feature vector, plus keyword fallback.
// Canonical domain names: CODE_Q / BUG / PLAN / ARCH / REFACTOR (DECISIONS-LOCKED D-04).
public sealed class RouteClassifier : BaseService, IRouteClassifier29
{
    // Router memory: the table of accepted lessons. The field is deliberately not readonly:
    // batch admission publishes a new owned table instead of modifying the previous one.
    private List<(int[] Predicates, Domain Domain)> _train = [];
    private readonly int _k;

    // Standard constructor: inject storage and logger without constructing them here.
    public RouteClassifier(ICompilerStorage storage, ICompilerEventLogger logger, int k = 5)
        : base(storage, logger)
    {
        _k = Math.Max(1, k);
    }

    // Keyword sets for each domain — priority order: BUG first, then others.
    private static readonly Dictionary<Domain, string[]> KeywordMap = new()
    {
        [Domain.BUG]     = ["fix","error","exception","null","fail","wrong","broken","why","debug","crash","bug"],
        [Domain.REFACTOR]= ["refactor","clean","improve","simplify","restructur","rename","extract","move"],
        [Domain.PLAN]    = ["flow","phase","plan","step","sequence","orchestrat","workflow","deploy","implement","build","create"],
        [Domain.ARCH]    = ["architect","architecture","topology","design","pattern","structure","best","should","approach","layer","boundary","solid"],
        [Domain.CODE_Q]  = ["what","how","explain","show","find","list","where","which","describe","understand","does","return","use","pattern"],
    };

    // Predicate → domain affinity for E17 predicate-profile routing.
    private static readonly Dictionary<string, Domain> PredicateDomainMap = new()
    {
        ["NULL_CHECK"]  = Domain.BUG,
        ["CATCH_OP"]    = Domain.BUG,
        ["THROW_OP"]    = Domain.BUG,
        ["VALIDATE_OP"] = Domain.CODE_Q,
        ["GET_OP"]      = Domain.CODE_Q,
        ["CREATE_OP"]   = Domain.CODE_Q,
        ["LOOP_OP"]     = Domain.CODE_Q,
        ["FILTER_OP"]   = Domain.REFACTOR,
        ["CONVERT_OP"]  = Domain.REFACTOR,
        ["AGGREGATE_OP"]= Domain.PLAN,
        ["SEND_OP"]     = Domain.PLAN,
        ["AUTH_OP"]     = Domain.ARCH,
    };

    // Classify a token array via predicate profile vote, then keyword fallback.
    public Domain Classify(string[] tokens)
    {
        if (tokens.Length == 0) return Domain.UNKNOWN;

        // Predicate-profile voting: count domain votes from each token.
        var votes = tokens
            .Where(t => PredicateDomainMap.ContainsKey(t))
            .GroupBy(t => PredicateDomainMap[t])
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();

        if (votes != null) return votes.Key;

        // Fallback: keyword matching on the joined token string.
        return ClassifyByKeywords(string.Join(" ", tokens));
    }

    // Train the canonical E18 KNN route classifier on predicate profiles.
    // Lesson-batch admission works as follows: first validate the entire batch and
    // transfer owned copies into a private table; only after
    // complete success is accepted memory replaced in one operation. Training
    // remains a full REPLACEMENT of the lesson set, not an append operation.
    // The refusal form is unchanged, an exception: the method signature stays the same.
    public void Train(IReadOnlyList<(int[] Predicates, Domain Domain)> examples)
    {
        // A missing batch is not training: refusal occurs before any memory change.
        ArgumentNullException.ThrowIfNull(examples);

        // Build a new private table separately so accepted memory survives any refusal.
        var ownedRows = new List<(int[] Predicates, Domain Domain)>(examples.Count);

        // Transfer each batch lesson into the table through element-wise copying, not the caller's reference.
        foreach (var example in examples)
        {
            // A lesson without a predicate array teaches nothing and is rejected before memory replacement.
            if (example.Predicates is null)
                throw new ArgumentException(
                    "Урок партии пришёл без массива признаков: обучение отклонено, принятая память сохранена.",
                    nameof(examples));

            // Allocate an owned predicate array with exactly the length supplied by the caller.
            var ownedPredicates = new int[example.Predicates.Length];

            // Copy predicate values into the owned array: the caller's reference does not enter memory.
            Array.Copy(example.Predicates, ownedPredicates, ownedPredicates.Length);

            // Add a lesson whose predicate array belongs to the router to the memory table.
            ownedRows.Add((ownedPredicates, example.Domain));
        }

        // A batch without a single read lesson would leave the router untrained,
        // silently erasing everything learned: reject such admission.
        if (ownedRows.Count == 0)
            throw new ArgumentException(
                "Партия уроков пуста: обучение отклонено, принятая память сохранена.",
                nameof(examples));

        // Publish the assembled table as a whole, making it the router memory in one operation.
        _train = ownedRows;
    }

    // Classify a predicate profile through the trained KNN model.
    //
    // FIX-RF05, the first small change for row five of the targeted repair queue
    // (plan file "108. Адресный план ремонта после проверки переносов" — "108. Targeted repair plan after transfer verification",
    // November 1, 2026). Previously, exactly one check existed here, for untrained state,
    // and a query without predicates went directly into neighbor search. There, the distance measure
    // gives an empty query EXACTLY ONE to every lesson: intersection is empty,
    // and union equals lesson size. All distances are equal and sorting
    // is stable, so selection took the first stored memory rows, and voting
    // returned the FIRST stored lesson's label as SUCCESS, without
    // any indication that the decision had no basis. A missing
    // array instead threw during set construction, violating
    // the project's first rule: business logic returns refusal rather than throwing.
    //
    // FIX-RF05, continuation of November 1, 2026: return the same refusal for zero
    // similarity, when no learned lesson shares any
    // predicate with the query. This is the SECOND, production-reachable half of the same defect:
    // the consumer rejects empty and missing profiles through its own
    // nonempty-profile guard, but a query with unknown predicates passes that guard and
    // previously received the first stored lesson's domain as confident success. Unlike
    // the first half, this change DOES ALTER the product answer: on refusal,
    // the consumer falls back to the declared deterministic chain.
    //
    // The three checks are deliberately ordered and must not be rearranged for appearance:
    // check untrained state FIRST, as before, then empty and
    // missing input, and only then zero similarity. Reordering would make
    // an untrained router with an empty query return a new code
    // instead of the previous "not trained," silently changing an already accepted
    // answer where that was not requested. Zero similarity also comes last
    // because only that check requires computing distances and incurring their cost.
    public OperationResult<Domain> Classify(int[] predicates)
    {
        // Without memory, there is nothing to decide with; preserve the previous refusal code verbatim.
        if (_train.Count == 0)
            return OperationResult<Domain>.Fail("Classifier not trained", "NOT_TRAINED");

        // A query without predicates, a missing array or a zero-length array,
        // carries no domain evidence, so return refusal BEFORE neighbor
        // search: before the sole place where equal distances became
        // the first lesson's label.
        if (predicates is null || predicates.Length == 0)
            return OperationResult<Domain>.Fail(
                "Профиль признаков пуст: свидетельства для решения о теме нет.",
                "NO_EVIDENCE_FOR_DECISION");

        // Compute distances to all lessons ONCE, then reuse them both
        // for zero-similarity checking and neighbor selection. Row order
        // matches memory order, so subsequent sorting by
        // distance remains stable and neighbor selection differs by no
        // lesson from the previous code.
        var scored = _train
            .Select(lesson => (Lesson: lesson, Distance: JaccardDist(predicates, lesson.Predicates)))
            .ToList();

        // Zero similarity: the BEST, meaning smallest, distance is one,
        // so no learned lesson shares any
        // predicate with the query. Previously, such a query received the first stored lesson's domain as
        // success because all distances were one and selection depended on
        // memory order rather than proximity. Compare the minimum
        // distance, not the first: if the first matching lesson were somewhere in
        // the middle of memory, refusal would otherwise occur incorrectly.
        //
        // One is not a tuned threshold here, but the definition: dissimilarity
        // is one exactly when predicate intersection is empty, and it never
        // exceeds one. Thus "at least one" means
        // "no shared predicate at all" and introduces no proximity threshold;
        // a general proximity threshold is separate, unmeasured work.
        if (scored.Min(row => row.Distance) >= 1.0)
            return OperationResult<Domain>.Fail(
                "Ни один выученный урок не разделяет с запросом ни одного признака: свидетельства для решения о теме нет.",
                "NO_EVIDENCE_FOR_DECISION");

        // Neighbor selection and voting repeat the previous code verbatim;
        // only the source of the already computed distance has changed.
        var best = scored
            .OrderBy(row => row.Distance)
            .Take(_k)
            .GroupBy(row => row.Lesson.Domain)
            .OrderByDescending(g => g.Count())
            .First();

        return OperationResult<Domain>.Ok(best.Key);
    }

    // Keyword-matching fallback — also used directly from SemanticCompilerPipeline.
    public static Domain ClassifyByKeywords(string text)
    {
        // Priority order: BUG before REFACTOR before PLAN before ARCH before CODE_Q.
        foreach (var domain in new[] { Domain.BUG, Domain.REFACTOR, Domain.PLAN, Domain.ARCH })
            if (MatchedKeywords(text, domain).Length > 0)
                return domain;
        return Domain.CODE_Q;
    }

    public static string[] MatchedKeywords(string text, Domain domain)
    {
        if (!KeywordMap.TryGetValue(domain, out var keywords))
            return [];

        var lower = text.ToLowerInvariant();
        return keywords
            .Where(keyword => lower.Contains(keyword, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(keyword => keyword, StringComparer.Ordinal)
            .ToArray();
    }

    public static string[] KeywordsFor(Domain domain)
        => KeywordMap.TryGetValue(domain, out var keywords) ? keywords.ToArray() : [];

    // Dissimilarity of two predicate sets: zero means an exact match,
    // one means no shared predicates.
    //
    // FIX-RF05, two adjacent cases of the same change. First: a missing array
    // previously threw here during set construction, even though the call
    // came from the normal read path rather than a programming error. Now
    // a missing array is read as a set without predicates, and the caller
    // receives refusal rather than an exception. Second: two sets without predicates
    // previously received distance ZERO, meaning a perfect match. This is
    // the exact opposite of their meaning, because they share not one predicate but
    // none. Such a pair now receives one, like any pair without
    // intersection.
    private static double JaccardDist(int[] a, int[] b)
    {
        // A missing predicate array is a set without predicates, not a call error.
        var sa = a is null ? new HashSet<int>() : new HashSet<int>(a);

        // The same rule applies to the other side: a lesson without a predicate array does not throw.
        var sb = b is null ? new HashSet<int>() : new HashSet<int>(b);

        // How many query predicates actually occur in the lesson.
        int inter = sa.Count(x => sb.Contains(x));

        // How many distinct predicates the two sets contain together.
        int union = sa.Count + sb.Count - inter;

        // An empty union means there are no shared predicates, not
        // that the sets match: hence one, where previously there was zero. After
        // the early refusal above, this case is unreachable from the trained overload,
        // so the change removes a trap rather than changing a reachable answer.
        return union == 0 ? 1.0 : 1.0 - (double)inter / union;
    }
}
