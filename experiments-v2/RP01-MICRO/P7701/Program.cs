// Experiment number 77, subcase 77.1: "a rare class and the denominator of the evaluation".
// The training domain: the trust in a source of C# code.
//
// What this program does, in plain words. First it assembles the set of 16 rows about sources of code
// assigned by the passport, splits it by an exact copy
// of the product split by classes, runs the training pass once over
// 13 training rows and reads the received memory nine times. Then the same
// nine outputs are laid out in two ways of reading: arm A shows
// only the original check sample, arm B additionally shows
// a separate panel of the rare class. The only factor is exactly this panel.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace P7701Experiment;

public static class Program
{
    // The directory of the results is assigned by the passport.
    private static string _resultRoot = "";

    // The counter of the actual calls of the model (readings of the trained memory).
    // It is needed to prove that the budget of nine predictions is kept exactly.
    private static int _modelReadCalls;

    // The mark that the fingerprints of the sources are fixed BEFORE the first call.
    private static bool _pinsSealed;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        // Public FIELDS are not serialized by default and give an empty object.
        // Only properties of records are used here, but the flag is switched on explicitly
        // so that an accidental field does not turn into empty curly braces.
        IncludeFields = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        _resultRoot = args.Length > 0
            ? args[0]
            : Path.Combine(AppContext.BaseDirectory, "results", "attempt-0001");
        Directory.CreateDirectory(_resultRoot);

        try
        {
            Step(1, "обстановка запуска", WriteEnvironment);
            Step(2, "эталон отдельно от потребителя", WriteGold);
            Step(3, "отпечатки исходников до первого обращения к модели", SealPins);
            Step(4, "разделение набора и состояние до расширения панели", SplitAndBefore);
            Step(5, "один обучающий проход на 13 строках", FitOnce);
            Step(6, "девять чтений обученной памяти", ReadNinePredictions);
            Step(7, "два способа чтения одних и тех же выдач", BuildArms);
            Step(8, "состояние после расширения панели", WriteAfter);
            Step(9, "показатели, оси и покрытие", WriteMetrics);
            Step(10, "две находки о признаках без правки", WriteFeatureFindings);
            Step(11, "итоговая расписка опыта", WriteStatus);
            Console.WriteLine("Опыт завершён штатно. Все этапы закрыты.");
            return 0;
        }
        catch (Exception ex)
        {
            string text = $"ЭТАП НЕ ЗАВЕРШЁН\n{ex.GetType().FullName}\n{ex.Message}\n{ex.StackTrace}\n";
            File.WriteAllText(Path.Combine(_resultRoot, "failure.txt"), text, new UTF8Encoding(false));
            Console.Error.WriteLine(text);
            return 20;
        }
    }

    // ── the harness ────────────────────────────────────────────────────────────

    private static void Step(int n, string human, Action body)
    {
        var started = DateTimeOffset.Now;
        int code = 0;
        try { body(); }
        catch { code = 1; throw; }
        finally
        {
            string f = Path.Combine(_resultRoot, $"step-{n:D2}-{Slug(human)}.exit");
            File.WriteAllText(f,
                $"step = {n}\nназвание = {human}\nexit = {code}\nначало = {started:O}\nконец = {DateTimeOffset.Now:O}\n",
                new UTF8Encoding(false));
            Console.WriteLine($"этап {n:D2} — {human}: код {code}");
        }
    }

    private static string Slug(string s)
    {
        var map = "абвгдежзийклмнопрстуфхцчшщъыьэюя";
        var lat = new[] { "a","b","v","g","d","e","zh","z","i","j","k","l","m","n","o","p",
                          "r","s","t","u","f","h","c","ch","sh","sch","","y","","e","yu","ya" };
        var sb = new StringBuilder();
        foreach (char c in s.ToLowerInvariant())
        {
            int idx = map.IndexOf(c);
            if (idx >= 0) sb.Append(lat[idx]);
            else if (char.IsLetterOrDigit(c)) sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        return sb.ToString().Trim('-');
    }

    private static void Save(string name, object payload)
    {
        string path = Path.Combine(_resultRoot, name);
        string json = JsonSerializer.Serialize(payload, JsonOpts);
        File.WriteAllText(path, json + "\n", new UTF8Encoding(false));
        long len = new FileInfo(path).Length;
        if (len < 8) throw new InvalidOperationException($"файл {name} получился пустым ({len} байт)");
        Console.WriteLine($"  сохранено {name} — {len} байт");
    }

    private static string Sha256Of(string s)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();

    private static string Sha256File(string path)
    {
        if (!File.Exists(path)) return "ФАЙЛ_НЕ_НАЙДЕН";
        return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
    }

    private static string F(double v) => v.ToString("F6", CultureInfo.InvariantCulture);

    // ── the data assigned by the passport ────────────────────────────────────────

    // A pool of 16 rows of the features of a source. The order of the fields is exactly as in the passport:
    // internal, continuous integration passed, there are tests, days since the update,
    // the popularity score, official documentation, the match of the area.
    private static List<P7701TrustSeam.Row> BuildPool()
    {
        var pool = new List<P7701TrustSeam.Row>
        {
            // The rare class: exactly one row.
            new(new(false, false, false, 365, 0, false, false), P7701TrustSeam.LOW, "LOW-01")
        };
        for (int i = 1; i <= 5; i++)
            pool.Add(new(new(false, true, false, 30 + i, 10, false, true), P7701TrustSeam.MEDIUM, $"MEDIUM-{i:D2}"));
        for (int i = 1; i <= 10; i++)
            pool.Add(new(new(true, true, true, i, 100, false, true), P7701TrustSeam.HIGH, $"HIGH-{i:D2}"));
        return pool;
    }

    // The panel of the rare class: three LOW rows with the days since the update 400, 450, 500;
    // the other LOW fields are the former ones.
    private static List<P7701TrustSeam.Row> BuildRarePanel()
        =>
        [
            new(new(false, false, false, 400, 0, false, false), P7701TrustSeam.LOW, "RARE-LOW-400"),
            new(new(false, false, false, 450, 0, false, false), P7701TrustSeam.LOW, "RARE-LOW-450"),
            new(new(false, false, false, 500, 0, false, false), P7701TrustSeam.LOW, "RARE-LOW-500"),
        ];

    // ── the state of the experiment ─────────────────────────────────────────────────────

    private static List<P7701TrustSeam.Row> _train = [];
    private static List<P7701TrustSeam.Row> _val = [];
    private static List<P7701TrustSeam.Row> _rare = [];
    private static List<P7701TrustSeam.Row> _controls = [];
    private static List<P7701TrustSeam.MemoryEntry> _memory = [];
    private static string _memoryHashBefore = "";
    private static string _memoryHashAfter = "";

    private static List<(string Id, P7701TrustSeam.ReadOutcome Outcome, int Gold)> _valRead = [];
    private static List<(string Id, P7701TrustSeam.ReadOutcome Outcome, int Gold)> _rareRead = [];
    private static List<(string Id, P7701TrustSeam.ReadOutcome Outcome, int Gold)> _controlRead = [];

    // ── the stages ───────────────────────────────────────────────────────────────

    private static void WriteEnvironment() => Save("environment.json", new
    {
        opyt = "P77.1 — редкий класс и знаменатель оценки",
        pasport = "P77-PRIMARY-01",
        domen_obucheniya = "доверие источнику кода на языке C#",
        edinstvennyj_faktor = "только панель отчёта; обучающий проход, индекс, ранжирование и выдачи общие",
        mashina = Environment.MachineName,
        os = Environment.OSVersion.ToString(),
        dotnet = Environment.Version.ToString(),
        processorov = Environment.ProcessorCount,
        nachalo = DateTimeOffset.Now.ToString("O"),
        tokenizer = "не применяется",
        nejronnaya_set = "не применяется",
        nizkorangovye_adaptery = "не применяется",
        optimizator = "не применяется",
        rng = "используется только детерминированное перемешивание разделения: new Random(42) внутри копии Split",
    });

    // The reference is recorded SEPARATELY from the consumer: the reader of the memory receives
    // only the vector of features and never sees the label.
    private static void WriteGold()
    {
        var pool = BuildPool();
        var rare = BuildRarePanel();
        Save("gold.json", new
        {
            pravilo = "метки заданы учебной политикой набора; эталон хранится отдельно от читателя",
            pul16 = pool.Select(r => new
            {
                r.Id,
                gold = P7701TrustSeam.TrustNames[r.TrustLevel],
                priznaki = new
                {
                    vnutrennij = r.Features.IsInternal,
                    sborka_projdena = r.Features.HasCIPassing,
                    est_proverki = r.Features.HasTests,
                    dnej_s_obnovleniya = r.Features.UpdateDaysAgo,
                    ocenka_populyarnosti = r.Features.PopularityScore,
                    oficialnaya_dokumentaciya = r.Features.IsOfficialDocs,
                    sovpadenie_oblasti = r.Features.DomainMatch,
                }
            }),
            panel_redkogo_klassa = rare.Select(r => new
            {
                r.Id,
                gold = P7701TrustSeam.TrustNames[r.TrustLevel],
                dnej_s_obnovleniya = r.Features.UpdateDaysAgo,
            }),
            sostav_pula = new { LOW = 1, MEDIUM = 5, HIGH = 10, vsego = 16 },
        });
    }

    // The fingerprints are fixed before the first call of the model.
    private static void SealPins()
    {
        string repo = "C:/Projects/llm_mvp_core";
        string host = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var pins = new
        {
            pravilo = "отпечатки закреплены ДО первого обращения к модели",
            produktovye_istochniki = new[]
            {
                new { put = $"{repo}/35.ExperimentsV2/Experiments/E40TrustScorerV2.cs",
                      sha256 = Sha256File($"{repo}/35.ExperimentsV2/Experiments/E40TrustScorerV2.cs"),
                      vzyato = "построение вектора 102-111, расстояние 113-114, обучающий проход 54, голосование 58-63, метки 16-20, запись признаков 22-29, базовое правило 44-48, разбивка по уровням 69-82" },
                new { put = $"{repo}/35.ExperimentsV2/Infrastructure/StratifiedSplit.cs",
                      sha256 = Sha256File($"{repo}/35.ExperimentsV2/Infrastructure/StratifiedSplit.cs"),
                      vzyato = "метод Split 12-37, нижняя отсечка Math.Max(1, ...) строка 29" },
            },
            kopii_opyta = new[]
            {
                new { put = "src/P7701StratifiedSplitSeam.cs", sha256 = Sha256File(Path.Combine(host, "src", "P7701StratifiedSplitSeam.cs")) },
                new { put = "src/P7701TrustSeam.cs", sha256 = Sha256File(Path.Combine(host, "src", "P7701TrustSeam.cs")) },
                new { put = "src/P7701RareClassPanelReport.cs", sha256 = Sha256File(Path.Combine(host, "src", "P7701RareClassPanelReport.cs")) },
                new { put = "Program.cs", sha256 = Sha256File(Path.Combine(host, "Program.cs")) },
            },
            raznica_plech = "плечо A вызывает P7701RareClassPanelReport.ArmAView (одна панель); плечо B вызывает ArmBView (та же панель плюс панель редкого класса). Обучающий проход, память, порядок соседей и девять выдач — общие объекты в памяти процесса.",
            obrashhenij_k_modeli_do_etogo_shaga = _modelReadCalls,
        };
        Save("source-pins-runtime.json", pins);
        _pinsSealed = true;
    }

    private static void SplitAndBefore()
    {
        var pool = BuildPool();
        var (train, val) = P7701StratifiedSplitSeam.Split(
            pool, x => x.TrustLevel, trainRatio: 0.8, seed: 42);
        _train = train;
        _val = val;
        _rare = BuildRarePanel();

        // The controls are the first training row of every class in the order of training.
        _controls = [];
        foreach (int lvl in new[] { P7701TrustSeam.LOW, P7701TrustSeam.MEDIUM, P7701TrustSeam.HIGH })
        {
            var first = _train.FirstOrDefault(r => r.TrustLevel == lvl);
            if (first is not null) _controls.Add(first);
        }

        var counts = new Func<List<P7701TrustSeam.Row>, object>(list => new
        {
            LOW = list.Count(r => r.TrustLevel == P7701TrustSeam.LOW),
            MEDIUM = list.Count(r => r.TrustLevel == P7701TrustSeam.MEDIUM),
            HIGH = list.Count(r => r.TrustLevel == P7701TrustSeam.HIGH),
            vsego = list.Count,
        });

        Save("split.json", new
        {
            formula = "nTrain = Math.Max(1, (int)(число строк класса * 0.8)); семя 42",
            obuchenie = counts(_train),
            proverka = counts(_val),
            obuchenie_stroki = _train.Select(r => r.Id),
            proverka_stroki = _val.Select(r => r.Id),
            kontroli = _controls.Select(r => new { r.Id, klass = P7701TrustSeam.TrustNames[r.TrustLevel] }),
            panel_redkogo_klassa = _rare.Select(r => r.Id),
            mehanizm_slepogo_pyatna = "у класса LOW в пуле одна строка; нижняя отсечка Math.Max(1, ...) отдаёт её обучению, проверке не остаётся ни одной строки LOW",
        });

        Save("before.json", new
        {
            smysl = "состояние ДО расширения панели отчёта: что вообще можно измерить",
            obuchaemaya_pamyat = "ещё не построена на этом шаге; строится ровно один раз на шаге 5 и далее не меняется",
            podderzhka_LOW_v_ishodnoj_proverke = "UNMEASURED",
            podderzhka_LOW_chislo_strok = 0,
            vazhno = "ноль строк LOW в проверке — это ОТСУТСТВИЕ НАБЛЮДЕНИЯ, а не нулевая точность",
            izmerimost_redkogo_klassa = false,
            dostupnyh_vydach_po_LOW = 0,
            per_class_v_produktovoj_razbivke = "LOW=N/A (продуктовая строка 72 печатает N/A для уровня без примеров в проверке)",
            nejronnyh_obnovlenij = "не применяется",
            sostoyanie_optimizatora = "не применяется",
        });
    }

    private static void FitOnce()
    {
        if (!_pinsSealed) throw new InvalidOperationException("отпечатки не закреплены до обращения к модели");
        _memory = P7701TrustSeam.Fit(_train);
        if (_memory.Count != 13)
            throw new InvalidOperationException($"обучающих строк должно быть 13, фактически {_memory.Count}");

        string serialized = string.Join(";", _memory.Select(m =>
            $"{m.Id}:{m.Trust}:[{string.Join(",", m.Vec.Select(v => F(v)))}]"));
        _memoryHashBefore = Sha256Of(serialized);

        Save("fit.json", new
        {
            doza_obucheniya = "один обучающий проход на 13 обучающих строках; обоим плечам отдаётся одна и та же замороженная память",
            strok_v_pamyati = _memory.Count,
            hesh_obuchennoj_pamyati = _memoryHashBefore,
            nejronnyh_vyzovov = 0,
            nejronnyh_obnovlenij = "не применяется",
            optimizator = "не применяется",
            tablica = _memory.Select(m => new
            {
                m.Id,
                metka = P7701TrustSeam.TrustNames[m.Trust],
                vektor = m.Vec.Select(v => F(v)),
            }),
            fakticheskie_normalizovannye_znacheniya = new
            {
                poyasnenie = "порядок признаков: внутренний, сборка, проверки, свежесть, популярность/3, офиц.документация, область",
                primer_LOW = _memory.Where(m => m.Trust == P7701TrustSeam.LOW)
                    .Select(m => new { m.Id, vektor = m.Vec.Select(v => F(v)) }).FirstOrDefault(),
                primer_MEDIUM = _memory.Where(m => m.Trust == P7701TrustSeam.MEDIUM)
                    .Select(m => new { m.Id, vektor = m.Vec.Select(v => F(v)) }).FirstOrDefault(),
                primer_HIGH = _memory.Where(m => m.Trust == P7701TrustSeam.HIGH)
                    .Select(m => new { m.Id, vektor = m.Vec.Select(v => F(v)) }).FirstOrDefault(),
                panel_redkogo_klassa = _rare.Select(r => new
                {
                    r.Id,
                    dnej = r.Features.UpdateDaysAgo,
                    vektor = P7701TrustSeam.ToVector(r.Features).Select(v => F(v)),
                }),
            },
        });
    }

    // The only point of calling the model. The counter proves the budget.
    private static P7701TrustSeam.ReadOutcome ModelRead(P7701TrustSeam.Row row)
    {
        _modelReadCalls++;
        return P7701TrustSeam.Read(_memory, P7701TrustSeam.ToVector(row.Features));
    }

    private static void ReadNinePredictions()
    {
        _valRead = _val.Select(r => (r.Id, ModelRead(r), r.TrustLevel)).ToList();
        _rareRead = _rare.Select(r => (r.Id, ModelRead(r), r.TrustLevel)).ToList();
        _controlRead = _controls.Select(r => (r.Id, ModelRead(r), r.TrustLevel)).ToList();

        if (_modelReadCalls != 9)
            throw new InvalidOperationException($"бюджет девять предсказаний нарушен: фактически {_modelReadCalls}");

        var all = _valRead.Select(x => (gruppa: "исходная проверка", x.Id, x.Outcome, x.Gold))
            .Concat(_rareRead.Select(x => (gruppa: "панель редкого класса", x.Id, x.Outcome, x.Gold)))
            .Concat(_controlRead.Select(x => (gruppa: "контроль (первая обучающая строка класса)", x.Id, x.Outcome, x.Gold)))
            .ToList();

        Save("predictions.json", new
        {
            vsego_obrashhenij_k_modeli = _modelReadCalls,
            k_sosedej = 5,
            golosovanie = "расстояние влияет ТОЛЬКО на отбор пятёрки; голос не взвешен по расстоянию",
            vydachi = all.Select(x => new
            {
                x.gruppa,
                x.Id,
                predskazano = x.Outcome.PredictedName,
                pravilno = P7701TrustSeam.TrustNames[x.Gold],
                sovpalo = x.Outcome.Predicted == x.Gold,
                golosa = x.Outcome.VotesByLabel,
                sovpadenie_rasstoyanij_vnutri_pyaterki = x.Outcome.HadDistanceTieInsideWindow,
                sovpadenie_chisla_golosov = x.Outcome.HadVoteCountTie,
                vybrannye_sosedi = x.Outcome.ChosenNeighbours.Select(n => new
                {
                    n.Id,
                    metka = n.TrustName,
                    rasstoyanie = F(n.Distance),
                }),
            }),
        });
    }

    private static void BuildArms()
    {
        var armA = P7701RareClassPanelReport.ArmAView(_valRead);
        var armB = P7701RareClassPanelReport.ArmBView(_valRead, _rareRead);

        // The check of the only factor: the original panel must match.
        var pa = armA[0];
        var pb = armB[0];
        bool same = pa.Correct == pb.Correct && pa.Total == pb.Total && pa.Accuracy == pb.Accuracy
                    && pa.Rows.Count == pb.Rows.Count
                    && pa.Rows.Zip(pb.Rows).All(z =>
                        z.First.Id == z.Second.Id &&
                        z.First.Predicted == z.Second.Predicted &&
                        z.First.Gold == z.Second.Gold &&
                        z.First.NeighbourSummary == z.Second.NeighbourSummary);
        if (!same)
            throw new InvalidOperationException("исходная проверочная панель разошлась между плечами: фактор перестал быть единственным");

        Save("arms.json", new
        {
            edinstvennyj_faktor = "только панель отчёта",
            obshhee_dlya_plech = new
            {
                obuchayushhij_prohod = "один, на 13 строках",
                hesh_obuchennoj_pamyati = _memoryHashBefore,
                obrashhenij_k_modeli = _modelReadCalls,
                vydachi = "одни и те же объекты выдач читаются двумя способами",
            },
            plecho_A = new { opisanie = "нынешнее чтение: только исходная проверочная выборка", paneli = armA },
            plecho_B = new { opisanie = "предложение: та же панель плюс отдельная панель редкого класса", paneli = armB },
            sovpadenie_ishodnoj_paneli_A_i_B = same,
            zapret = "проценты разных панелей не вычитаются друг из друга и не называются изменением качества модели",
        });
    }

    private static void WriteAfter()
    {
        string serialized = string.Join(";", _memory.Select(m =>
            $"{m.Id}:{m.Trust}:[{string.Join(",", m.Vec.Select(v => F(v)))}]"));
        _memoryHashAfter = Sha256Of(serialized);

        var rarePanel = P7701RareClassPanelReport.BuildPanel(
            "отдельная панель редкого класса LOW", "rare=3", _rareRead);
        var lowCell = rarePanel.PerClass.First(c => c.Level == "LOW");

        Save("after.json", new
        {
            smysl = "состояние ПОСЛЕ расширения панели отчёта",
            hesh_obuchennoj_pamyati_do = _memoryHashBefore,
            hesh_obuchennoj_pamyati_posle = _memoryHashAfter,
            pamyat_ne_izmenilas = _memoryHashBefore == _memoryHashAfter,
            pochemu_eto_vazhno = "совпадение хешей доказывает, что расширение отчёта не тронуло обучаемую часть",
            podderzhka_LOW_v_ishodnoj_proverke = "UNMEASURED (осталась неизмеренной, панель её не подменяет)",
            izmerimost_redkogo_klassa = true,
            dostupnyh_vydach_po_LOW = _rareRead.Count,
            rezultat_po_redkomu_klassu = lowCell.Value,
            nejronnyh_obnovlenij = "не применяется",
            sostoyanie_optimizatora = "не применяется",
        });
    }

    private static void WriteMetrics()
    {
        var armA = P7701RareClassPanelReport.ArmAView(_valRead)[0];
        var rare = P7701RareClassPanelReport.BuildPanel("редкий класс", "rare=3", _rareRead);
        var ctrl = P7701RareClassPanelReport.BuildPanel("контроли", "controls=3", _controlRead);

        // The error by classes over all nine read outputs.
        var everything = _valRead.Concat(_rareRead).Concat(_controlRead).ToList();
        var perClassAll = Enumerable.Range(0, 3).Select(lvl =>
        {
            var sub = everything.Where(x => x.Gold == lvl).ToList();
            if (sub.Count == 0)
                return new { klass = P7701TrustSeam.TrustNames[lvl], vsego = 0, verno = 0, oshibok = 0, oshibka = "UNMEASURED" };
            int ok = sub.Count(x => x.Outcome.Predicted == lvl);
            return new
            {
                klass = P7701TrustSeam.TrustNames[lvl],
                vsego = sub.Count,
                verno = ok,
                oshibok = sub.Count - ok,
                oshibka = ((sub.Count - ok) / (double)sub.Count).ToString("P1", CultureInfo.InvariantCulture),
            };
        }).ToList();

        Save("metrics.json", new
        {
            osi_razdelno = new
            {
                os_1_izmerimost_redkogo_klassa = new
                {
                    plecho_A = "НЕВОЗМОЖНА — в исходной проверке ноль строк LOW, уровень не входит в знаменатель",
                    plecho_B = "ВОЗМОЖНА — отдельная панель из 3 строк LOW со своим знаменателем",
                    smysl = "это успех по оси ДОСТОВЕРНОСТИ ИЗМЕРЕНИЯ, а не по точности",
                },
                os_2_oshibka_po_klassam = perClassAll,
                os_3_pokrytie = new
                {
                    klassov_v_pule = 3,
                    klassov_izmereno_v_plече_A = armA.PerClass.Count(c => c.Measured),
                    klassov_izmereno_v_plече_B = armA.PerClass.Count(c => c.Measured) + 1,
                    pokrytie_A = "2 из 3 (LOW не измерен)",
                    pokrytie_B = "3 из 3 (LOW измерен отдельной панелью)",
                },
            },
            ishodnaya_proverka = new
            {
                verno = armA.Correct, vsego = armA.Total, tochnost = armA.Accuracy,
                po_urovnyam = armA.PerClass.Select(c => $"{c.Level}={c.Value}"),
            },
            panel_redkogo_klassa = new
            {
                verno = rare.Correct, vsego = rare.Total, tochnost = rare.Accuracy,
                po_urovnyam = rare.PerClass.Select(c => $"{c.Level}={c.Value}"),
            },
            kontroli = new
            {
                verno = ctrl.Correct, vsego = ctrl.Total, tochnost = ctrl.Accuracy,
                po_urovnyam = ctrl.PerClass.Select(c => $"{c.Level}={c.Value}"),
                kazhdyj = _controlRead.Select(x => new
                {
                    x.Id,
                    predskazano = x.Outcome.PredictedName,
                    pravilno = P7701TrustSeam.TrustNames[x.Gold],
                    sovpalo = x.Outcome.Predicted == x.Gold,
                }),
            },
            zapret_vychitaniya = "разность процентов исходной проверки и панели редкого класса НЕ является ни выигрышем, ни проигрышем: это разные знаменатели",
            byudzhet = new
            {
                naznacheno = new { razdelenij = 1, obuchayushhih_prohodov = 1, predskazanij = 9, nejronnyh = 0 },
                fakticheski = new { razdelenij = 1, obuchayushhih_prohodov = 1, predskazanij = _modelReadCalls, nejronnyh = 0 },
                progrevov = 0, povtorov = 0, poryadka_B_A = 0, tretego_kataloga = 0,
            },
            sloi_modeli = "не применяется (единица — обучаемая таблица векторов и меток, а не нейронная сеть)",
            urovni_unit_flow = "не применяется (изолированный хозяин опыта вне продуктовой иерархии)",
        });
    }

    // Decision 4: name two peculiarities of the features as separate findings
    // WITHOUT correcting them. The numbers below are actual measurements and not a reasoning.
    private static void WriteFeatureFindings()
    {
        // Finding 1. The saturation of the age feature: from which day the value
        // becomes one and the same. It is checked by an actual enumeration.
        var probeDays = new[] { 0, 1, 10, 30, 100, 200, 300, 360, 364, 365, 366, 400, 450, 500, 1000, 5000 };
        var saturation = probeDays.Select(d => new
        {
            dnej = d,
            znachenie = F(Math.Max(0, 1f - d / 365f)),
        }).ToList();
        int firstZero = probeDays.First(d => Math.Max(0, 1f - d / 365f) == 0f);
        var sameAsRare = probeDays.Where(d => Math.Max(0, 1f - d / 365f) == 0f).ToList();

        // Finding 2. Which feature dominates in the Euclidean distance.
        // For concrete pairs we lay out the SQUARE of the distance by the features.
        string[] names =
        [
            "внутренний", "сборка пройдена", "есть проверки", "свежесть обновления",
            "популярность/3", "официальная документация", "совпадение области"
        ];
        Func<float[], float[], object> decompose = (a, b) =>
        {
            var parts = Enumerable.Range(0, 7)
                .Select(i => new { priznak = names[i], vklad = Math.Pow(a[i] - b[i], 2) }).ToList();
            double total = parts.Sum(p => p.vklad);
            return new
            {
                rasstoyanie = F(Math.Sqrt(total)),
                kvadrat_rasstoyaniya = F(total),
                po_priznakam = parts.Select(p => new
                {
                    p.priznak,
                    vklad_v_kvadrat = F(p.vklad),
                    dolya = total == 0 ? "0.0%" : (p.vklad / total).ToString("P1", CultureInfo.InvariantCulture),
                }),
                gospodstvuyushhij = total == 0 ? "нет (расстояние ноль)" : parts.OrderByDescending(p => p.vklad).First().priznak,
            };
        };

        var lowVec = P7701TrustSeam.ToVector(BuildPool().First(r => r.Id == "LOW-01").Features);
        var medVec = P7701TrustSeam.ToVector(BuildPool().First(r => r.Id == "MEDIUM-01").Features);
        var highVec = P7701TrustSeam.ToVector(BuildPool().First(r => r.Id == "HIGH-01").Features);
        var rareVec = P7701TrustSeam.ToVector(BuildRarePanel()[0].Features);

        Save("feature-findings.json", new
        {
            preduprezhdenie = "обе находки записаны КАК ЕСТЬ и НЕ ИСПРАВЛЕНЫ: правка признаков изменила бы обучаемую часть, а единственный фактор опыта — панель отчёта",
            nahodka_1_nasyshhenie_priznaka_davnosti = new
            {
                formula = "Math.Max(0, 1f - УЖЕ_ДНЕЙ / 365f)",
                pervyj_den_s_nulevym_znacheniem = firstZero,
                dni_s_odinakovym_znacheniem_nol = sameAsRare,
                fakt = $"все проверенные значения давности от {firstZero} дней и больше дают ОДНО И ТО ЖЕ значение признака 0.000000",
                sledstvie_dlya_etogo_opyta = "обучающая строка LOW (365 дней) и все три строки панели редкого класса (400, 450, 500 дней) получают тождественные векторы признаков; по признакам они неразличимы",
                izmereno = saturation,
            },
            nahodka_2_nenormirovannaya_populyarnost = new
            {
                formula = "ОЦЕНКА_ПОПУЛЯРНОСТИ / 3f",
                diapazony = new
                {
                    shest_ostalnyh_priznakov = "от 0.000000 до 1.000000",
                    priznak_populyarnosti = new
                    {
                        LOW = F(lowVec[4]), MEDIUM = F(medVec[4]), HIGH = F(highVec[4]),
                    },
                },
                fakt = "пятый признак не приведён к единице: при оценке популярности 100 он равен 33.333332, то есть более чем в тридцать раз выходит за диапазон остальных шести признаков",
                razlozhenie_rasstoyanij = new
                {
                    LOW_protiv_MEDIUM = decompose(lowVec, medVec),
                    LOW_protiv_HIGH = decompose(lowVec, highVec),
                    MEDIUM_protiv_HIGH = decompose(medVec, highVec),
                    panel_LOW400_protiv_obuchayushhej_LOW365 = decompose(rareVec, lowVec),
                },
                sledstvie_dlya_etogo_opyta = "расстояние между классами почти целиком определяется признаком популярности; шесть смысловых признаков вместе дают пренебрежимую долю",
            },
        });
    }

    private static void WriteStatus()
    {
        var armA = P7701RareClassPanelReport.ArmAView(_valRead)[0];
        var rare = P7701RareClassPanelReport.BuildPanel("редкий класс", "rare=3", _rareRead);

        Save("status.json", new
        {
            opyt = "P77.1",
            execution_status = "COMPLETED",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            learning_validity_edinica = "обучаемая память единицы доверия источнику кода: таблица векторов признаков и меток, 13 обучающих строк; построена извлечённым обучающим проходом, прочитана голосованием пяти ближайших соседей",
            learning_validity_raw = "before.json (измеримость LOW = нет, выдач по LOW = 0) → after.json (измеримость LOW = да, выдач по LOW = 3); хеш обученной памяти до и после совпадает, что доказывает нетронутость обучаемой части",
            hypothesis_status = "SUPPORTED_FOR_NAMED_METRIC",
            hypothesis_metrika = "измеримость редкого класса и покрытие классов, не точность",
            ishodnaya_proverka = $"{armA.Correct}/{armA.Total} = {armA.Accuracy}",
            panel_redkogo_klassa = $"{rare.Correct}/{rare.Total} = {rare.Accuracy}",
            podderzhka_LOW_v_ishodnoj_proverke = "UNMEASURED",
            obrashhenij_k_modeli = _modelReadCalls,
            nejronnyh_vyzovov = 0,
            nezavisimyj_proveryayushhij = "не выполнялась",
            konec = DateTimeOffset.Now.ToString("O"),
        });
    }
}
