# The conflict of the same input with different targets, described separately

- Input NULL_CHECK: the old lesson requires RETURN, the new lesson requires SAVE.
- Input SAVE: the old lesson requires LOAD, the new lesson requires NULL_CHECK.

Such an input requires a separate setting of the context. Renaming the file, the row or changing the target does not create a new actual input, so the conflict is kept in the report and not corrected by changing the labels.
In the acceptance of memory continuation, conflicting inputs are not taken into the retention anchor: otherwise the price of changing the old answer would mix with the price of the conflict.
