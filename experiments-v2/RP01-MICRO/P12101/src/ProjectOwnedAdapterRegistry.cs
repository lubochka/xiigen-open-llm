// Experiment one hundred and twenty-one. A new experimental registry: which project owns
// which trained overlay.
//
// THIS IS THE FACTOR BEING MEASURED. Two projects, Alpha and Beta, have their own
// trained overlays and their own separate states. The lesson is addressed to Beta. The registry
// answers exactly one question: whose state will receive this update.
//
//   The policy "a common overlay by default" (world A, today's behaviour):
//     any request is resolved to the common default root, that is, to Alpha.
//     A request of Beta will physically update the overlay of Alpha although the name of the project in the request is
//     right. An unknown project also silently falls onto the same root.
//   The policy "an explicit registry of projects" (world B, the repair):
//     a request is resolved to the own registered root of its project;
//     an unknown project receives a typed unbound state and not an accidental
//     or a default root; a shared ownership of one overlay permitted by an explicit contract
//     passes and is marked as legitimate and not as an error.
//
// Nothing else differs between the worlds: the data, the starting state, the budget,
// the panel of the check, the meter and the ordinary answerer are the same.
//
// THE BOUNDARY OF THE CONCLUSION. This is an experimental registry inside the host of the experiment. Its
// behaviour is not declared to be a proven state of the product registry that gives out
// models. The presence of two objects in the registry does not by itself prove that
// an update reached the needed one of them: this is checked by a separate checker
// of the origin (src/OwnerLineageVerifier.cs) by the actual fingerprints of the weights.

using TrainingLoop.Optimizers;
using TransformerModel;

namespace P12101Experiment;

// How exactly the registry chooses the recipient of an update. Exactly one factor of the experiment.
internal enum ProjectRoutingPolicy
{
    // World A: a common overlay by default. The name of the project in the request does not control
    // the choice; the choice is always one and the same root.
    DefaultSharedAdapter,

    // World B: an explicit registry. The name of the project in the request controls the choice.
    ExplicitProjectRegistry
}

// How the resolution of the name of a project to the owner of an overlay ended.
internal enum ProjectResolutionKind
{
    // The own registered owner of the requested project is found.
    OwnedRecipient,

    // The request is resolved to the common default root and not to the owner of the request.
    DefaultSharedFallback,

    // An unknown project: there is no binding, and the substitution of a foreign root is forbidden.
    TypedUnbound,

    // Two projects own one overlay by an explicit contract: this is legitimate.
    LawfulExplicitSharing
}

// One completely restored own state of a project: the trained
// policy, its frozen reference, the starting state of the updater and the state
// of the randomness. Every project has its own independent copy of the saved start.
internal sealed class OwnedProjectState
{
    internal string ProjectId { get; }
    internal LlmModel Policy { get; }
    internal LlmModel Reference { get; }
    internal AdamWPortableState StartOptimizer { get; }
    internal LlmModelRandomStateSnapshot StartRandom { get; }

    // The folder into which the experiment laid out the bytes of this state before training. The product
    // proof of a continuation reads exactly it
    // (11.DPO/DpoTrainer.cs:168 IssueVerified).
    internal string StateDirectory { get; }

    internal OwnedProjectState(string projectId, LlmModel policy, LlmModel reference,
        AdamWPortableState startOptimizer, LlmModelRandomStateSnapshot startRandom, string stateDirectory)
    {
        ProjectId = projectId;
        Policy = policy;
        Reference = reference;
        StartOptimizer = startOptimizer;
        StartRandom = startRandom;
        StateDirectory = stateDirectory;
    }
}

// The result of resolving the name of a project to the owner of an overlay. The intended address and
// the actually chosen owner are recorded SEPARATELY: a right name in the request does not
// prove a right owner.
internal sealed record ProjectResolution(
    string RequestedProjectId,
    string? ResolvedProjectId,
    ProjectResolutionKind Kind,
    string Human);

// A new experimental registry of the belonging of overlays.
internal sealed class ProjectOwnedAdapterRegistry
{
    private readonly Dictionary<string, OwnedProjectState> _owned;
    private readonly string _defaultSharedProjectId;
    private readonly HashSet<string> _lawfulSharingContract;

    internal ProjectRoutingPolicy Policy { get; }

    // All attempts of resolution, in the order of the calls. This is an observation for the receipt
    // and not a control: the journal does not affect the choice of the owner.
    internal List<ProjectResolution> Resolutions { get; } = new();

    internal ProjectOwnedAdapterRegistry(ProjectRoutingPolicy policy,
        IEnumerable<OwnedProjectState> owned, string defaultSharedProjectId,
        IEnumerable<string>? lawfulSharingContract = null)
    {
        Policy = policy;
        _owned = owned.ToDictionary(state => state.ProjectId, StringComparer.Ordinal);
        _defaultSharedProjectId = defaultSharedProjectId;
        _lawfulSharingContract = new HashSet<string>(lawfulSharingContract ?? Array.Empty<string>(), StringComparer.Ordinal);
        if (!_owned.ContainsKey(_defaultSharedProjectId))
            throw new InvalidOperationException("P12101_DEFAULT_SHARED_ROOT_NOT_OWNED:" + _defaultSharedProjectId);
    }

    // The states by the names of the projects. Needed to take the panel from EVERY project,
    // including the one not addressed: its preservation is an obligatory control.
    internal IReadOnlyList<OwnedProjectState> AllStates
        => _owned.Values.OrderBy(state => state.ProjectId, StringComparer.Ordinal).ToArray();

    internal OwnedProjectState State(string projectId) => _owned[projectId];

    // The resolution of the name of a project to the owner of an overlay. Here and only here the worlds
    // diverge.
    internal ProjectResolution Resolve(string requestedProjectId)
    {
        ProjectResolution resolution;

        if (Policy == ProjectRoutingPolicy.DefaultSharedAdapter)
        {
            // World A. The name of the project in the request is not read at all: the choice is always the common
            // default root. If another project is requested, the update will go
            // to a foreign owner: this is the error of addressing being measured.
            resolution = requestedProjectId == _defaultSharedProjectId
                ? new ProjectResolution(requestedProjectId, _defaultSharedProjectId,
                    ProjectResolutionKind.OwnedRecipient,
                    "запрос совпал с общим корнем по умолчанию, поэтому владелец оказался своим случайно")
                : new ProjectResolution(requestedProjectId, _defaultSharedProjectId,
                    ProjectResolutionKind.DefaultSharedFallback,
                    "запрос приведён к общей накладке по умолчанию, а не к владельцу запрошенного проекта");
        }
        else if (_lawfulSharingContract.Contains(requestedProjectId))
        {
            // World B, a legitimate shared ownership by an explicit contract. This is
            // an admissible case and not an automatic error: the card requires
            // that it pass.
            resolution = new ProjectResolution(requestedProjectId, _defaultSharedProjectId,
                ProjectResolutionKind.LawfulExplicitSharing,
                "проект делит накладку по явному договору совместного владения: это разрешено");
        }
        else if (_owned.TryGetValue(requestedProjectId, out var owner))
        {
            // World B, the ordinary case: the own registered owner.
            resolution = new ProjectResolution(requestedProjectId, owner.ProjectId,
                ProjectResolutionKind.OwnedRecipient,
                "запрос приведён к собственной зарегистрированной накладке своего проекта");
        }
        else
        {
            // World B, an unknown project. There is no binding, and the substitution of the default
            // or of any foreign root is forbidden. This is a typed
            // unbound state and not an accidental choice.
            resolution = new ProjectResolution(requestedProjectId, null,
                ProjectResolutionKind.TypedUnbound,
                "неизвестный проект: привязки нет, подстановка чужой накладки запрещена");
        }

        Resolutions.Add(resolution);
        return resolution;
    }
}
