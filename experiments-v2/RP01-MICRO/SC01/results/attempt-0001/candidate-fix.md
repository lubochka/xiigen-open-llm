# A candidate: to count the capacity by the length of the input and not by the full length of a lesson

**What is measured.** On a lesson with a length of 65 at a window of the model of 64 the original behaviour
rejects both pairs with the code `DPO_EXACT_MATERIAL_CAPACITY_EXCEEDED` and makes zero
updates. The arm with a shifted input performs 200 real updates on the same
pairs: only four arrays of the trainable adapters change, the base and the reference
remain frozen bit for bit, the saved state is read back byte for byte.

**What proves that this is not a substitution of the arithmetic.** On the control lesson with a length of 64,
where both arms work, the logarithmic probabilities of all four sides matched
exactly; 224 components of the gradient of the adapters matched with a greatest divergence
of 3·10⁻⁷ at a tolerance of not less than 10⁻⁶; the number of the positions scored is the same, 63;
the gradient of the last scored row is non-zero in both arms. The last target
is not lost at the shift.

**The change.** In the description of an exact pair (`11.DPO/Models/DpoExactPairMaterial.cs`,
the method `Validate`) to replace the condition `SequenceLength > contextLength` by a refusal at
a violation of `SequenceLength >= 2 && SequenceLength - 1 <= contextLength`.
One must not be added to the window: at a call with the limiting value this
will overflow the count. In the training code (`11.DPO/DpoTrainer.cs`), in agreement with this,
to feed into the four passes the input without the last character, keeping the full targets,
the masks and the rule of the summation, and to count the rows of the backward pass from the full
length of the sequence and not from the number of rows of the logits.

**The deteriorations next to it.** The total negative logarithm of the likelihood of the answer of the arm
with the shifted input grew slightly (+0.000151 and +0.000713), the rank of the right digit
of the first row moved one position down. No training of the assigned unit,
two different final digits, happened: zero of two before and zero after.

**What the candidate does not promise.** It removes a refusal and preserves the arithmetic; it does not
show that two hundred updates are enough for the acquisition of the rule, and it does not measure
a transfer to examples that were not shown.

**The decision about a transfer into the product is taken by Luba.** The details are in the neighbouring
[report.ru.md](report.ru.md).
