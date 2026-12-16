// The host of experiment one hundred and ten. Reading the trained state of the native network.
//
// WHY THIS FILE EXISTS. The passport of the experiment requires feeding into the two implementations
// of the multiplication ONE AND THE SAME actually trained projection matrix. In the product
// code this matrix is closed (the private field `_w2` of the class ProbeNeuralNetwork), and
// the native answer of the network is computed by the private method `Predict`. Therefore the trained
// state is read through reflection, only for reading, not a single field is
// written. The product file does not change by a single character: it is
// included into the experiment with exactly the same bytes, see Experiment.csproj.
//
// WHY NOT A COPY OF THE CLASS. A copy would require a separate proof that
// the arithmetic of the training in it matches the product one. Reflection removes this
// question: the training is performed by literally the product method TrainStep.

using System.Reflection;
using ExperimentsV2;

namespace P11001;

// Access to the closed state of the product network. Only reading.
internal sealed class LearnedStateReader
{
    // The description of the private field or method that the experiment must find.
    private static readonly BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

    private readonly ProbeNeuralNetwork _network; // the trainable network itself
    private readonly FieldInfo _embed;            // the embedding table, 22 by 32
    private readonly FieldInfo _w1;               // the weights of the first layer, 32 by 32
    private readonly FieldInfo _b1;               // the biases of the first layer, 32
    private readonly FieldInfo _w2;               // the weights of the second layer (the projection), 22 by 32
    private readonly FieldInfo _b2;               // the biases of the second layer, 22
    private readonly MethodInfo _predict;         // the native private answer of the network

    public LearnedStateReader(ProbeNeuralNetwork network)
    {
        // The network is remembered as it is: the owner of the state is not replaced.
        _network = network;
        // Each needed private field is looked up by its exact name from the product file.
        _embed = Find("_embed");
        _w1 = Find("_w1");
        _b1 = Find("_b1");
        _w2 = Find("_w2");
        _b2 = Find("_b2");
        // The native private answer method is looked up by its name and one integer input.
        _predict = typeof(ProbeNeuralNetwork).GetMethod("Predict", Hidden, new[] { typeof(int) })
                   ?? throw new MissingMemberException("В продуктовом классе ProbeNeuralNetwork нет закрытого метода Predict(int).");
    }

    // Find a private field or honestly fail with the exact name that is missing.
    private static FieldInfo Find(string name) =>
        typeof(ProbeNeuralNetwork).GetField(name, Hidden)
        ?? throw new MissingFieldException($"В продуктовом классе ProbeNeuralNetwork нет закрытого поля {name}.");

    // The native answer of the network: it is precisely the private product method that is called.
    public int NativePredict(int token) => (int)_predict.Invoke(_network, new object[] { token })!;

    // Take a copy of a two-dimensional table of weights in flat form, row by row.
    // The flat form is needed because the product multiplication kernel accepts
    // precisely a one-dimensional array with row-major storage: matrix[row * cols + col].
    private static float[] FlattenRowMajor(float[,] source, out int rows, out int cols)
    {
        // The dimensions are taken from the table itself and are not set by hand.
        rows = source.GetLength(0);
        cols = source.GetLength(1);
        // A flat array of the needed size.
        var flat = new float[rows * cols];
        // The rows are carried over in order, and inside a row the columns are carried over in order.
        for (int row = 0; row < rows; row++)
            for (int col = 0; col < cols; col++)
                flat[row * cols + col] = source[row, col];
        return flat;
    }

    // Take a copy of a one-dimensional set of weights.
    private static float[] Copy(float[] source) => (float[])source.Clone();

    // A snapshot of the whole trained state, only for reading.
    public LearnedSnapshot Snapshot()
    {
        // The embedding table is carried over into flat form.
        var embed = FlattenRowMajor((float[,])_embed.GetValue(_network)!, out int embedRows, out int embedCols);
        // The weights of the first layer are carried over into flat form.
        var w1 = FlattenRowMajor((float[,])_w1.GetValue(_network)!, out int w1Rows, out int w1Cols);
        // The weights of the second layer are exactly the projection under check.
        var w2 = FlattenRowMajor((float[,])_w2.GetValue(_network)!, out int w2Rows, out int w2Cols);
        // The biases are copied as they are.
        var b1 = Copy((float[])_b1.GetValue(_network)!);
        var b2 = Copy((float[])_b2.GetValue(_network)!);
        return new LearnedSnapshot(embed, embedRows, embedCols, w1, w1Rows, w1Cols, b1, w2, w2Rows, w2Cols, b2);
    }

    // The fingerprint of the LIVE state of the network: it is needed to prove that arms A and B
    // changed nothing in the trainable weights.
    public string LiveFingerprint()
    {
        // The snapshot is taken anew straight from the fields of the network.
        var snapshot = Snapshot();
        // The fingerprint is computed over all five families of weights in one order.
        return Evidence.Fingerprint(snapshot.Embed, snapshot.W1, snapshot.B1, snapshot.W2, snapshot.B2);
    }
}

// The snapshot of the trained state: the five families of weights and their shapes.
internal sealed record LearnedSnapshot(
    float[] Embed, int EmbedRows, int EmbedCols,   // the embedding table and its shape
    float[] W1, int W1Rows, int W1Cols,            // the weights of the first layer and their shape
    float[] B1,                                     // the biases of the first layer
    float[] W2, int W2Rows, int W2Cols,            // the projection under check and its shape
    float[] B2)                                     // the biases of the projection
{
    // The fingerprint of the projection under check only: it is precisely it that is fed into the two multiplication kernels.
    public string ProjectionFingerprint => Evidence.Fingerprint(W2);
    // The fingerprint of the whole state.
    public string FullFingerprint => Evidence.Fingerprint(Embed, W1, B1, W2, B2);
}
