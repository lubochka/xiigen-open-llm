// Experiment KNN-DOMAIN-PRINCIPLES-01. The contract of the array of domain functions and the
// functions of §4 of the card themselves. A function does NOT write the answer: it only changes the score of an
// already learned candidate. With an empty memory there is no answer at all; this is the named
// check KDP-ANSWER-FROM-MEMORY.
namespace Kdp01Probe;

using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// The passport of a function: what it is, which profile it serves and with what weight it enters.
public sealed record PrincipleDescriptor(string Id, string Version, string Profile, string Scope, double Weight);

// The query in the form in which a function sees it: the instruction and the prefix are separated,
// the expected answer and the service markup do not get in here.
public sealed record QueryContext(string Profile, string Instruction, string Prefix, string FullText);

// A candidate from the trained memory: its input text and its saved answer.
public sealed record LearnedCandidate(string ExampleId, string Text, string Output, string Instruction, string Prefix);

// The outcome of a function. Inapplicability is Applicable=false and zero, not a success of the check.
public sealed record PrincipleScore(bool Applicable, double Value, string Reason);

// The state that a function may read but not change: the statistics collected
// only over the TRAIN of this profile.
public sealed class ReadOnlyPrincipleState
{
    private readonly Dictionary<string, Dictionary<string, int>> _suffixCounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _suffixTotals = new(StringComparer.Ordinal);

    public ReadOnlyPrincipleState(IReadOnlyList<LearnedCandidate> trainRows)
    {
        // The frequencies are built ONLY over the training rows: the exam does not add to them.
        var labels = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in trainRows)
        {
            labels.Add(row.Output);
            var words = PrincipleText.Words(row.Prefix);
            for (var length = 1; length <= 3 && length <= words.Count; length++)
            {
                var suffix = string.Join(' ', words.Skip(words.Count - length));
                if (!_suffixCounts.TryGetValue(suffix, out var byOutput))
                {
                    byOutput = new Dictionary<string, int>(StringComparer.Ordinal);
                    _suffixCounts[suffix] = byOutput;
                }

                byOutput[row.Output] = byOutput.TryGetValue(row.Output, out var count) ? count + 1 : 1;
                _suffixTotals[suffix] = _suffixTotals.TryGetValue(suffix, out var total) ? total + 1 : 1;
            }
        }

        DistinctLabelCount = Math.Max(1, labels.Count);
    }

    // The V of the smoothing formula: the number of distinct answers in the TRAIN of this profile.
    public int DistinctLabelCount { get; }

    // The longest observed suffix of the query, no longer than three words.
    public string? LongestObservedSuffix(string prefix)
    {
        var words = PrincipleText.Words(prefix);
        for (var length = Math.Min(3, words.Count); length >= 1; length--)
        {
            var suffix = string.Join(' ', words.Skip(words.Count - length));
            if (_suffixTotals.ContainsKey(suffix))
                return suffix;
        }

        return null;
    }

    public int SuffixTotal(string suffix) => _suffixTotals.TryGetValue(suffix, out var total) ? total : 0;

    public int SuffixOutputCount(string suffix, string output)
        => _suffixCounts.TryGetValue(suffix, out var byOutput) && byOutput.TryGetValue(output, out var count)
            ? count
            : 0;
}

// The function itself: it sees the query, the candidate and the assigned state, and nothing else.
public interface IKnnPrinciple
{
    PrincipleDescriptor Descriptor { get; }

    PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState);
}

// The common work with text: words by Unicode letters, NFC normalisation, the case
// is folded only for the search; the output strings stay the original ones.
public static class PrincipleText
{
    public static IReadOnlyList<string> Words(string text)
    {
        var normalized = (text ?? string.Empty).Normalize(NormalizationForm.FormC);
        var words = new List<string>();
        var current = new StringBuilder();
        foreach (var symbol in normalized)
        {
            // A letter or a connecting mark continues a word; everything else closes it.
            if (char.IsLetter(symbol) || CharUnicodeInfo.GetUnicodeCategory(symbol) == UnicodeCategory.NonSpacingMark)
            {
                current.Append(symbol);
                continue;
            }

            if (current.Length > 0)
            {
                words.Add(current.ToString().ToLowerInvariant());
                current.Clear();
            }
        }

        if (current.Length > 0)
            words.Add(current.ToString().ToLowerInvariant());

        return words;
    }

    // The sentence in which the cursor stands: everything after the last . ? or !
    public static string CursorSentence(string prefix)
    {
        var text = prefix ?? string.Empty;
        var cut = -1;
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] is '.' or '?' or '!')
                cut = index;
        }

        return cut < 0 ? text : text[(cut + 1)..];
    }

    // The ratio of the longest common subsequence to the length of the longer side.
    public static double OrderedSimilarity(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        if (left.Count == 0 || right.Count == 0)
            return 0.0;

        var table = new int[left.Count + 1, right.Count + 1];
        for (var i = 1; i <= left.Count; i++)
        {
            for (var j = 1; j <= right.Count; j++)
            {
                table[i, j] = string.Equals(left[i - 1], right[j - 1], StringComparison.Ordinal)
                    ? table[i - 1, j - 1] + 1
                    : Math.Max(table[i - 1, j], table[i, j - 1]);
            }
        }

        return table[left.Count, right.Count] / (double)Math.Max(left.Count, right.Count);
    }
}

// ---------------------------------------------------------------------------
// CS: the features are taken only from the prefix before the cursor. The right answer does not get
// into the parsing; this is the named check KDP-CAUSAL-PREFIX.
// ---------------------------------------------------------------------------

// Parses the prefix once and returns both groups of features.
internal sealed record CsharpCursorFeatures(IReadOnlyList<string> AncestorPath, IReadOnlyList<string> PrecedingTokens, IReadOnlyList<string> SiblingStatements)
{
    private const string Marker = "__KDP_CURSOR__";

    public static CsharpCursorFeatures Extract(string codePrefix)
    {
        var cursor = (codePrefix ?? string.Empty).Length;
        // The marker is an ordinary call; the right continuation is not appended and
        // the brackets are not closed by hand.
        var source = codePrefix + "\n" + Marker + "();";
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();

        var markerToken = root.DescendantTokens()
            .FirstOrDefault(token => token.IsKind(SyntaxKind.IdentifierToken) && token.ValueText == Marker);
        if (markerToken == default)
            return new CsharpCursorFeatures([], [], []);

        var markerNode = markerToken.Parent;
        var ancestors = new List<string>();
        for (var node = markerNode; node is not null && ancestors.Count < 3; node = node.Parent)
        {
            // Nodes created by the marker itself and nodes without real tokens
            // of the prefix are not features.
            if (node is IdentifierNameSyntax or InvocationExpressionSyntax or ExpressionStatementSyntax)
                continue;
            if (node.SpanStart >= cursor)
                continue;

            ancestors.Add(node.Kind().ToString());
        }

        var precedingTokens = root.DescendantTokens()
            .Where(token => token.Span.End <= cursor
                && token.Span.Length > 0
                && !token.IsKind(SyntaxKind.EndOfFileToken)
                && !IsInsideUnrelatedNestedBody(token, cursor))
            .Select(token => token.Kind().ToString())
            .ToList();
        var lastFour = precedingTokens.Skip(Math.Max(0, precedingTokens.Count - 4)).ToList();

        var block = markerNode?.Ancestors().OfType<BlockSyntax>().FirstOrDefault();
        var siblings = block is null
            ? []
            : block.Statements
                .Where(statement => statement.Span.End <= cursor
                    && statement is not LocalFunctionStatementSyntax)
                .Select(statement => statement.Kind().ToString())
                .ToList();
        var lastTwo = siblings.Skip(Math.Max(0, siblings.Count - 2)).ToList();

        return new CsharpCursorFeatures(ancestors, lastFour, lastTwo);
    }

    // Only a NESTED body that does not contain the cursor position is excluded. The active
    // body of a method or a local function in which the cursor stands stays.
    private static bool IsInsideUnrelatedNestedBody(SyntaxToken token, int cursor)
    {
        for (var node = token.Parent; node is not null; node = node.Parent)
        {
            if (node is not (LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax))
                continue;
            if (cursor < node.SpanStart || cursor > node.Span.End)
                return true;
        }

        return false;
    }
}

// cs.ast-path/v1 is the similarity of the last three ancestors of the cursor position.
public sealed class CsharpAstPathPrinciple : IKnnPrinciple
{
    public PrincipleDescriptor Descriptor { get; } = new("cs.ast-path", "v1", "CS", "candidate-ranking", 1.0);

    public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
    {
        var queryFeatures = CsharpCursorFeatures.Extract(query.Prefix);
        var candidateFeatures = CsharpCursorFeatures.Extract(candidate.Prefix);
        if (queryFeatures.AncestorPath.Count == 0 || candidateFeatures.AncestorPath.Count == 0)
            return new PrincipleScore(false, 0.0, "путь предков пуст с одной из сторон");

        var similarity = PrincipleText.OrderedSimilarity(queryFeatures.AncestorPath, candidateFeatures.AncestorPath);
        return new PrincipleScore(true, (2.0 * similarity) - 1.0,
            $"предки запроса [{string.Join(">", queryFeatures.AncestorPath)}] против [{string.Join(">", candidateFeatures.AncestorPath)}]");
    }
}

// cs.predecessors/v1 is the last lexical tokens and the completed neighbouring statements.
public sealed class CsharpPredecessorsPrinciple : IKnnPrinciple
{
    public PrincipleDescriptor Descriptor { get; } = new("cs.predecessors", "v1", "CS", "candidate-ranking", 1.0);

    public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
    {
        var queryFeatures = CsharpCursorFeatures.Extract(query.Prefix);
        var candidateFeatures = CsharpCursorFeatures.Extract(candidate.Prefix);

        var parts = new List<double>();
        if (queryFeatures.PrecedingTokens.Count > 0 && candidateFeatures.PrecedingTokens.Count > 0)
            parts.Add(PrincipleText.OrderedSimilarity(queryFeatures.PrecedingTokens, candidateFeatures.PrecedingTokens));
        if (queryFeatures.SiblingStatements.Count > 0 && candidateFeatures.SiblingStatements.Count > 0)
            parts.Add(PrincipleText.OrderedSimilarity(queryFeatures.SiblingStatements, candidateFeatures.SiblingStatements));

        if (parts.Count == 0)
            return new PrincipleScore(false, 0.0, "ни токенов, ни соседних операторов с обеих сторон");

        var similarity = parts.Average();
        return new PrincipleScore(true, (2.0 * similarity) - 1.0,
            $"доступных частей {parts.Count}, сходство {similarity.ToString("0.0000", CultureInfo.InvariantCulture)}");
    }
}

// ---------------------------------------------------------------------------
// Time by meaning: separate tables per language, negation is a separate feature.
// ---------------------------------------------------------------------------

// The common mechanics of explicit temporal conditions; the words are set by the language.
public sealed class TimeFramePrinciple : IKnnPrinciple
{
    private readonly string[] _habitual;
    private readonly string[] _past;
    private readonly string[] _future;
    private readonly string[] _negations;
    private readonly bool _allowEventLink;

    public TimeFramePrinciple(string profile, string[] habitual, string[] past, string[] future, string[] negations, bool allowEventLink)
    {
        Descriptor = new PrincipleDescriptor($"{profile.ToLowerInvariant()}.time-frame", "v1", profile, "candidate-ranking", 1.0);
        _habitual = habitual;
        _past = past;
        _future = future;
        _negations = negations;
        _allowEventLink = allowEventLink;
    }

    public PrincipleDescriptor Descriptor { get; }

    public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
    {
        var queryFrame = Frame(query.Prefix);
        var candidateFrame = Frame(candidate.Prefix);
        if (queryFrame is null || candidateFrame is null)
            return new PrincipleScore(false, 0.0, $"время не определено: запрос {queryFrame ?? "нет"}, кандидат {candidateFrame ?? "нет"}");

        var same = string.Equals(queryFrame, candidateFrame, StringComparison.Ordinal);
        return new PrincipleScore(true, same ? 1.0 : -1.0, $"запрос {queryFrame}, кандидат {candidateFrame}");
    }

    // Only the sentence in which the cursor stands votes. A conflict inside it means
    // inapplicability, not the choice of the first word that comes along.
    private string? Frame(string prefix)
    {
        var sentence = PrincipleText.CursorSentence(prefix);
        var words = PrincipleText.Words(sentence);
        var negated = words.Any(word => _negations.Contains(word, StringComparer.Ordinal));

        var found = new HashSet<string>(StringComparer.Ordinal);
        if (ContainsAny(words, _habitual)) found.Add("habitual");
        if (ContainsAny(words, _past)) found.Add("past");
        if (ContainsAny(words, _future)) found.Add("future");

        if (negated && found.Count > 0)
            return null;
        if (found.Count > 1)
            return null;
        if (found.Count == 1)
            return found.First();

        // A narrow exception: an action during an event that ended earlier than
        // now. The past is derived from the relation and not from the word "вчера" (yesterday).
        if (_allowEventLink && EventEndedBeforeNow(prefix, out var reason))
            return reason;

        return null;
    }

    private static bool ContainsAny(IReadOnlyList<string> words, IReadOnlyList<string> markers)
    {
        foreach (var marker in markers)
        {
            var markerWords = PrincipleText.Words(marker);
            if (markerWords.Count == 0)
                continue;
            for (var start = 0; start + markerWords.Count <= words.Count; start++)
            {
                var hit = true;
                for (var offset = 0; offset < markerWords.Count; offset++)
                {
                    if (!string.Equals(words[start + offset], markerWords[offset], StringComparison.Ordinal))
                    {
                        hit = false;
                        break;
                    }
                }

                if (hit)
                    return true;
            }
        }

        return false;
    }

    // Recognises exactly two assigned constructions and requires the event to match.
    private static bool EventEndedBeforeNow(string prefix, out string frame)
    {
        frame = "past";
        var words = PrincipleText.Words(prefix);
        string[] events = ["shift", "job"];
        foreach (var name in events)
        {
            var ended = HasSequence(words, ["the", name, "ended", "before", "now"])
                || HasSequence(words, ["that", name, "ended", "before", "now"])
                || HasSequence(words, ["the", name, "finished", "before", "now"])
                || HasSequence(words, ["that", name, "finished", "before", "now"]);
            var during = HasSequence(words, ["during", "that", name]);
            if (ended && during && !words.Contains("not", StringComparer.Ordinal))
                return true;
        }

        frame = string.Empty;
        return false;
    }

    private static bool HasSequence(IReadOnlyList<string> words, IReadOnlyList<string> sequence)
    {
        for (var start = 0; start + sequence.Count <= words.Count; start++)
        {
            var hit = true;
            for (var offset = 0; offset < sequence.Count; offset++)
            {
                if (!string.Equals(words[start + offset], sequence[offset], StringComparison.Ordinal))
                {
                    hit = false;
                    break;
                }
            }

            if (hit)
                return true;
        }

        return false;
    }
}

// en.construction/v1 is two prefix constructions; not every "to" is an infinitive.
public sealed class EnglishConstructionPrinciple : IKnnPrinciple
{
    private static readonly string[][] Constructions =
    [
        ["look", "forward", "to"],
        ["would", "like", "to"]
    ];

    public PrincipleDescriptor Descriptor { get; } = new("en.construction", "v1", "EN", "candidate-ranking", 1.0);

    public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
    {
        var queryConstruction = EndingConstruction(query.Prefix);
        var candidateConstruction = EndingConstruction(candidate.Prefix);
        if (queryConstruction is null || candidateConstruction is null)
            return new PrincipleScore(false, 0.0, "назначенная конструкция не заканчивает префикс с одной из сторон");

        var same = string.Equals(queryConstruction, candidateConstruction, StringComparison.Ordinal);
        return new PrincipleScore(true, same ? 1.0 : -1.0, $"запрос «{queryConstruction}», кандидат «{candidateConstruction}»");
    }

    // Only a construction with which the prefix ENDS is taken into account.
    private static string? EndingConstruction(string prefix)
    {
        var words = PrincipleText.Words(prefix);
        foreach (var construction in Constructions)
        {
            if (words.Count < construction.Length)
                continue;
            var tail = words.Skip(words.Count - construction.Length).ToArray();
            if (tail.SequenceEqual(construction, StringComparer.Ordinal))
                return string.Join(' ', construction);
        }

        return null;
    }
}

// <lang>.prefix-frequency/v1 is the frequency of the continuation by the longest
// observed suffix. The tables of the languages are not mixed.
public sealed class PrefixFrequencyPrinciple : IKnnPrinciple
{
    public PrefixFrequencyPrinciple(string profile)
        => Descriptor = new PrincipleDescriptor($"{profile.ToLowerInvariant()}.prefix-frequency", "v1", profile, "candidate-ranking", 1.0);

    public PrincipleDescriptor Descriptor { get; }

    public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
    {
        var suffix = learnedState.LongestObservedSuffix(query.Prefix);
        if (suffix is null)
            return new PrincipleScore(false, 0.0, "ни один суффикс запроса не встречался в обучении");

        var total = learnedState.SuffixTotal(suffix);
        var hits = learnedState.SuffixOutputCount(suffix, candidate.Output);
        var probability = (hits + 1.0) / (total + learnedState.DistinctLabelCount);
        return new PrincipleScore(true, (2.0 * probability) - 1.0,
            $"суффикс «{suffix}»: {hits} из {total}, различных ответов {learnedState.DistinctLabelCount}");
    }
}

// ---------------------------------------------------------------------------
// OR: the parent goal and the order of the completed sub-stages.
// ---------------------------------------------------------------------------

// or.parent-goal/v1 is the Jaccard similarity of the words of the visible parent task.
public sealed class OrchestrationParentGoalPrinciple : IKnnPrinciple
{
    public PrincipleDescriptor Descriptor { get; } = new("or.parent-goal", "v1", "OR", "candidate-ranking", 1.0);

    public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
    {
        var queryParent = OrchestrationFields.Field(query.FullText, "parent");
        var candidateParent = OrchestrationFields.Field(candidate.Text, "parent");
        if (string.IsNullOrWhiteSpace(queryParent) || string.IsNullOrWhiteSpace(candidateParent))
            return new PrincipleScore(false, 0.0, "родительская задача не видна с одной из сторон");

        var left = PrincipleText.Words(queryParent).ToHashSet(StringComparer.Ordinal);
        var right = PrincipleText.Words(candidateParent).ToHashSet(StringComparer.Ordinal);
        if (left.Count == 0 || right.Count == 0)
            return new PrincipleScore(false, 0.0, "родительская задача пуста после разбора на слова");

        var intersection = left.Count(right.Contains);
        var union = left.Count + right.Count - intersection;
        var similarity = union == 0 ? 0.0 : intersection / (double)union;
        return new PrincipleScore(true, (2.0 * similarity) - 1.0,
            $"общих слов {intersection} из {union}");
    }
}

// or.predecessor-stage/v1 is the order of the completed sub-stages and the candidate's prerequisites.
public sealed class OrchestrationPredecessorStagePrinciple : IKnnPrinciple
{
    public PrincipleDescriptor Descriptor { get; } = new("or.predecessor-stage", "v1", "OR", "candidate-ranking", 1.0);

    public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
    {
        var queryCompleted = OrchestrationFields.Completed(query.FullText);
        var candidateCompleted = OrchestrationFields.Completed(candidate.Text);

        // The candidate's prerequisite is derived from ITS visible contract and its
        // own completed stages, not from the exam's expected answer.
        var prerequisiteMet = OrchestrationFields.PrerequisiteSatisfied(candidate, queryCompleted);
        if (prerequisiteMet is false)
            return new PrincipleScore(true, -1.0, "пререквизит кандидата не выполнен в запросе");

        if (queryCompleted.Count == 0 && candidateCompleted.Count == 0)
            return new PrincipleScore(true, 1.0, "обе стороны в начале плана, порядок совпал");
        if (queryCompleted.Count == 0 || candidateCompleted.Count == 0)
            return new PrincipleScore(true, -1.0, "одна сторона в начале плана, другая уже продвинулась");

        var left = queryCompleted.Skip(Math.Max(0, queryCompleted.Count - 2)).ToList();
        var right = candidateCompleted.Skip(Math.Max(0, candidateCompleted.Count - 2)).ToList();
        var same = left.SequenceEqual(right, StringComparer.Ordinal);
        return new PrincipleScore(true, same ? 1.0 : -1.0,
            $"последние этапы запроса [{string.Join(",", left)}] против [{string.Join(",", right)}]");
    }
}

// The parsing of the fields of an orchestration row: only what is visible in the text itself.
internal static class OrchestrationFields
{
    public static string Field(string text, string name)
    {
        foreach (var part in (text ?? string.Empty).Split(';', StringSplitOptions.TrimEntries))
        {
            var marker = name + "=";
            if (part.StartsWith(marker, StringComparison.Ordinal))
                return part[marker.Length..].Trim();
        }

        return string.Empty;
    }

    public static IReadOnlyList<string> Completed(string text)
    {
        var raw = Field(text, "completed");
        if (string.IsNullOrWhiteSpace(raw) || string.Equals(raw, "пусто", StringComparison.Ordinal))
            return [];

        return PrincipleText.Words(raw);
    }

    // The candidate's contract sets the order; the prerequisite of the second step is the completed
    // first one. Returns null when there is no data for a judgement.
    public static bool? PrerequisiteSatisfied(LearnedCandidate candidate, IReadOnlyList<string> queryCompleted)
    {
        var candidateCompleted = Completed(candidate.Text);
        if (candidateCompleted.Count == 0)
            return null;

        // A candidate that is the second step requires the first one to be completed in the query too.
        return queryCompleted.Count > 0;
    }
}
