// The host of experiment one hundred and ten. The common adapter of the trained network's answer.
//
// WHAT THIS IS, IN HUMAN TERMS. This is one and the same answer path of the network for both arms
// of the experiment. It takes the trained weights only for reading, repeats the first layer and
// the cut of negative values exactly as the product Predict does, and the last action,
// the multiplication of the trained projection matrix by the hidden state, it entrusts to the
// product kernel that was passed to it.
//
// THE ONLY DIFFERENCE OF THE ARMS. Arm A receives a reference to
// ExperimentsV2.SimdMatMul.MatVecPlain, arm B to
// ExperimentsV2.SimdMatMul.MatVec. Nothing else changes in this file:
// neither the weights, nor the input, nor the order of the actions, nor the addition of the bias, nor the rule
// of choosing the answer. There are no warm-ups, no repeats and no training steps here.
//
// THE BOUNDARY OF HONESTY. The product Predict adds the bias FIRST and then
// adds the products. The product multiplication kernel has no such input:
// it returns only the product, so the bias is added AFTER it. This is
// another order of adding the same numbers, and its consequence is measured and not
// hidden: the double-precision reference adds the bias in the same way as the adapter,
// and the divergence of the adapter from the native product Predict is computed and
// recorded as a separate line of the evidence.

namespace P11001;

// One answer of the adapter: the full numeric output, the hidden state and the answer of the network.
internal sealed record AdapterRow(
    float[] Logits,    // the full numeric output of the projection with the bias
    float[] Hidden,    // the hidden state after the cut of negative values
    int Argmax);       // the answer of the network: the coordinate of the largest value

// The common answer adapter. One class for both arms.
internal sealed class LearnedProjectionAdapter
{
    private readonly LearnedSnapshot _state;  // the trained weights, only for reading
    private readonly MatrixOpLedger _ledger;  // the single ledger of kernel calls

    public LearnedProjectionAdapter(LearnedSnapshot state, MatrixOpLedger ledger)
    {
        // The snapshot of the trained state is remembered as it is.
        _state = state;
        // The ledger of calls is remembered: each kernel call will go through it.
        _ledger = ledger;
    }

    // The FULL answer of the network to one step of a method: this is exactly the measured window of the arm.
    // The order of the actions and each line here are the same for arms A and B.
    public AdapterRow Predict(string category, string operationName, MatrixVectorOp operation, int token)
    {
        // The first layer and the cut of negative values: a section common to the arms.
        var hidden = Hidden(token);
        // The name of the kernel input: it describes the pair "trained matrix, hidden
        // state of this step" and does NOT depend on which kernel is called.
        // Therefore arms A and B present one and the same inputs to the kernel.
        var inputId = $"learnedW2x{_state.W2Rows}x{_state.W2Cols}-hidden-token-{token}";
        // The multiplication, the bias and the choice of the answer. The time inside the kernel itself is counted
        // by the ledger: it is the only owner of the call of the product kernel.
        return Answer(category, operationName, inputId, operation, hidden);
    }

    // Compute the hidden state for one step of a method.
    // This section is the same for the arms and is moved out separately, so that it can be
    // computed once during the preparation and not included in the measurement window of the arm.
    public float[] Hidden(int token)
    {
        // The embedding of the input step: the table row by the number of the step.
        var emb = new float[_state.EmbedCols];
        for (int j = 0; j < _state.EmbedCols; j++) emb[j] = _state.Embed[token * _state.EmbedCols + j];
        // The hidden state after the first layer and the cut of negative values.
        var hidden = new float[_state.W1Rows];
        // Each neuron of the first layer is computed separately.
        for (int i = 0; i < _state.W1Rows; i++)
        {
            // The accumulator starts from the bias, as in the product Predict.
            float sum = _state.B1[i];
            // The addition goes over all the coordinates of the embedding.
            for (int j = 0; j < _state.W1Cols; j++) sum += _state.W1[i * _state.W1Cols + j] * emb[j];
            // The cut of negative values: a negative value is zeroed.
            hidden[i] = sum > 0 ? sum : 0f;
        }
        return hidden;
    }

    // The answer of the network by the ready hidden state. This is exactly the measured window
    // of the arm: the call of the product kernel, the addition of the bias and the choice of the answer.
    public AdapterRow Answer(string category, string operationName, string inputId,
                             MatrixVectorOp operation, float[] hidden)
    {
        // The multiplication of the trained projection matrix by the hidden state.
        // The call goes through the ledger, in the same way for any arm.
        var projection = _ledger.Invoke(category, operationName, inputId, operation,
                                        _state.W2, hidden, _state.W2Rows, _state.W2Cols);
        // The bias of the projection is added after the multiplication, in the same way for any arm.
        var logits = new float[_state.W2Rows];
        for (int r = 0; r < _state.W2Rows; r++) logits[r] = projection[r] + _state.B2[r];
        // The answer of the network is chosen by the same rule as in the product Predict.
        return new AdapterRow(logits, hidden, ScalarProjectionOracle.ArgmaxOf(logits));
    }
}
