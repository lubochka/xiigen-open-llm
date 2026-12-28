# P6 evidence card

## Evidence

P6 used only 2 P5L rows from the training split to create a baseline/checkpoint candidate for PromptToTask. 4 eval/holdout rows are written to a reserved artifact and were not used for training.

SHA-256 checkpoint: `5483f58c3e3dcaf4938b651cad8aa7faf9ad027142d000cb4f482a96e454cd36`

The candidate was saved and loaded through the existing PromptToTask project code. Semantic quality remains false; source-disjoint evaluation and ablation remain future gates.
