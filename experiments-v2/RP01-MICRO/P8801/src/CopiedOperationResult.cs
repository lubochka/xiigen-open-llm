// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// EXPERIMENT 88 (host P8801). A verbatim copy of the envelope of an operation result.
// Where it is taken from: C:/Projects/llm_mvp_core/00.Core/OperationResult.cs, lines 6-26.
// The product file is not changed by this experiment.

namespace AgentInfrastructure;

// The common envelope of an answer: a success with a value or a refusal with a human
// message and a machine code.
public sealed class OperationResult<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string ErrorMessage { get; }
    public string ErrorCode { get; }

    private OperationResult(bool ok, T? v, string msg, string code)
        => (IsSuccess, Value, ErrorMessage, ErrorCode) = (ok, v, msg, code);

    public static OperationResult<T> Ok(T value)
        => new(true, value, "", "");

    public static OperationResult<T> Fail(string message, string code = "ERROR")
        => new(false, default, message, code);

    public OperationResult<TNew> MapError<TNew>()
        => OperationResult<TNew>.Fail(ErrorMessage, ErrorCode);
}
