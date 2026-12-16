using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace P131;

// Independent source-derived expectation for the frozen ASCII lessons only.
// It never calls Export/Import/Train/Flow and never reads B.actual to learn an expectation.
public static class StateComparer
{
    public static readonly string[] ExpectedExcluded =
        ["/exported_at_utc", "/training_history/*/cpu_ms", "/training_history/*/peak_ram_mb", "/training_history/*/elapsed_ms"];
    public static readonly string[] RestoreExcluded = ["/exported_at_utc"];

    public static JsonNode Cold()
    {
        var executors = new JsonArray();
        foreach (string direction in new[] { "RU_EN", "EN_RU", "HE_EN", "EN_HE", "ES_EN", "EN_ES" })
            executors.Add(new JsonObject
            {
                ["direction"] = direction, ["word_map"] = new JsonArray(), ["surface_word_map"] = new JsonArray(),
                ["phrase_map"] = new JsonArray(), ["exact_source_map"] = new JsonArray(),
                ["exact_source_key_version"] = 2, ["topic_source_map"] = new JsonArray()
            });
        return new JsonObject
        {
            ["schema_version"] = 1, ["machine_id"] = "translation-machine", ["domain_tag"] = "TranslationDomain",
            ["version"] = "0.1.0", ["accuracy_after_last_batch"] = 0.0, ["has_structured_training"] = false,
            ["exported_at_utc"] = DateTimeOffset.UnixEpoch.ToString("O"),
            ["knn_store"] = new JsonObject { ["entries"] = new JsonArray() },
            ["semantic_tokenizer"] = new JsonObject { ["pattern_corrections"] = new JsonArray(), ["signature_corrections"] = new JsonArray() },
            ["executors"] = executors,
            ["quality_verifier"] = new JsonObject
            {
                ["concept_rules"] = new JsonArray(), ["required_terms_by_signature"] = new JsonArray(),
                ["required_terms_by_source_marker"] = new JsonArray()
            },
            ["training_history"] = new JsonArray(), ["structured_training_identities"] = new JsonArray(), ["tatoeba_loop"] = null
        };
    }

    public static string[] Signatures(string source)
    {
        // In the native EN branch these lowercase alphabetic words are NOUN/UNKNOWN;
        // ClassifyPattern returns SVO and BuildRuleTags returns empty. Reject expansion.
        Contract.Require(Regex.IsMatch(source, "^[a-z]+(?: [a-z]+){2,4}$"), "EXPECTATION_SOURCE_SCOPE");
        Contract.Require(!source.Split(' ').Any(w => w is "null" or "true" or "false"), "EXPECTATION_TECH_TOKEN");
        return ["SVO", "SVO", "SVO|" + string.Join('|', source.Split(' ').Select(_ => "NOUN"))];
    }
    public static string ExampleId(string arm, int index) => $"P131-{arm}-{(arm == "S0" ? "P" : "N")}{index + 1}";

    public static JsonNode Apply(JsonNode s0, Lesson[] lessons, string arm)
    {
        var result = s0.DeepClone();
        var executor = EnRu(result);
        var exact = executor["topic_source_map"]!.AsArray();
        var phrases = executor["phrase_map"]!.AsArray();
        var pairs = result["knn_store"]!["entries"]!.AsArray();
        var identities = result["structured_training_identities"]!.AsArray();
        string batch = $"P131-{arm}-v1";
        for (int i = 0; i < lessons.Length; i++)
        {
            var l = lessons[i];
            // Frozen sources are already normalized. No inference rule is installed.
            Contract.Require(l.Source == l.Source.Trim().ToLowerInvariant(), "EXPECTATION_NORMALIZED_SOURCE");
            Contract.Require(!exact.Any(x => Contract.String(x!, "source") == l.Source
                && Contract.String(x!, "topic_domain") == Contract.Topic), "EXPECTATION_DUPLICATE_LESSON");
            exact.Add(new JsonObject { ["topic_domain"] = Contract.Topic, ["source"] = l.Source, ["target"] = l.Chosen });
            foreach (var key in Signatures(l.Source))
                pairs.Add(new JsonObject { ["signature"] = key, ["source"] = l.Source, ["target"] = l.Chosen });
            foreach (var m in l.PhraseMappings)
            {
                Contract.Require(!phrases.Any(x => Contract.String(x!, "key") == m.SourcePhrase), "EXPECTATION_PHRASE_OVERWRITE");
                phrases.Add(new JsonObject { ["key"] = m.SourcePhrase, ["value"] = m.TargetPhrase });
            }
            identities.Add(new JsonObject
            {
                ["example_id"] = ExampleId(arm, i), ["source_id"] = "simulation", ["unit_id"] = Contract.Owner, ["batch_id"] = batch
            });
        }
        executor["topic_source_map"] = Sorted(exact, x => Contract.String(x, "topic_domain") + "\0" + Contract.String(x, "source"));
        executor["phrase_map"] = Sorted(phrases, x => Contract.String(x, "key"));
        // Stable OrderBy retains insertion order and duplicate SVO records within each bucket.
        result["knn_store"]!["entries"] = Sorted(pairs, x => Contract.String(x, "signature"));
        result["structured_training_identities"] = Sorted(identities, x => Contract.String(x, "example_id") + "\0" + Contract.String(x, "unit_id"));
        var v = Contract.String(result, "version").Split('.');
        result["version"] = $"{v[0]}.{v[1]}.{int.Parse(v[2]) + 1}";
        result["has_structured_training"] = true;
        result["accuracy_after_last_batch"] = 0.0;
        result["training_history"]!.AsArray().Add(new JsonObject
        {
            ["batch_id"] = batch, ["rows_trained"] = lessons.Length,
            ["accuracy_before"] = s0["accuracy_after_last_batch"]!.DeepClone(), ["accuracy_after"] = 0.0,
            ["reward_margin"] = 0.0, ["cpu_ms"] = 0L, ["peak_ram_mb"] = 0L, ["elapsed_ms"] = 0L,
            ["promoted_unit_ids"] = new JsonArray(JsonValue.Create(Contract.Owner))
        });
        return result;
    }
    private static JsonArray Sorted(JsonArray values, Func<JsonNode, string> key) =>
        new(values.Select(x => x!).OrderBy(key, StringComparer.Ordinal).Select(x => x.DeepClone()).ToArray());
    public static JsonNode EnRu(JsonNode root) => root["executors"]!.AsArray().Single(x => Contract.String(x!, "direction") == "EN_RU")!;
    public static StateEnvelope Envelope(JsonNode payload) => new(Identity(payload), payload.DeepClone());
    public static string Identity(JsonNode payload) => Contract.Hash(Encoding.UTF8.GetBytes(Canonical(Project(payload, false))));
    public static string Canonical(JsonNode? node) => node switch
    {
        null => "null",
        JsonObject obj => "{" + string.Join(',', obj.OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => System.Text.Json.JsonSerializer.Serialize(x.Key) + ":" + Canonical(x.Value))) + "}",
        JsonArray arr => "[" + string.Join(',', arr.Select(Canonical)) + "]",
        _ => node.ToJsonString()
    };
    private static JsonNode Project(JsonNode source, bool independent)
    {
        var copy = source.DeepClone();
        copy.AsObject().Remove("exported_at_utc");
        if (independent)
            foreach (var h in copy["training_history"]!.AsArray())
                foreach (string key in new[] { "cpu_ms", "peak_ram_mb", "elapsed_ms" }) h!.AsObject().Remove(key);
        return copy;
    }
    public static string[] Compare(JsonNode? expected, StateEnvelope live, StateEnvelope reader)
    {
        var errors = new List<string>();
        if (expected is null) return ["EXPECTED_CHECKPOINT_MISSING"];
        if (live.Identity != Identity(live.Payload)) errors.Add("LIVE_IDENTITY_MISMATCH");
        if (reader.Identity != Identity(reader.Payload)) errors.Add("READER_IDENTITY_MISMATCH");
        Diff(Project(expected, true), Project(live.Payload, true), "EXPECTED_LIVE", errors);
        Diff(Project(expected, true), Project(reader.Payload, true), "EXPECTED_READER", errors);
        // Resource history is not projected out of this full restoration comparison.
        Diff(Project(live.Payload, false), Project(reader.Payload, false), "LIVE_READER", errors);
        foreach (var state in new[] { live.Payload, reader.Payload })
            foreach (var h in state["training_history"]!.AsArray())
                foreach (string key in new[] { "cpu_ms", "peak_ram_mb", "elapsed_ms" })
                    if (h![key] is not JsonValue value || !value.TryGetValue<long>(out var n) || n < 0)
                        errors.Add("HISTORY_RESOURCE_TYPE/" + key);
        return errors.ToArray();
    }
    private static void Diff(JsonNode? expected, JsonNode? actual, string path, List<string> errors)
    {
        if (Canonical(expected) == Canonical(actual)) return;
        if (expected is JsonObject eo && actual is JsonObject ao)
        {
            foreach (var key in eo.Select(x => x.Key).Union(ao.Select(x => x.Key), StringComparer.Ordinal))
                if (!eo.ContainsKey(key) || !ao.ContainsKey(key)) errors.Add(path + "/" + key + ": MEMBERSHIP");
                else Diff(eo[key], ao[key], path + "/" + key, errors);
        }
        else if (expected is JsonArray ea && actual is JsonArray aa)
        {
            if (ea.Count != aa.Count) errors.Add(path + ": MULTIPLICITY");
            for (int i = 0; i < Math.Min(ea.Count, aa.Count); i++) Diff(ea[i], aa[i], path + "/" + i, errors);
        }
        else errors.Add(path + ": VALUE");
    }
    public static JsonNode Mutate(JsonNode payload, string mutation)
    {
        var copy = payload.DeepClone();
        if (mutation == "topic") EnRu(copy)["topic_source_map"]![0]!["topic_domain"] = "wrong-topic";
        else if (mutation == "knn") copy["knn_store"]!["entries"]![0]!["target"] = "искажённый ответ";
        else if (mutation == "provenance")
        {
            var ids = copy["structured_training_identities"]!.AsArray();
            ids[1] = ids[0]!.DeepClone();
        }
        else throw new ArgumentOutOfRangeException(nameof(mutation));
        return copy;
    }
    public static Dictionary<string, bool> Controls(JsonNode expected, StateEnvelope live, StateEnvelope reader)
    {
        var checks = new Dictionary<string, bool> { ["honest"] = Compare(expected, live, reader).Length == 0 };
        foreach (var mutation in new[] { "topic", "knn", "provenance" })
        {
            // Both actual sides are coherently changed and rehashed. Only independent EXPECTED can reject.
            var a = Envelope(Mutate(live.Payload, mutation));
            var b = Envelope(Mutate(reader.Payload, mutation));
            checks[mutation] = Compare(expected, a, b).Any(x => x.StartsWith("EXPECTED_", StringComparison.Ordinal));
        }
        checks["minusExpected"] = Compare(null, live, reader).SequenceEqual(new[] { "EXPECTED_CHECKPOINT_MISSING" });
        return checks;
    }
}
