# P86.a: registration before the execution

18 October 2026. Phase EXPERIMENT_EXECUTION. The executor `/root/p86_native_mask_experiment`; requested model `gpt-6-astra`, requested reasoning `ultra`. These are requested parameters, not an independent attestation of the runtime model.

The direct permission passed on by the parent: "It is allowed to move on to launching the experiments and recording the results"; the clarification: "no, all experiments must likewise be checked and executed, and must check and record the results — astra 6 ultra". They change the former research phase for this limited program. This packet is only P86.a, without training, a change of production code or publication.

The snapshot: `7be28a0d24937e3100af8ffa7701518e1022745c`, `codex/dpo-implementation`; before the creation of the folder the result `git status --short` is empty. During the first read-only process preflight no suitable dotnet/python/XIIGen/llm processes were detected. Before the launch the process snapshot is saved again. Not a single process of others is stopped.

The check of the real component: the existing Debug/net9.0 build of DPO, the call of `ComputeTargetLogProbs(..., sumTargets:false)` and `BackwardLogProbs` reflection. The harness is obliged to check the source checksum `DpoTrainer.cs` in the portable PDB and the identity PDB↔DLL. If the check does not pass, the native result is not accepted; the exact error is kept. A is not a rewritten formula. B is an explicitly experimental mathematical comparator, production is not changed. Float64 is a separate simulation of the formula; there is no float64 result of native.

The inputs are saved in `inputs.json` before the execution. Logits of the shape [1,3,3]: `[0.2,-0.4,0.7, -0.3,0.6,0.1, 0.4,0,-0.2]`; IDs `[0,2,1]`. Two predicted positions have the masks `[0.25,1]`, `[0.75,1]`, the binary control `[1,1]`, edge `[0,1]`. The actual mask Tensor has a leading 0. Separate edges: `[0,0]` and sequence length 1 (there is no predicted token). All 9 coordinates enter the numerical check, including the unused third row.

The main function: `S = sum(mask_i * log_softmax(logits_i)[target_i]) / sum(mask_i)`; upstream = 1. A is the real legacy backward; B is `mask_i/sum(mask)`. Beta 0.2 and the reference scores [-1.1,-1.3] are recorded as the context of the future DPO, but in this experiment S is differentiated, and not the full DPO loss. Beta/reference take part neither in A nor in B. This is not a check of a LoRA coordinate or of the optimizer.

Float32: the initial input is rounded into Single; `h=max(1,abs(theta))*{1e-2,3e-3,1e-3}`, tiny=1e-7, abs tolerance=3e-4, rel tolerance=5e-3. For the central difference the actual Single theta+ and theta− are kept, the denominator is their difference. Float64: `{1e-4,3e-5,1e-5}`, tiny=1e-12, abs tolerance=1e-8, rel tolerance=1e-6. A positive coordinate passes at abs<=absTolerance OR rel<=relTolerance. The sign is printed separately, zero is determined by abs<=tiny. Near-zero is not hidden by a relative error.

The stability of the sweep: the spread of the numerical estimates <= absTolerance + relTolerance * maxAbsNumerical. No h or tolerance are selected after the result. For every step numerical, A, B, abs/rel errors and signs are kept. The numbers for all coordinates are kept, not only the lucky ones.

The expectation: the fractional A diverges from the derivative of S; B coincides within the tolerances, the binary and zero-token A/B coincide. All-zero/empty: a desired refusal before the division is checked separately. If native returns zero instead of a refusal, this is recorded as a mismatch with the desired contract, and is not declared a success. B for a zero denominator refuses. In such cases the weighted S is mathematically not defined; a finite difference there does not prove the correctness of the weighted function.

The number of updates=0. A trainable subject domain is absent: this is a check of a component. TRAIN/DEV/TEST, checkpoint/tokenizer/optimizer, model layers and Unit/Flow are not applicable: a model is not created, the forward of a neural network is not called. RAM is Process.WorkingSet64/PeakWorkingSet64 only of the harness process; not the common cost of all processes. VRAM is not applicable, GPU code is not called. Component timing: 100 warmup + 1000 calls of the real backward, including reflection and the creation of the graph, but without building a model. B is a mathematical comparator; an acceleration of the product is not declared by it. The total time build/run separately from the command receipt.

An additional read-only native call `DpoExactPairMaterial.CaptureAndValidate` will check the acceptance of a fractional legacy batch without starting Step, optimizer or admission. This proves only the input of the component; the subject consumer and real training are not proven.

The historical card and the former NOT_RUN are not rewritten. The result will be connected through the daily index and log.
