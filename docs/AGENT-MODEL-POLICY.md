# Agent model preference and fallback

Effective: 2026-11-26. This is the user's current replacement for legacy GPT-5.5 Extra High assignments in agent instructions, skills, prompts and future work orders.

## Preferred configurations

- **Astra 6 Extra High**: when the execution host advertises it, use `gpt-6-astra` with `reasoning_effort: "xhigh"`.
- **Opus 5 Extra High**: use it when the Claude/Anthropic execution host actually advertises the corresponding model and reasoning setting. Resolve its exact ID from that host; do not invent an Opus ID or send an unsupported effort value.
- Use the preferred configuration appropriate to the execution host. This ChatGPT collaboration surface advertises `gpt-6-astra`/`xhigh`; it does not advertise an Opus model. This observation is not a claim about availability in another host.

## Already-authorized fallback

If a preferred configuration is unavailable, continue with the best available, authorized model suitable for the assigned role. Prefer a supported model from the same family; otherwise use a suitable model exposed by the current executor. Use `xhigh` where supported, or that provider/model's highest supported equivalent. For example, `gpt-6.2-astra`/`xhigh` is also advertised by this collaboration surface; resolve availability afresh for the actual launch.

The user has authorized this fallback. Model preference alone must not block the task or trigger another permission request. A documented fallback is not an unauthorized downgrade. Do not treat higher-effort names from another provider as valid configuration values without checking its capabilities.

This policy supersedes older fixed-model, no-substitution and downgrade-stop wording for the legacy assignment. Compare runtime metadata with the resolved request, not with a hard-coded historical model name. Keep task-specific roles, independence, budgets and scope; an independent reviewer remains a separate reviewer even if only one model family is available. Existing separate Luna development and explicitly assigned Astra/ultra product-teaching roles are not renamed by this migration. A newer explicit user assignment takes precedence.

## Evidence in the work order and return

Record:
- `preferred_model_label`: Astra 6 Extra High or Opus 5 Extra High;
- `requested_model`: the exact supported ID actually requested;
- `requested_reasoning_effort`: the supported setting actually requested;
- `effective_model` and `effective_reasoning_effort`: observed values, or `UNKNOWN` when the host does not expose them;
- `fallback_reason`: the unavailable preference and selected alternative, or `NONE`.

Verification of a work-order field verifies the request, not the hidden effective runtime model. Preserve historical execution receipts, quoted incidents, evidence file names, source paths and branch names with their original identities.

## ChatGPT collaboration launch

When explicitly selecting a model/effort, this collaboration tool requires `fork_turns: "none"`; provide a self-contained task packet with applicable constraints and source references. Full-history forks inherit the parent configuration and do not accept overrides.

```json
{
  "fork_turns": "none",
  "model": "gpt-6-astra",
  "reasoning_effort": "xhigh"
}
```

This is an available Astra configuration example, not an assertion that every agent or provider uses that ID.
