# A readable copy of the output of the run

**Why this file exists.** The original journal `runtime.stdout.log` is recorded unreadably:
the host of the experiment printed a Russian text into the standard output without setting the encoding
of the output of the console, therefore the redirected stream got the code page
of the system, and all the Russian letters in it turned into question marks. This is **a defect
of my experimental shell and not of the product and not of the data**: all the raw data
are recorded separately, in the explicit encoding UTF-8 without a byte order mark, and are read
rightly. The original journal is neither deleted nor changed: the contract of execution of the experiments
forbids deleting raw evidence. A repeated run for the correction of the journal
was not performed: the terminal receipt of the attempt already exists, and it is forbidden to issue
an attempt that took place again.

**How to mend it in the next experiment:** at the beginning of the program to set
`Console.OutputEncoding = System.Text.Encoding.UTF8` or to print the final
lines only into files by one's own writing.

**What exactly the run printed** (the same numbers as in `metrics.json`):

```text
The composition of the data: 21 different pieces, 158 bytes in them in all, the ceiling of the vocabulary 393.
The check of the measuring instrument: FIT.
Arm A: requested 629, actually 336, merges 80.
Arm B: requested 2048, actually 336, merges 80.
The trained states of the arms matched: True.
The examination, tokens: trained 68, without a training 482.
The one-byte fallback in the examination: trained 0, without a training 482.
The exact assembly back: arm A 20/20, arm B 20/20, the trivial rule 20/20,
without a training at all 0/20.
The training changes the state: A True, B True. The parsing changes the state: A False, B False.
The correction of the price, arm A: there were 5920 gluings, there became 417; the output matched: True.
The full time 0.451 s.
```

The comparison with the original journal line by line: the number of lines matches (11), the order
matches, all the numbers are taken from the same run and rechecked by
`metrics.json`, `after.json` and `before.json`. Not one number here is computed
anew or changed.
