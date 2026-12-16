// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Buffers.Binary;
using System.Text;
using AgentInfrastructure;
using TrainingLoop.Optimizers;

/// <summary>
/// Saved supervised-only continuation: the AdamW portable state plus the
/// SupervisedOnly marker. This is not a v3 model manifest and does not carry
/// a DPO dataset, a retry lease, or a new training campaign.
/// </summary>
public sealed class SupervisedOnlyContinuationCheckpoint
{
    // Eight-byte file mark so a weights file cannot be read as this continuation.
    private static readonly byte[] Magic = "XGN-SFT1"u8.ToArray();

    // The only mode this slice stores beside the optimizer moments.
    public const string SupervisedOnlyMode = "SupervisedOnly";

    // Rejection when the stored marker is not supervised-only.
    public const string ModeInvalidCode =
        "SUPERVISED_ONLY_CONTINUATION_MODE_INVALID";

    // Rejection when the continuation bytes or the optimizer payload are unusable.
    public const string CheckpointInvalidCode =
        "SUPERVISED_ONLY_CONTINUATION_CHECKPOINT_INVALID";

    // Rejection when the loaded model has no usable parameter names for the optimizer.
    public const string BindingInvalidCode =
        "SUPERVISED_ONLY_CONTINUATION_BINDING_INVALID";

    private SupervisedOnlyContinuationCheckpoint(
        string mode,
        AdamWPortableState optimizerState)
    {
        // The marker and the portable state stay together for the next open.
        Mode = mode;
        // The optimizer payload is the existing AdamW state, not a second optimizer.
        OptimizerState = optimizerState;
    }

    // SupervisedOnly when this checkpoint was saved by the incremental session.
    public string Mode { get; }

    // First moment, second moment, and step counter saved for the next session.
    public AdamWPortableState OptimizerState { get; }

    // Wraps an already exported AdamW state and stamps the supervised-only marker.
    public static OperationResult<SupervisedOnlyContinuationCheckpoint>
        FromOptimizerState(AdamWPortableState? optimizerState)
    {
        // A missing payload cannot be stored as a continuation.
        if (optimizerState is null)
        {
            return OperationResult<SupervisedOnlyContinuationCheckpoint>.Fail(
                "Supervised-only continuation has no optimizer state.",
                CheckpointInvalidCode);
        }

        // The marker is stored with the state so the next open can require it.
        return OperationResult<SupervisedOnlyContinuationCheckpoint>.Ok(
            new SupervisedOnlyContinuationCheckpoint(
                SupervisedOnlyMode,
                optimizerState));
    }

    // Writes the marker and the AdamW portable bytes into one continuation frame.
    public OperationResult<byte[]> ToBytes()
    {
        // Existing AdamW encoding of the step and the moment values.
        var optimizerBytes = OptimizerState.ToBytes();
        // The mode text is stored beside those bytes, not inside the AdamW format.
        var modeBytes = Encoding.UTF8.GetBytes(Mode);
        // Total length is magic, mode length, mode text, optimizer length, optimizer bytes.
        var totalLength = checked(
            Magic.Length
            + sizeof(int)
            + modeBytes.Length
            + sizeof(int)
            + optimizerBytes.Length);
        // One buffer holds the whole continuation the next open will read.
        var buffer = new byte[totalLength];
        // Write cursor inside that buffer.
        var offset = 0;
        // File mark comes first so a foreign blob fails before any moment is read.
        Magic.CopyTo(buffer, offset);
        // Advance past the file mark.
        offset += Magic.Length;
        // Mode length tells the reader where the marker ends.
        BinaryPrimitives.WriteInt32LittleEndian(
            buffer.AsSpan(offset, sizeof(int)),
            modeBytes.Length);
        // Advance past the mode length.
        offset += sizeof(int);
        // The SupervisedOnly marker itself.
        modeBytes.CopyTo(buffer, offset);
        // Advance past the marker.
        offset += modeBytes.Length;
        // Optimizer length tells the reader where the AdamW payload ends.
        BinaryPrimitives.WriteInt32LittleEndian(
            buffer.AsSpan(offset, sizeof(int)),
            optimizerBytes.Length);
        // Advance past the optimizer length.
        offset += sizeof(int);
        // The portable step and moment values.
        optimizerBytes.CopyTo(buffer, offset);
        // The frame is complete and ready for the next open.
        return OperationResult<byte[]>.Ok(buffer);
    }

    // Reads a continuation frame. A bad marker or a bad AdamW payload is refused
    // here, before any live optimizer is asked to replace its moments.
    public static OperationResult<SupervisedOnlyContinuationCheckpoint> Read(
        ReadOnlySpan<byte> bytes)
    {
        // The shortest legal frame still has a mark and two length fields.
        if (bytes.Length < Magic.Length + sizeof(int) + sizeof(int))
        {
            return OperationResult<SupervisedOnlyContinuationCheckpoint>.Fail(
                "Supervised-only continuation is truncated.",
                CheckpointInvalidCode);
        }

        // The file mark must be this continuation, not a weights file.
        if (!bytes.Slice(0, Magic.Length).SequenceEqual(Magic))
        {
            return OperationResult<SupervisedOnlyContinuationCheckpoint>.Fail(
                "Supervised-only continuation file mark is missing.",
                CheckpointInvalidCode);
        }

        // Cursor starts after the file mark.
        var offset = Magic.Length;
        // Stored length of the mode marker.
        var modeLength = BinaryPrimitives.ReadInt32LittleEndian(
            bytes.Slice(offset, sizeof(int)));
        // Advance past the mode length.
        offset += sizeof(int);
        // A missing, huge, or truncated marker is not a supervised-only continuation.
        if (modeLength <= 0
            || modeLength > 64
            || offset + modeLength + sizeof(int) > bytes.Length)
        {
            return OperationResult<SupervisedOnlyContinuationCheckpoint>.Fail(
                "Supervised-only continuation mode marker is unreadable.",
                CheckpointInvalidCode);
        }

        // The marker text stored beside the optimizer payload.
        var mode = Encoding.UTF8.GetString(bytes.Slice(offset, modeLength));
        // Advance past the marker.
        offset += modeLength;
        // Any other mode is refused before the optimizer bytes are applied.
        if (!string.Equals(mode, SupervisedOnlyMode, StringComparison.Ordinal))
        {
            return OperationResult<SupervisedOnlyContinuationCheckpoint>.Fail(
                $"Continuation mode '{mode}' is not {SupervisedOnlyMode}.",
                ModeInvalidCode);
        }

        // Stored length of the AdamW portable payload.
        var optimizerLength = BinaryPrimitives.ReadInt32LittleEndian(
            bytes.Slice(offset, sizeof(int)));
        // Advance past the optimizer length.
        offset += sizeof(int);
        // The payload must fill the rest of the frame and nothing beyond it.
        if (optimizerLength <= 0 || offset + optimizerLength != bytes.Length)
        {
            return OperationResult<SupervisedOnlyContinuationCheckpoint>.Fail(
                "Supervised-only continuation optimizer payload has the wrong length.",
                CheckpointInvalidCode);
        }

        // AdamW checks the payload, including non-finite moments and a negative
        // second moment, before this method returns a checkpoint at all.
        var optimizerState = AdamWPortableState.Read(
            bytes.Slice(offset, optimizerLength));
        // A refused AdamW payload keeps its own refusal code.
        if (!optimizerState.IsSuccess || optimizerState.Value is null)
        {
            return optimizerState.MapError<SupervisedOnlyContinuationCheckpoint>();
        }

        // Marker and accepted portable state are now one continuation.
        return OperationResult<SupervisedOnlyContinuationCheckpoint>.Ok(
            new SupervisedOnlyContinuationCheckpoint(
                mode,
                optimizerState.Value));
    }
}
