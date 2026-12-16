# CodeDocBatchRunner repository-owned DPO handoff

`CodeDocBatchRunner` trains/evaluates the CodeDocumentation router and can also
materialize rich repository-owned DPO pairs under `training-data/dpo`.

Basic DPO-only mode:

```powershell
dotnet run --project experiments-v2\CODE-DOC-BATCH-RUNNER\runner\CodeDocBatchRunner\CodeDocBatchRunner.csproj -- `
  --train C:\datasets\TRAIN-PAIRS.jsonl `
  --heldout C:\datasets\HELDOUT-ROWS.jsonl `
  --repository-root C:\Projects\llm_mvp_core `
  --documentation-domain Angular `
  --dataset-version v7
```

With ModelServer publication:

```powershell
dotnet run --project experiments-v2\CODE-DOC-BATCH-RUNNER\runner\CodeDocBatchRunner\CodeDocBatchRunner.csproj -- `
  --train C:\datasets\TRAIN-PAIRS.jsonl `
  --heldout C:\datasets\HELDOUT-ROWS.jsonl `
  --repository-root C:\Projects\llm_mvp_core `
  --documentation-domain Angular `
  --dataset-version v7 `
  --model-server-base-uri http://127.0.0.1:5055
```

The runner posts to ModelServer only after a successful repository-owned DPO
receipt exists. Without `--model-server-base-uri`, it stays in DPO-only mode and
does not claim a checkpoint.

`--model-server-base-uri` is a local internal training door, not a remote API
target. The CLI accepts only `http`/`https` loopback roots such as
`http://127.0.0.1:5055`, `https://localhost:5055/` or `http://[::1]:5055/`.
Remote hosts, userinfo, non-root paths, query strings and fragments are rejected
before the batch run starts.

The synchronous ModelServer bridge waits for a final publication contract. Its
default timeout is six hours (`21600` seconds) and the maximum accepted timeout
is twenty-four hours (`86400` seconds). The owned HTTP transport disables
`HttpClient`'s separate timeout so the explicit linked cancellation token is the
only timeout source. If the caller times out or cancels while ModelServer is
already training, the server may have crossed a durable mutation boundary; the
runner still reports failure and makes no checkpoint claim unless it receives
and validates the final response.

The CLI request intentionally sends only the narrow bridge DTO: domain slug,
design-pattern slug, dataset version, training run id, routing-run evidence and
provenance refs. Repository root, model config, tokenizer, LoRA config,
compatibility hashes, cold-start policy, DPO step count, broker/lease identity
and absolute filesystem paths are server-owned and never belong in the CLI JSON.

SQL now has an explicit deterministic positive proof for this bridge. The fake
test path runs the CLI with `--documentation-domain SQL`, verifies the request
domain `sql-code-documentation`, binds it to the sealed DPO manifest
`training-data/dpo/sql-code-documentation/ilearning-unit/v7/manifest.json`, and
accepts success only when ModelServer reports
`training-artifacts/models/sql-code-documentation/ilearning-unit/code-documentation-llm/v1/checkpoints/000002/weights.bin`
beside the matching `manifest.json`. This is not a real teacher run, not real
DPO training and not real model weights; it is a fake-tested domain-custody
guard for the CLI/client publication contract. Paths under `training-artifacts`
remain Git-visible.

On successful publication the report and stdout list, in Russian, the DPO
manifest path/hash/pair count plus the parent step, new step, repository-relative
`weights.bin` and repository-relative `manifest.json`. If ModelServer is
unavailable, times out, rejects the request, returns mismatched DPO evidence, or
returns rooted paths such as `C:\...`, `\\server\...` or `/...`, the runner exits
1 and writes a failure report with no model checkpoint claim.
