# Q009 / P08: the saved result and the restoration of S1

4 November 2026. **ROOT_ACCEPTED_SAVED_EVIDENCE_AND_BYTE_REPAIR**, 9/131 accepted, 122 remain. Root accepted the check of /root/experiment_q002: source/state bindings, the rows, the checker and one corruption; this is a worker check plus a parent acceptance. The main result of Q009 is published by root: core `e2c455dd56bd8ce8f0ad0eef706572107d6934db`, planning `5a720971fcd3bcd3b41be2f1fe5a2702fcd97e31`. An addressed LFS refetch confirmed cached/live bytes; a checkout and a native Load were not performed. The next Q010/P09-PRIMARY-01 is not assigned yet; the re-reading by root is not begun.

Only S1.weights.bin is restored with the exact LFS bytes f4dcf691cf2: 320618→320620 bytes. The commit 187b54b8844 deleted CR at the offsets 36124/56972; the program that performed the normalisation is unknown. All 52 previous text files and the optimizer are kept. A static parse: 16 finite arrays, four records of real moments, step 400→404; the 12 frozen ones are unchanged, LoRA896/896 are changed. The RNG is saved with exact UInt64 seeds. This is not a fresh native Load.

The original four SFT updates are confirmed by the source, the receipts and the states. The losses of the steps are computed **before the update over 21 next-token positions**, separately from the NLL of the final character. A delta of the weights by itself does not prove a derivative or an acquired skill.

| Row / kind | Gold | Before → after; A/B; consumer A/B | NLL before → after | Change of the gold margin |
|---|---|---|---|---:|
| T1 / TRAIN | + | + → +; +/+; +/+ | 1.347864 → 1.327626 | +0.029133 |
| T2 / TRAIN | − | + → +; +/+; +/+ | 2.428025 → 2.403050 | +0.026332 |
| E1 / EXAM | + | − → −; −/−; −/− | 3.050160 → 3.049721 | −0.017785 |
| E2 / EXAM | − | − → −; −/−; −/− | 2.547559 → 2.526272 | +0.017504 |

The accuracy is 2/4, TRAIN/EXAM 1/2 each; acquired/lost answers 0. On T1 the probability of gold after the filter is 0.86879754→1 and the support 2→1, the output character is the same as before. On E1 gold is absent among the candidates. The hypothesis of a change of the answer is not confirmed.

PRIMARY made direct Sample; the later consumer receipt contains eight real calls of the generator. Its optimizer_updates/backward zeros are structural; the preservation of the state is confirmed by separate measurements. The current Sampler is already K→p; the current R30 test uses the actual modelLogits but was not started here.

| Historical stage | Training updates / model Forward / physical Sample | Wall, internal / external, s | CPU, ms / peak bytes | Build MSBuild / external, s |
|---|---|---|---|---|
| PRIMARY | 4 /12 /20 | metrics2.599783; status2.734056 /8.212 | 1078.125 /55287808 | 166.76 /172.154 |
| Consumer | 0 structurally /8 /8 | receipt3.729664; status3.884928 /5.299 | not measured | 60.81 /63.567 |
| Resources | 0 structurally /0 /8800 | host1.5096; measurement0.5227 /2.835 | process1218.75; measurement578.125 /40992768 | 90.97 /93.355 |

The original budget of 12 stochastic/component Sample is kept; the physical count adds 8 greedy ones. Consumer brings it to 28; the resource ones, 800 of the warm-up+8000 measurements, are separate. The common donor of 400SFT is a separate preparation. The printed deadlines are not an external stop.

The medians per call: the time in the receipt is given in nanoseconds (ns); below are microseconds (µs = ns / 1000). The growth of the allocation is computed by the medians.

| Row | Allocation A → B, bytes/call | Growth | Sampler A → B, µs/call | B/A |
|---|---:|---:|---:|---:|
| T1 | 10120 → 25936 | +156.28% | 94.25 → 251.85 | 2.672 |
| T2 | 10120 → 25872 | +155.65% | 19.60 → 38.20 | 1.949 |
| E1 | 10120 → 25872 | +155.65% | 22.15 → 47.85 | 2.160 |
| E2 | 10120 → 25872 | +155.65% | 20.60 → 44.30 | 2.150 |

A fall of the time of T1 between the blocks was observed; the cause JIT is not measured. These indicators of the sampler do not determine the full time of an answer.

The saved checker accepted the original package exit0; one substitution of a probability is rejected at PROBABILITY_FROM_LOGITS, exit2. This is a JS projection of ASCII data and not a C# acceptance. Separate callback logits and resource per-call draws/timings are not saved. New build/Train/Forward/Generate/Sample/native Load0. The transfer is HOLD.

The sources: [evidence and the exact commands](codex-evidence.json), [checker](codex-check-saved.mjs), [the original metrics](../attempt-0001/metrics.json), [consumer](../attempt-0001/consumer-completion-0001/receipt.json), [the resources](../attempt-0001/sampler-resource-0001/receipt.json). The source references and the limitations are in the evidence; the old reports are kept.
