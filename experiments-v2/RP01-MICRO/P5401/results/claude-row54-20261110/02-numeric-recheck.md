# 02. An independent recount of all the numbers

The method: the five JSON evidence files are parsed in Python; every number of the receipt (`status.json`), of the summaries (`metrics.json`, `after.json`, the final fields of `arms.json`, `before.json`) and of the report (`report.md`) is recounted from the raw row-by-row records (`arms.json`: the results by the rows of the panel; `before.json`: the state and the lessons; `after.json`: the results of the probes). Equality to the last digit is considered a match.

**In total: 205 numbers and facts are checked, 203 matched, 2 divergences.** Of the two divergences one is a real inconsistency inside the receipt (below, No. 1), the second is my own false alarm (No. 2), which after the analysis is not a defect.

## The two divergences

1. **Two different durations of one run in the receipt itself.** `elapsed_ms` = 2258 (the stopwatch `Stopwatch`, `Program.cs` lines 200 and 749), while `finished_utc − started_utc` = 08:00:52.0534819 − 08:00:49.6236403 = **2429.8 ms** (`Program.cs` lines 199 and 748). The difference is 171.8 ms. Both quantities are taken in one place of the program, the start timestamp is taken in the same line where the stopwatch is started (199–200), therefore they must agree to within milliseconds. The reason is not established (a jump of the system clock during the run is only an assumption and not evidence). The report (line 129) and `metrics.json` (`всего_мс` = 2258, the ms in all) repeat only the number of the stopwatch. It does not affect the meaning of the row; the parent saw the same picture in the receipt of the neighbouring experiment P5301 (index row 253: "2975 ms by the stopwatch against 3195 ms by the time of the beginning and the end").
2. **The microseconds in the report: 37 984 against 37 983.8 in the summary.** My check "truncation" gave 37 983, but the report writes 37 984: this is a **correct rounding** of 37 983.8; the error was in my hypothesis and not in the report. 130 173 and +92 189 (from 130 173.0 and 92 189.2) are also rounded correctly.

## There is no rigging in favour of a success

- Correctness is a strict equality of strings: `ExactCorrect` of the product answers is recounted as `Answer == Gold` on all four rows (matched: `[false, true, true, true]`); `верно` (correct) in the final answers of arm B as `ответ == эталон` (the answer equals the reference) (matched: four `true`); the text of the copy of arm B equals the reference on all four rows.
- The threshold is not "tailored": the coverage of arm A on the exam is 2/3 = 0.667 < 0.85 → a refusal; that of arm B 3/3 = 1.0 → an assembly; on the edge `e1` arm B has 3/8 = 0.375 < 0.85, the relaxation for repeating phrases requires ≥ 0.50 (`Program.cs` 897–898) → a refusal; I recounted the condition of success `spans>0 && (послабление || покрытие ≥ 0,85)` (the relaxation or the coverage) for all 12 results of the copies: all 12 matched the field `Succeeded`.
- The limit of a constant answer 1 of 4 is recounted as the greatest frequency of a reference among the four (all the references are different): it matched.
- The counters of the calls (10 / 7 / 9) are real counters (`_consumerCalls += 1`, line 1196; `_composerCallsEnumerating/_composerCallsGreedy += 1`, line 871) and not constants; their values are derived from the number of rows in the raw data: 10 = 4 cold + 4 arm A + 2 edges; 7 = 4 copies with the factor switched off + 2 edges + 1 probe of an empty memory (line 363); 9 = 4 arm B + 2 edges + 3 probes (lines 348, 359, 364).
- The only "derived" and not measured number is the final answer of arm B on the rows where the assembly refused (the product answer is taken): the rule is recorded in `arms.json` (`как_получен_итоговый_ответ`, how the final answer is obtained) and in the report (line 143), and I recounted the final answers by this rule: they matched.
- The roundings in the report (µs) go to the nearest value and not to the favourable one.

## The full table of the recount (205 rows)

Designations: OK means matched; XX means a divergence. "Declared" is the value in the receipt/summary/report; "Recount" is my value from the raw data.

| No. | Check | Declared | Recount | Outcome |
|---:|---|---|---|---|
| 1 | status.elapsed_ms against finished−started (ms) | 2258 | 2429.8 | XX (see above) |
| 2 | `metrics.всего_мс` (the ms in all) = status.elapsed_ms | 2258 | 2258 | OK |
| 3 | `обучение_мс` (the ms of training) before = metrics | 100 | 100 | OK |
| 4 | cold: exact answers | 0 | 0 | OK |
| 5 | cold: 4 answers through bootstrap-en_ru | 4 | 4 | OK |
| 6 | cold: all the confidences are 0.5 | 4×0.5 | 4×0.5 | OK |
| 7 | `metrics.точных.холодное` (exact, cold) | 0 | 0 | OK |
| 8 | PhraseMap after the lessons | 3 | 3 | OK |
| 9 | ExactSourceMap after the lessons | 3 | 3 | OK |
| 10 | KnnEntries after the lessons (the report: 9) | 9 | 9 | OK |
| 11 | lessons assigned = examples in the batch | 3 | 3 | OK |
| 12 | trained rows reported | 3 | 3 | OK |
| 13 | the fingerprint before = the fingerprint of the state before the lessons | cfee431c… | cfee431c… | OK |
| 14 | the fingerprint after = the fingerprint of the state after | ae569381… | ae569381… | OK |
| 15 | the fingerprint of the cold state = the fingerprint before the lessons | cfee431c… | cfee431c… | OK |
| 16 | the flag "the fingerprint changed" | true | true | OK |
| 17 | the prefix of the report cfee431c5320 | true | true | OK |
| 18 | the prefix of the report ae569381bf4a | true | true | OK |
| 19 | the flag "the dictionary of words is empty" | true | true (0 records) | OK |
| 20 | the flag "the dictionary of surface forms is empty" | true | true (0 records) | OK |
| 21 | HeldOut of the three lessons | false×3 | false×3 | OK |
| 22 | the ordinal numbers of the phrases | close user=1, user session=2, close=3 | the same | OK |
| 23 | arm A, the product: 3 exact | 3 | 3 | OK |
| 24 | `metrics.точных.A_продукт` (exact, A the product) | 3 | 3 | OK |
| 25 | r1 A: answer/address/confidence/verdict | «закрой пользователя» ("close the user") / …-ordinary-source-knn / 0.99 / TRANSLATED | the same | OK |
| 26 | A: ExactCorrect = (Answer==Gold) | [f,t,t,t] | [f,t,t,t] | OK |
| 27 | A: c1..c3 the address exact-source | 3× | 3× | OK |
| 28–33 | copy A, r1: Coverage=2/3; PhraseTokens=Σ of the spans=2; Covered=Phrase+Word=2; Spans=1; Succeeded=false by the rule; WordFallback=0 | — | — | OK ×6 |
| 34–39 | copy A, c1: 1.0; 2; 2; 1; true; 0 | — | — | OK ×6 |
| 40–45 | copy A, c2: 1.0; 2; 2; 1; true; 0 | — | — | OK ×6 |
| 46–51 | copy A, c3: 1.0; 1; 1; 1; true; 0 | — | — | OK ×6 |
| 52–57 | copy A, e1: 0.25; 2; 2; 1; false; 0 | — | — | OK ×6 |
| 58–63 | copy A, e2: 0.2222; 2; 2; 1; false; 0 | — | — | OK ×6 |
| 64–69 | copy B, r1: 1.0; 3; 3; 2; true; 0 | — | — | OK ×6 |
| 70–75 | copy B, c1: 1.0; 2; 2; 1; true; 0 | — | — | OK ×6 |
| 76–81 | copy B, c2: 1.0; 2; 2; 1; true; 0 | — | — | OK ×6 |
| 82–87 | copy B, c3: 1.0; 1; 1; 1; true; 0 | — | — | OK ×6 |
| 88–93 | copy B, e1: 0.375; 3; 3; 2; false; 0 | — | — | OK ×6 |
| 94–99 | copy B, e2: 0.2222; 2; 2; 1; false; 0 | — | — | OK ×6 |
| 100 | r1 B: the spans | «[0..0] close → закрой; [1..2] user session → сеанс пользователя» ("close", "the user session") | the same | OK |
| 101 | r1 B: the ordinal numbers | [3, 2] | [3, 2] | OK |
| 102 | r1 copy A: the span | «[0..1] close user → закрой пользователя» ("close the user") | the same | OK |
| 103 | r1 copy A: the ordinal number | [1] | [1] | OK |
| 104 | arm B: 4 exact | 4 | 4 | OK |
| 105 | `metrics.точных.B_копия` (exact, B the copy) | 4 | 4 | OK |
| 106 | B: `верно` (correct) = (answer==reference) | [t,t,t,t] | [t,t,t,t] | OK |
| 107 | B: the final answers by the rule "assembly? the text of the copy : the answer of the product" | 4 rows | 4 rows | OK |
| 108 | B: the text of the copy = the reference on all 4 | 4 | 4 | OK |
| 109 | the limit of a constant answer | 1 | 1 | OK |
| 110 | different references | 4 | 4 | OK |
| 111 | rows in the panel (two fields) | 4, 4 | 4, 4 | OK |
| 112–127 | `metrics.покрытие_отдельно_от_правильности` (the coverage separately from the correctness): r1/c1/c2/c3 × (A coverage, B coverage, A correct, B correct) | "2 of 3"/"3 of 3"/false/true; "2 of 2"/"2 of 2"/true/true; …; "1 of 1"/"1 of 1"/true/true | the same | OK ×16 |
| 128–151 | `after.покрытие_и_правильность_раздельно` (the coverage and the correctness separately): r1/c1/c2/c3 × (covered A/B; in all A/B; enumerated B; assembly A/B; the answer and the address of the product A; the answer and the correctness of B) | r1: 2/3, 3/3, 5, f/t, «закрой пользователя» ("close the user")/ordinary-knn, «закрой сеанс пользователя» ("close the user session")/true; c1: 2/2, 3, t/t, exact-source; c2: 2/2, 2; c3: 1/1, 2 | the same | OK ×24 |
| 152–163 | the edges e1/e2 × (words = SourceTokenCount = len(split); enumeration allowed = (words≤8); covered A/B; enumerated/fallback; the route and the answer of the product; reference = null) | e1: 8, true, 2/3, 5/false, bootstrap-en_ru, null; e2: 9, false, 2/2, 0/true, bootstrap-en_ru, null | the same | OK ×12 |
| 164 | lines of refusals | 12 | 12 | OK |
| 165 | greedy: the refusals "below the threshold" | e1, e2, r1 | e1, e2, r1 | OK |
| 166 | enumeration: the refusals "below the threshold" | e1, e2 | e1, e2 | OK |
| 167 | the table of the refusals = the field RefusalKind of the raw rows (12 triples) | — | — | OK |
| 168 | enumerated per row, metrics = raw | r1 5, c1 3, c2 2, c3 2, e1 5, e2 0 | the same | OK |
| 169 | the list of the report "5, 3, 2, 2, 5 and 0" | — | — | OK |
| 170 | the limit 256 / 8 words | 256, 8 | 256, 8 | OK |
| 171 | the limit is not reached anywhere | true | true | OK |
| 172 | a fallback to the greedy choice only on e2 | [e2] | [e2] | OK |
| 173 | e2: the copies A and B are identical in 11 fields | — | — | OK |
| 174 | the plan of the readings 16 = 4+4+4+2·2 | 16 | 16 | OK |
| 175 | the excess = the fact − the plan | 10 | 10 | OK |
| 176 | the fact 26 = 10+7+9 | 26 | 26 | OK |
| 177 | status: consumer/greedy/enum/train = metrics | 10/7/9/3 | 10/7/9/3 | OK |
| 178 | the consumer 10 from the raw rows (4+4+2) | 10 | 10 | OK |
| 179 | the greedy copy 7 from the raw ones (4+2) + 1 probe | 7 | 7 | OK |
| 180 | the copy with the enumeration 9 from the raw ones (4+2) + 3 probes | 9 | 9 | OK |
| 181 | the breakdown of metrics adds up to 26 | 26 | 26 | OK |
| 182 | the table of the excess in the report 4+2+4 = 10 | 10 | 10 | OK |
| 183 | µs A = ticks/10 | 37983.8 | 37983.8 | OK |
| 184 | µs B = ticks/10 | 130173 | 130173 | OK |
| 185 | bytes B−A | 14536 | 14536 | OK |
| 186 | µs B−A | 92189.2 | 92189.2 | OK |
| 187 | the report, µs at truncation | 37 984 / 130 173 / 92 189 | 37 983 / 130 173 / 92 189 | XX (my false alarm) |
| 188 | the report, µs at rounding | 37 984 / 130 173 / 92 189 | 37 984 / 130 173 / 92 189 | OK |
| 189 | the report, bytes 19 336 / 33 872 / +14 536 | — | — | OK |
| 190 | the peak 47 MB / the training 100 ms / 2258 ms in all | — | — | OK |
| 191 | probe 1: the coverage 3 → 2 | 3, 2 | 3, 2 | OK |
| 192 | probe 1: the result 2 of 3, a refusal, 3 enumerated | — | — | OK |
| 193 | probe 1: "was" = the coverage of r1 of arm B | 3 | 3 | OK |
| 194 | probe 2: the answer | «закрой СЕАНСЗАМЕНА» ("close SESSIONREPLACEMENT") | the same | OK |
| 195 | probe 3: both readers refused | false, false | false, false | OK |
| 196 | all the probes fell + "as a whole" | true ×4 | true ×4 | OK |
| 197 | the control of the fidelity of the copy: 6 rows, all matched | 6, true | 6, true | OK |
| 198 | the control of the fidelity: the predicted routes by rows | r1/e1/e2 "further along the chain", c1..c3 "the exact memory" | the same | OK |
| 199 | the control of the fidelity: Matches is recounted from the address of the product and the text | 6× true | 6× true | OK |
| 200 | the control of the fidelity: the predicted text = the observed one on c1..c3 | 3 | 3 | OK |
| 201 | acquired 1 / lost 0 | 1, 0 | 1, 0 | OK |
| 202 | acquired/lost recounted by rows | [r1], [] | [r1], [] | OK |
| 203 | ten controls are true, 3 training checks | — | — | OK |
| 204 | problems is empty in status and metrics | [], [] | [], [] | OK |
| 205 | the training history | «p54-lessons: строк 3, точность 0.0000 -> 0.0000» (the number of rows and the accuracy before and after) | the same | OK |

An explanation of row 10: nine records of the associative memory with three lessons are the observed content of `KnnEntries` in `before.json` (every lesson is present under three signatures: twice `SVO` and once `SVO|NOUN…`); the number 9 in the report (line 7) is a retelling of this fact and not an error.

An explanation of row 205: the product's own measure of how well it is trained ("accuracy 0.0000 -> 0.0000") is counted on the held-out examples of the batch, and there are none (`HeldOut=false` on all three lessons), therefore the product itself measured nothing about the acquired skill; the only evidence of generalisation is the experiment's own panel (file 05).
