// An immutable training example for the isolated copies of ReplayBuffer.
// It repeats 14.ContinuousLearning/Core/Core.cs:13–19 without new logic:
// the experiment needs only the same record shape and not the whole product module.
namespace N63R.Contracts;

public sealed record TrainingExample(
    string Prompt,              // the original query
    string Response,            // the answer saved at the moment of capture
    string Domain,              // the canonical domain: CODE_Q / BUG
    double Weight,              // the importance of the example; in the experiment always 1
    DateTimeOffset CapturedAt,  // the moment of capture from the fixture
    string? SourceId = null);   // the provenance of the example; here simulation:n63:<ID>
