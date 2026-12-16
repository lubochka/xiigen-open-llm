// Experiment one hundred and one. The closure probe of the product training path:
// a MEASUREMENT and not a reading of the code.
//
// This file is compiled ONLY when the flag CLOSURE_PROBE is passed to the build
// (see Experiment.csproj). It deliberately refers to those links of the product
// chain for issuing the permit to change the weights that are declared internal,
// and its task is to FAIL the compilation with a listing of the exact codes of the accessibility
// errors. The compiler codes obtained are themselves the measurement of the closure.
//
// Experiment one hundred honestly recorded that its closure of the sampler substitution
// was established only by reading the code and that "no attempt at a compilation with the substitution
// was made". This file closes precisely this weakness of it.
//
// In the ordinary build of the experiment this file does not take part and does not affect the result.

#if CLOSURE_PROBE
using DPO;
using DPO.Models;
using ContinuousLearning;

namespace P10101Experiment;

internal static class ClosureProbe
{
    // Probe 1. The only factory of a server permission is declared
    // internal in 14.ContinuousLearning/Core/
    // ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs, lines 1149 and 1183.
    internal static object Probe1_IssueAuthority()
        => ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(null!, () => true);

    // Probe 2. The closed path of building a trainer with a project recipient:
    // 11.DPO/DpoTrainer.cs, line 478.
    internal static object Probe2_CreateForProjectLora()
        => DpoTrainer.CreateForProjectLora(null!, null!, "x", null!, null!, null!, null, null, null, null);

    // Probe 3. The recipient of the training is declared internal:
    // 11.DPO/DpoTrainer.cs, lines 190 and 213.
    internal static object Probe3_RecipientCapture()
        => DpoProjectLoraRecipient.Capture(null!, null!, null!, null!);

    // Probe 4. The execution profile is declared internal by its factory:
    // 11.DPO/DpoTrainer.cs, line 134.
    internal static object Probe4_ExecutionProfileCapture()
        => DpoExecutionProfile.Capture(null!, null!);

    // Probe 5. The assembly of the exact material of a pair is declared internal:
    // 11.DPO/Models/DpoExactPairMaterial.cs, line 64.
    internal static object Probe5_CreateExactBatch()
        => DpoExactPairMaterial.CreateBatch(null!, "p", "c", "r", null!);

    // Probe 6. The issuing of the permission to change the weights is declared internal:
    // 11.DPO/DpoMutationAdmissionCapability.cs, line 33.
    internal static object Probe6_IssueMutationCapability()
        => DpoMutationAdmissionCapability.Issue(null!);

}
#endif

// Probe 7 is separated by its own flag, because in the first run it was precisely this probe that gave
// an accessibility error at the TYPE level, and because of it one could not tell whether
// probes 1-6 gave an error. The separation of the flags makes this measurable separately.
#if CLOSURE_PROBE_FORGE
using DPO;

namespace P10101Experiment;

internal static class ClosureProbeForge
{
    // The proof of the issuing is declared by an internal interface that an external
    // assembly cannot implement:
    // 11.DPO/DpoMutationAdmissionCapability.cs, lines 12-15.
    private sealed class ForgedIssuer : IDpoMutationAdmissionIssuer
    {
        public IDisposable AcquireDpoTrainerMutationPermit() => null!;
    }

    internal static object ForgeIssuer() => new ForgedIssuer();
}
#endif
