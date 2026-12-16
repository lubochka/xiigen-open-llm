// The common experimental adapter of experiment P39-PRIMARY-01, subcase P39.1.
//
// It connects the trained unit being checked with the record of the course of a historical
// experiment: for every presentation a REAL product record
// ExperimentsV2.E51ACodeContextPipeline.Trace is filled, one and the same for both arms.
// The arms differ by exactly one thing: WHERE the answer is taken from.
//
//   A is a substitution by an oracle: the route and the steps are copied from the field of the required
//       answer of a check row. This is literally the historical device
//       E51ACodeContextPipeline.RunTrace: `var produced = best.RequiredPredicates...`.
//       Arm A does not call the mechanism a single time.
//   B is the registered unit: the adapter finds it in the experimental
//       registry and calls ExecuteAsync. The fields with the expected answer are not put
//       into the request at all; the dictionary of accompanying data stays empty.
//
// If the supplier is not registered in the registry, arm B is unavailable: this is a direct
// requirement of subcase P39.1 "Missing supplier makes B unavailable". Such
// a presentation is honestly recorded as unavailable and is not counted as a call
// of the mechanism.

namespace P3901Experiment;

using System.Reflection;
using AgentInfrastructure.Logical;

// Where the answer comes from in this presentation.
public enum P3901OutputSource
{
    // A substitution from the field of the required answer: the historical device of arm A.
    OracleFilledRequirementField = 0,

    // A call of the registered trained unit: arm B.
    RegisteredUnitExecuteAsync = 1
}

// The experimental registry of suppliers of an answer. A separate entity is needed so that
// the "registration" of a unit is an observable fact and not a word in the report.
public sealed class P3901UnitRegistry
{
    // The registered units by their identifier.
    private readonly Dictionary<string, KnnLogicalUnit<string, OrderAnswer>> _units = new(StringComparer.Ordinal);

    // Registers a trained unit under its identifier.
    public void Register(string unitId, KnnLogicalUnit<string, OrderAnswer> unit) => _units[unitId] = unit;

    // Returns the unit, or null if the supplier is not registered.
    public KnnLogicalUnit<string, OrderAnswer>? Resolve(string unitId)
        => _units.TryGetValue(unitId, out var unit) ? unit : null;

    // How many suppliers are registered now.
    public int Count => _units.Count;
}

// One presentation of the panel: what was asked, where every answer came from and what
// came of it. This is the raw record of the experiment for every request.
public sealed record P3901Presentation(
    int Ordinal,
    string Stage,
    string StageMeaningRu,
    string Arm,
    string QueryId,
    string QueryText,
    string GoldRoute,
    string[] GoldSteps,
    bool GoldPassedToMechanism,
    string[] MetadataKeysPassedToUnit,
    string OutputSupplier,
    bool UnitCallMade,
    string CalledMember,
    bool Available,
    string UnavailableReason,
    string? ProducedRoute,
    string[]? ProducedSteps,
    string RouteFieldSource,
    string StepsFieldSource,
    bool RouteCorrect,
    bool StepsExactOrdered,
    double StepsSetOverlapE51Formula,
    double Confidence,
    string[] EvidenceIds,
    string? NearestNeighbourId,
    string[] Warnings,
    ExperimentsV2.E51ACodeContextPipeline.Trace E51Trace)
{
    // The answer object itself as the supplier gave it. Only the check
    // of owning a mutable value needs it: it changes this object from outside and looks
    // whether the next answer changes. The object is not written into the raw files because
    // its content is already laid out over the separate fields above.
    [System.Text.Json.Serialization.JsonIgnore]
    public OrderAnswer? ProducedObject { get; init; }
}

// The adapter. It also counts the actual calls of the mechanism: the protection from
// an empty run rests exactly on this counter and not on the presence of files.
public sealed class P3901E51TraceAdapter
{
    // The experimental registry of suppliers.
    private readonly P3901UnitRegistry _registry;

    // The identifier of the run, the same for all requests.
    private readonly string _runId;

    // How many times ExecuteAsync of the trained unit was actually called.
    private int _unitExecuteCalls;

    // The running number of a presentation.
    private int _ordinal;

    // Creates an adapter over the given registry.
    public P3901E51TraceAdapter(P3901UnitRegistry registry, string runId)
    {
        _registry = registry;
        _runId = runId;
    }

    // All saved presentations in the order of execution.
    public List<P3901Presentation> Presentations { get; } = [];

    // The actual number of calls of the mechanism.
    public int UnitExecuteCalls => _unitExecuteCalls;

    // The actual number of presentations of the panel.
    public int PresentationCount => Presentations.Count;

    // The full name of the actually called class member: the type, the parameters and
    // the returned type. It is taken by reflection and not written in words.
    public static string ExecuteAsyncMemberName { get; } = DescribeExecuteAsync();

    // One presentation of the panel through the common adapter.
    public async Task<P3901Presentation> PresentAsync(
        string stage,
        string stageMeaningRu,
        string arm,
        string unitId,
        UOrRow query,
        P3901OutputSource source)
    {
        _ordinal++;
        var gold = query.Gold();

        OrderAnswer? produced = null;
        var unitCallMade = false;
        var available = true;
        var unavailableReason = string.Empty;
        var confidence = 0.0;
        string[] evidenceIds = [];
        string[] warnings = [];
        string? neighbour = null;
        string calledMember = "не вызывался";
        string routeSource;
        string stepsSource;
        string[] metadataKeys = [];

        if (source == P3901OutputSource.OracleFilledRequirementField)
        {
            // The historical device: the answer is not produced but copied from the field
            // of the required answer. The copy is an own one so that later edits of foreign
            // objects could not affect the set itself.
            produced = gold.Clone();
            routeSource = "подстановка оракулом: поле требуемого ответа проверочной строки";
            stepsSource = "подстановка оракулом: поле требуемого ответа проверочной строки";
        }
        else
        {
            var unit = _registry.Resolve(unitId);
            if (unit is null)
            {
                // A direct requirement of the subcase: without a registered
                // supplier arm B is unavailable. There is no call of the mechanism.
                available = false;
                unavailableReason = "NO_TRAINED_UNIT: поставщик ответа в экспериментальном реестре не зарегистрирован";
                routeSource = "ответа нет: поставщик недоступен";
                stepsSource = "ответа нет: поставщик недоступен";
            }
            else
            {
                // The dictionary of accompanying data stays empty: neither the reference
                // nor features derived from it are passed to the unit.
                var metadata = new Dictionary<string, object>(StringComparer.Ordinal);
                metadataKeys = [.. metadata.Keys];

                var request = new LogicalUnitRequest<string>(
                    _runId,
                    unitId,
                    P3901Fixtures.UnitRole,
                    P3901Fixtures.DomainTag,
                    query.Input,
                    new LogicalExecutionFlags(),
                    metadata);

                _unitExecuteCalls++;
                unitCallMade = true;
                calledMember = ExecuteAsyncMemberName;

                var answer = await unit.ExecuteAsync(request).ConfigureAwait(false);
                if (!answer.IsSuccess)
                {
                    available = false;
                    unavailableReason = answer.ErrorCode + ": " + answer.ErrorMessage;
                    routeSource = "ответа нет: механизм вернул отказ";
                    stepsSource = "ответа нет: механизм вернул отказ";
                }
                else
                {
                    var value = answer.Value!;

                    // The answer is taken exactly as the unit gave it.
                    produced = value.Output;
                    confidence = value.Confidence;
                    evidenceIds = value.EvidenceIds;
                    warnings = value.Warnings;
                    neighbour = value.EvidenceIds.Length > 0 ? value.EvidenceIds[0] : null;
                    routeSource = "обученная память единицы: ответ ближайшего соседа";
                    stepsSource = "обученная память единицы: ответ ближайшего соседа";
                }
            }
        }

        var routeCorrect = produced is not null && string.Equals(produced.Route, gold.Route, StringComparison.Ordinal);
        var stepsExact = produced is not null && produced.Steps.SequenceEqual(gold.Steps, StringComparer.Ordinal);
        var overlap = SetOverlapE51(produced?.Steps, gold.Steps);
        var passed = routeCorrect && stepsExact;
        var failure = passed
            ? string.Empty
            : produced is null ? "no_output_supplied"
            : !routeCorrect ? "route_mismatch"
            : "steps_order_mismatch";

        var trace = new ExperimentsV2.E51ACodeContextPipeline.Trace(
            query.Id,
            query.Input,
            "U-OR",
            gold.Route,
            produced?.Route ?? "NO_OUTPUT",
            routeCorrect,
            "orchestration-order",
            query.Input.Split(' ', StringSplitOptions.RemoveEmptyEntries),
            neighbour is null ? [] : [new ExperimentsV2.E51ACodeContextPipeline.NeighborTrace(neighbour, Math.Round(confidence, 4))],
            produced?.Steps.ToArray() ?? [],
            overlap,
            true,
            passed,
            failure);

        var presentation = new P3901Presentation(
            _ordinal,
            stage,
            stageMeaningRu,
            arm,
            query.Id,
            query.Input,
            gold.Route,
            gold.Steps.ToArray(),
            false,
            metadataKeys,
            source == P3901OutputSource.OracleFilledRequirementField
                ? "oracle_copied_requirement_field"
                : available ? "registered_unit_execute_async" : "no_supplier_registered",
            unitCallMade,
            calledMember,
            available,
            unavailableReason,
            produced?.Route,
            produced?.Steps.ToArray(),
            routeSource,
            stepsSource,
            routeCorrect,
            stepsExact,
            overlap,
            confidence,
            evidenceIds,
            neighbour,
            warnings,
            trace)
        {
            ProducedObject = produced
        };

        Presentations.Add(presentation);
        return presentation;
    }

    // The same overlap formula as in the historical experiment: the share of the required
    // elements found among the given ones. It is BLIND TO THE ORDER, and this is an important
    // part of the observation for the profile "the sequence of actions".
    private static double SetOverlapE51(IReadOnlyCollection<string>? produced, IReadOnlyCollection<string> required)
    {
        if (required.Count == 0) return 1.0;
        if (produced is null) return 0.0;
        var set = produced.ToHashSet(StringComparer.Ordinal);
        return required.Count(set.Contains) / (double)required.Count;
    }

    // Assembles the readable full name of the called class member by reflection.
    private static string DescribeExecuteAsync()
    {
        var type = typeof(KnnLogicalUnit<string, OrderAnswer>);
        var method = type.GetMethod(
            "ExecuteAsync",
            BindingFlags.Public | BindingFlags.Instance);
        if (method is null) return "ExecuteAsync не найден отражением";
        var parameters = string.Join(", ", method.GetParameters().Select(p => FriendlyName(p.ParameterType)));
        return FriendlyName(type) + "." + method.Name + "(" + parameters + ") -> " + FriendlyName(method.ReturnType);
    }

    // The short human-readable name of a type together with its parameters.
    private static string FriendlyName(Type type)
    {
        if (!type.IsGenericType) return type.Name;
        var bare = type.Name;
        var tick = bare.IndexOf('`');
        if (tick > 0) bare = bare[..tick];
        return bare + "<" + string.Join(",", type.GetGenericArguments().Select(FriendlyName)) + ">";
    }
}
