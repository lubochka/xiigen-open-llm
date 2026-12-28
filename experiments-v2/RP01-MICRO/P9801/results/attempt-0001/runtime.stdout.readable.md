# A readable copy of the output of the run

**Why this file exists.** The original log `runtime.stdout.log` is recorded unreadably:
the host of the experiment printed a Russian text into the standard output without setting the encoding
of the output of the console, therefore the redirected stream got the code page
of the system, and all the Russian letters in it turned into question marks. This is **a defect
of my experimental wrapper, not of the product and not of the data**: all the raw data
are recorded separately, in the explicit encoding UTF-8 without a byte order mark, and are read
correctly. The original log is neither deleted nor changed: the contract of execution of the experiments
forbids deleting raw evidence. A repeated run to correct the log
was not performed: the terminal receipt of the attempt already exists, and it is forbidden to issue
an attempt that took place again.

**How to mend it in the next experiment:** at the beginning of the program, set
`Console.OutputEncoding = System.Text.Encoding.UTF8` or print the final
lines only into files that the program writes itself.

**What exactly the run printed** (the same numbers as in `metrics.json`):

```text
The composition of the data: 21 different pieces, 158 bytes in them in all, the ceiling of the vocabulary 393.
The check of the measuring instrument: FIT.
Arm A: requested 629, actually 336, merges 80.
Arm B: requested 2048, actually 336, merges 80.
The trained states of the arms matched: True.
The exam, tokens: trained 68, without training 482.
The one-byte fallback in the exam: trained 0, without training 482.
Exact reassembly: arm A 20/20, arm B 20/20, the trivial rule 20/20,
without a training at all 0/20.
The training changes the state: A True, B True. Tokenization changes the state: A False, B False.
The correction of the price, arm A: the gluings were 5920 and became 417; the output matched: True.
The full time 0.451 s.
```

The comparison with the original log line by line: the number of lines matches (11), the order
matches, all the numbers are taken from the same run and rechecked against
`metrics.json`, `after.json` and `before.json`. Not one number here is computed
anew or changed.
