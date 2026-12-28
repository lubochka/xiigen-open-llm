# P5K evidence card

## What was checked

The harness read the P5I probe plan, attached the P5H redacted DPO rows, built a redacted surrogate prompt for each check and called the existing `PromptToTaskMachine.Translate(PromptToTaskRequest)`.

## The limit of the proof

This is runtime invocation evidence. It shows that the checks now go through the existing PromptToTask runtime boundary. It does not prove semantic quality, because without a loaded trained state the expected honest answer remains `not_ready`.

## Safety

- Training run: false
- Eval run: false
- Checkpoint/model changed: false
- Semantic quality claimed: false
- Training-ready rows: 0
- Mojibake scan passed in artifact writer: true
