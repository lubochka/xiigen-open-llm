# An untrained initial state and one control of the Student

The actual retained diagnostic finished naturally on 14.10.2026: 84 prompt tokens,
256 generated tokens, `LENGTH_LIMIT`, there is no generation error; 35.59 seconds
by the native summary. Output UTF-8 SHA-256:
`a6515a506f8bd46db1374c486df963c92316c1ff0024205135105bbc43f16e42`.
786 characters are a real untrained output, the quality was not evaluated. The former
config/tokenizer/snapshot/base/LoRA A/B/RNG hashes matched before/after. 36 resource
samples: peak working set 729,247,744 bytes, CPU delta 33,515625 seconds.
This is the observed cost of one call and not a new limit or a proven minimum.

The user's acting instruction of 14.10.2026 cancelled the automatic local Student
wall-clock timeout. `--repeat-retained-control --cold-start-reason <the former reason>`
is permitted for one retained diagnostic: the reader checks the same config/tokenizer, the
owner START reproduces the former snapshot hash before the prediction; the snapshot is not
overwritten. The cancellation is only Ctrl+C/an explicit stop/process shutdown, the resource samples
and the heartbeat continue until the actual end. The marker `repeat-preregistration.json`
forbids an automatic next repeat. The old 30s result below is history.

`--verify-configuration --configuration-sha256 <pinned hash>` only reads the real
reader and checks an ordinary Denied START, without a model inference/artifact write. The public
reader wrapper returns `OperationResult`, the internal server/bootstrap API is kept.
The cold start reason is limited by 512 characters without control chars before file effects.

The initial and retained control now use an initial-only discovery inside START.
Any checkpoint candidate gives `REPOSITORY_OWNED_MODEL_INITIAL_CONTROL_CHECKPOINT_PRESENT`
before the custody preparation and the opening of manifest/DPO/weights. The snapshot is opened only
after a clean initial admission. The ordinary Generate keeps the former load of the accepted
checkpoint. The successful diagnostic above was performed before this guard repair; the new version
is checked by a separate guard probe without a repeated Student prediction.

The tool creates live `config/code-documentation/generation-v1.json` and
`tokenizer.json`, then calls the production reader, the repository-owned START and
`CodeDocumentationStudentGeneration.Generate`. Only
`--initialize-control --cold-start-reason <the acting reason>` is supported.
The config, snapshot and preregistration are opened for a new record without overwriting.
An empty private directory left from the first pre-START ACL error of this same tool
permits a limited restoration of the DACL. The global security/ACL do not change.

The Student uses `ModelConfig.Small`: hidden 512, four layers, 8/2 attention
heads, FFN 1408. The context of 2048 and the actual BPE vocabulary are declared before the prediction.
The canonical BPE is trained only on the exact owner input of the four admitted TRAIN families;
Gold/rubric/DEV/SEALED bodies are not read. This is a preparation of the tokenizer and not a Student
update, a DPO admission or a paid origin of the reference.

The ordinary reader keeps `Denied`. A separate offline control copies the cold-start policy permitted
by the work assignment with a real reason. The optional
`baseInitializationSeed` sets a scoped initialization of the base; null keeps the legacy
global RNG. The LoRA seed authority is independent. The second owner state is created before the
prediction for a check of the exact full-state reproduction, without a second inference.
The owner saves the used snapshot only into a fixed
`.kiro/xiigen-slices/work/results/RP01.03A-initial-control-binding-20261014/private/initial.weights.bin`
through the existing custody boundary and `CreateNew`; the caller does not receive Model/handle.

The decoder: 256 new tokens, temperature 0, top-k 0, top-p 1, seed 20261014, a
maximum of 4096 characters, a verbatim owner input without a prefix. The preparation budget of the original
tokenizer initialization stays 600 seconds; the Student Generate receives no automatic
deadline. The process/whole PC/CPU time are recorded once a second. VRAM, the monetary cost
and the full disk I/O are not measured.

14.10.2026: the actual BPE vocabulary is 629; the four TRAIN prompt lengths 84/100/103/107
with an exact round-trip and a reserve of 256 fit into the context. The full actual checkpoint of
47,899,519 bytes was reproduced with the hash
`a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911`.
One diagnostic reached the deadline and returned `CODE_DOCUMENTATION_GENERATION_CANCELLED`;
the Text and the complete token receipt are absent. Before/after the full weights/base/A/B/RNG matched.
This first attempt was not repeated automatically; later a direct instruction of the user
cancelled the limit and separately permitted one retained diagnostic.

```powershell
dotnet build tools/Rp01StudentControls/Rp01StudentControls.csproj -c Release -m:1 /nodeReuse:false
# Only a new explicitly permitted control; do not repeat the current snapshot after a timeout.
dotnet tools/Rp01StudentControls/bin/Release/net9.0/Rp01StudentControls.dll --initialize-control --cold-start-reason "<the real reason>"
```

The actual receipts and the unchanged preregistration are in the given results
directory. The cancelled TRAIN diagnostic is not an independent exam, a P on the old
code, a useful learning point, an accepted publication or ordinary user adoption.
Teacher/evaluator/CODEX, the optimizer, DPO reserve/consume and publication are not performed.
The full RP01 and the closed consumer/provenance bindings stay open.
