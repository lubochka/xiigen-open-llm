// Experiment one hundred and twenty-one. A narrow overlay: a local permission to change the weights.
//
// WHY THIS FILE EXISTS. The product trainer by preference does not change a single
// weight without a permission issued from outside: 11.DPO/DpoTrainer.cs:1407-1413
// requires a permission and stops the path before the first mutation if there is none, and line
// 997 takes this permission inside StepVector itself. The trainer cannot issue a permission
// to itself: this is the product protection.
//
// The only product issuer is
// 14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs,
// and its method of issuing is internal, as are the issuing of the permission itself
// (11.DPO/DpoMutationAdmissionCapability.cs:33) and the interface of the issuer
// (the same place, line 12, with the direct note "Public callers cannot implement this
// marker"). This product issuer is bound to the license lease of a teacher,
// that is, to THE ORIGIN of the training material and not to the belonging of an overlay.
// The experiment measures exactly the belonging of an overlay, so the lease of a teacher has
// nothing to do with its factor.
//
// WHAT EXACTLY IS REPLACED HERE AND WHAT IS NOT. Only the issuing of the permission is replaced,
// exactly the "valid local permit" that the passport of the card assigns to every
// recipient of an update (section P121-PRIMARY-01: "Every actual recipient has
// a valid local permit"). These are NOT replaced and work as the product ones:
//   the check of the project recipient of an update     11.DPO/DpoTrainer.cs:190, 234
//   the cast of the admitted set and the parameter map  11.DPO/DpoTrainer.cs:120, 134
//   the check of the exact material of the pair         11.DPO (DpoExactPairMaterial)
//   the computation of the loss, gradient and update    11.DPO/DpoTrainer.cs:898, 919
// The permission is withdrawn here the same way as in the product: while the experiment is alive it is alive,
// afterwards it is dead. Therefore the protection "an update without a live permission is forbidden"
// stays in force and is not switched off.

using DPO;

namespace P12101Experiment;

// The local issuer of the permission. It lives exactly as long as the assigned
// budget of updates of the experiment lasts.
internal sealed class LocalProjectPermitIssuer : IDpoMutationAdmissionIssuer
{
    // The mark that the permission is alive. It is taken off by the experiment after the last update,
    // as the product lease does in its finally.
    private bool _live = true;

    // How many times the right to a mutation was physically asked of the permission. This is a counter
    // of an observation: it enters the accounting of the actual expense of the experiment.
    internal int PermitsTaken { get; private set; }

    // The name of the project to which this permission is issued. Needed only for the receipt:
    // it does not and must not affect the choice of the recipient of an update.
    internal string ProjectId { get; }

    internal LocalProjectPermitIssuer(string projectId) => ProjectId = projectId;

    // The permission is issued by the product type: the experiment does not replace the type of the permission itself
    // but only its source (11.DPO/DpoMutationAdmissionCapability.cs:33).
    internal DpoMutationAdmissionCapability IssueCapability()
        => DpoMutationAdmissionCapability.Issue(this);

    // The permission is closed forever. After that any update of the weights
    // will be stopped by the product check and not by ours.
    internal void Revoke() => _live = false;

    // The issuing of one right to a mutation. A withdrawn permission returns null, and
    // the product code itself turns this into a refusal with a product error code
    // (11.DPO/DpoMutationAdmissionCapability.cs:40-44).
    public IDisposable AcquireDpoTrainerMutationPermit()
    {
        if (!_live) return null!;
        PermitsTaken++;
        return new Permit();
    }

    // The right to a mutation itself: its release does not change any weights.
    private sealed class Permit : IDisposable
    {
        public void Dispose() { }
    }
}
