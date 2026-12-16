using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using DPO;
using DPO.Models;
using TensorCore.Core;

// Experimental harness only. A calls the actual compiled DpoTrainer methods.
// B and all double calculations are mathematical comparators, not production code.
internal static class Program
{
    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    static readonly string Repo = "C:/Projects/llm_mvp_core";
    static readonly string NativeDir = Repo + "/11.DPO/bin/Release/net9.0";
    static readonly Type Trainer = typeof(DpoTrainer);
    static readonly MethodInfo ScoreMethod = Trainer.GetMethod("ComputeTargetLogProbs", BindingFlags.NonPublic | BindingFlags.Static)!;
    static readonly MethodInfo BackwardMethod = Trainer.GetMethod("BackwardLogProbs", BindingFlags.NonPublic | BindingFlags.Static)!;
    static readonly Type Graph = Trainer.GetNestedType("PolicyLogProbGraph", BindingFlags.NonPublic)!;
    static string Out = "";
    static int Main(string[] args)
    {
        Out = Path.GetFullPath(args[0]);
        var clock = Stopwatch.StartNew();
        var proc = Process.GetCurrentProcess();
        try
        {
            using var input = JsonDocument.Parse(File.ReadAllText(Path.Combine(Out, "inputs.json")));
            var root = input.RootElement;
            double[] doubles = Numbers(root.GetProperty("logits"));
            float[] logits = doubles.Select(x => (float)x).ToArray();
            int[] ids = root.GetProperty("ids").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            var maskCases = root.GetProperty("masks").EnumerateArray().Select(Numbers).ToArray();
            var caseIds = root.GetProperty("caseIds").EnumerateArray().Select(x => x.GetString()!).ToArray();
            var provenance = new List<object>();
            provenance.Add(CheckProvenance("DPO", "11.DPO/DpoTrainer.cs", Trainer.Assembly));
            provenance.Add(CheckProvenance("DPO", "11.DPO/Models/DpoExactPairMaterial.cs", Trainer.Assembly));
            provenance.Add(CheckProvenance("DPO", "11.DPO/Models/DpoBatch.cs", Trainer.Assembly));
            provenance.Add(CheckProvenance("TensorCore", "00.TensorCore/Core/Tensor.cs", typeof(Tensor).Assembly));
            Save("native-provenance.json", new { checks = provenance, scoreMethod = ScoreMethod.ToString(), backwardMethod = BackwardMethod.ToString(), scoreIlSha256 = Hash(ScoreMethod.GetMethodBody()!.GetILAsByteArray()!), backwardIlSha256 = Hash(BackwardMethod.GetMethodBody()!.GetILAsByteArray()!) });
            var assemblyHashes = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && a.Location.Length > 0).Select(a => new { a.FullName, a.Location, sha256 = Hash(File.ReadAllBytes(a.Location)), mvid = a.ManifestModule.ModuleVersionId }).ToArray();
            Save("environment.json", new { utc = DateTime.UtcNow, processId = Environment.ProcessId, runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription, os = System.Runtime.InteropServices.RuntimeInformation.OSDescription, architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(), processorCount = Environment.ProcessorCount, requestedModel = "gpt-6-astra", requestedReasoning = "ultra", runtimeModelAttestation = "NOT_AVAILABLE", assemblies = assemblyHashes });
            var rows = new List<Row>();
            var summaries = new List<object>();
            var callerRows = new List<object>();
            for (int c = 0; c < maskCases.Length; c++)
            {
                var mask = maskCases[c].Select(x => (float)x).ToArray();
                callerRows.Add(CheckLegacyCapture(caseIds[c], logits, ids, mask));
                float nativeScore = Score32(logits, ids, mask);
                float[] a32 = NativeBackward(logits, ids, mask);
                float[] b32 = Corrected32(logits, ids, mask);
                AddRows(rows, caseIds[c], "native_float32", logits.Select(x => (double)x).ToArray(), a32.Select(x => (double)x).ToArray(), b32.Select(x => (double)x).ToArray(), root.GetProperty("float32"), (coord, value) => { var v = (float[])logits.Clone(); v[coord] = (float)value; return Score32(v, ids, mask); }, true);
                double[] a64 = Analytic64(doubles, ids, maskCases[c], false);
                double[] b64 = Analytic64(doubles, ids, maskCases[c], true);
                AddRows(rows, caseIds[c], "simulation_float64", doubles, a64, b64, root.GetProperty("float64"), (coord, value) => { var v = (double[])doubles.Clone(); v[coord] = value; return Score64(v, ids, maskCases[c]); }, false);
                foreach (string dtype in new[] { "native_float32", "simulation_float64" })
                {
                    var selected = rows.Where(r => r.CaseId == caseIds[c] && r.Dtype == dtype).ToArray();
                    var config = root.GetProperty(dtype == "native_float32" ? "float32" : "float64");
                    double absTol = config.GetProperty("absTolerance").GetDouble(), relTol = config.GetProperty("relTolerance").GetDouble();
                    var stability = selected.GroupBy(r => r.Coordinate).Select(g => new { coordinate = g.Key, spread = g.Max(r => r.Numerical) - g.Min(r => r.Numerical), limit = absTol + relTol * g.Max(r => Math.Abs(r.Numerical)), stable = g.Max(r => r.Numerical) - g.Min(r => r.Numerical) <= absTol + relTol * g.Max(r => Math.Abs(r.Numerical)) }).ToArray();
                    summaries.Add(new { caseId = caseIds[c], dtype, score = dtype == "native_float32" ? nativeScore : Score64(doubles, ids, maskCases[c]), observations = selected.Length, aPass = selected.Count(r => r.APass), bPass = selected.Count(r => r.BPass), aMaxAbs = selected.Max(r => r.AAbs), bMaxAbs = selected.Max(r => r.BAbs), aMaxRel = selected.Max(r => r.ARel), bMaxRel = selected.Max(r => r.BRel), aSignMismatch = selected.Count(r => r.ASign != r.NumericalSign), bSignMismatch = selected.Count(r => r.BSign != r.NumericalSign), stableCoordinates = stability.Count(s => s.stable), stability });
                }
            }
            Save("coordinates.json", rows);
            Save("summary.json", summaries);
            Save("legacy-caller.json", callerRows);
            var edges = new List<object>();
            foreach (var edge in root.GetProperty("edges").EnumerateArray())
                edges.Add(Edge("all_zero", logits, ids, Numbers(edge).Select(x => (float)x).ToArray()));
            edges.Add(Edge("empty_predicted_sequence", logits.Take(3).ToArray(), new[] { ids[0] }, Array.Empty<float>()));
            Save("edges.json", edges);
            int warmups = root.GetProperty("warmups").GetInt32(), iterations = root.GetProperty("timingIterations").GetInt32();
            float[] timedMask = { 0.25f, 1f };
            for (int i = 0; i < warmups; i++) NativeBackward(logits, ids, timedMask);
            proc.Refresh();
            long before = proc.WorkingSet64, allocatedBefore = GC.GetTotalAllocatedBytes(true);
            var timer = Stopwatch.StartNew();
            for (int i = 0; i < iterations; i++) NativeBackward(logits, ids, timedMask);
            timer.Stop();
            long allocatedAfter = GC.GetTotalAllocatedBytes(true);
            proc.Refresh();
            Save("timing-memory.json", new { warmups, iterations, elapsedMs = timer.Elapsed.TotalMilliseconds, microsecondsPerCall = timer.Elapsed.TotalMicroseconds / iterations, scope = "Actual backward + input Tensor and graph allocation + native score + reflection; same process, no model, no optimizer. Not pure kernel or training speed.", workingSetBeforeBytes = before, workingSetAfterBytes = proc.WorkingSet64, peakWorkingSetBytes = proc.PeakWorkingSet64, allocatedBytesInTimedLoop = allocatedAfter - allocatedBefore, memoryScope = "Harness process only; OS process high-water mark includes startup and all checks. Not entire build/process group or isolated A/B memory.", comparatorTiming = "NOT_MEASURED: mathematical B has a different execution surface; no acceleration claim", vram = "N/A: no GPU calls", updates = 0, modelLayers = "N/A: model not instantiated", unitFlowLevels = "N/A: Unit/Flow not instantiated", elapsedHarnessMs = clock.Elapsed.TotalMilliseconds });
            Save("completion.json", new { status = "EXECUTED_NATIVE_COMPONENT_AND_FLOAT64_SIMULATION", utc = DateTime.UtcNow, coordinateRows = rows.Count, updates = 0, trainedParameters = 0, domainLearningMeasured = false, allowedParameterDelta = "None; isolated logits gradients only", totalHarnessMs = clock.Elapsed.TotalMilliseconds });
            Console.WriteLine($"P86.a executed: {rows.Count} coordinate/step rows; native checksum verified; updates=0.");
            foreach (var s in summaries) Console.WriteLine(JsonSerializer.Serialize(s));
            return 0;
        }
        catch (Exception ex)
        {
            Save("failure.json", new { utc = DateTime.UtcNow, exception = ex.ToString(), elapsedMs = clock.Elapsed.TotalMilliseconds });
            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    static double[] Numbers(JsonElement e) => e.EnumerateArray().Select(x => x.GetDouble()).ToArray();
    static void Save(string name, object value) => File.WriteAllText(Path.Combine(Out, name), JsonSerializer.Serialize(value, JsonOptions));
    static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    static object CheckProvenance(string assemblyName, string sourceRelative, Assembly loaded)
    {
        string dll = Path.Combine(NativeDir, assemblyName + ".dll"), pdb = Path.Combine(NativeDir, assemblyName + ".pdb"), source = Path.Combine(Repo, sourceRelative);
        using var pe = new PEReader(File.OpenRead(dll));
        var entry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
        var codeView = pe.ReadCodeViewDebugDirectoryData(entry);
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var metadata = provider.GetMetadataReader();
        var contentId = new BlobContentId(metadata.DebugMetadataHeader!.Id);
        if (codeView.Guid != contentId.Guid || entry.Stamp != contentId.Stamp || codeView.Age != 1) throw new InvalidOperationException("DLL/PDB identity mismatch: " + dll);
        var doc = metadata.Documents.Select(h => metadata.GetDocument(h)).Single(d => metadata.GetString(d.Name).Replace('\\','/').EndsWith(sourceRelative, StringComparison.OrdinalIgnoreCase));
        var algorithm = metadata.GetGuid(doc.HashAlgorithm);
        byte[] expected = metadata.GetBlobBytes(doc.Hash), sourceBytes = File.ReadAllBytes(source);
        byte[] actual = algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ? SHA256.HashData(sourceBytes) : algorithm == new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460") ? SHA1.HashData(sourceBytes) : throw new InvalidOperationException("Unsupported PDB document checksum " + algorithm);
        if (!actual.SequenceEqual(expected)) throw new InvalidOperationException("Source/PDB checksum mismatch: " + source + " expected=" + Convert.ToHexString(expected) + " actual=" + Convert.ToHexString(actual));
        string loadedHash = Hash(File.ReadAllBytes(loaded.Location)), originalHash = Hash(File.ReadAllBytes(dll));
        if (loadedHash != originalHash) throw new InvalidOperationException("Loaded DLL differs from inspected DLL");
        return new { source, sourceSha256 = Hash(sourceBytes), pdb, pdbSha256 = Hash(File.ReadAllBytes(pdb)), dll, dllSha256 = originalHash, loadedPath = loaded.Location, loadedSha256 = loadedHash, documentHashAlgorithm = algorithm, pdbDocumentChecksum = Convert.ToHexString(expected).ToLowerInvariant(), sourceChecksumMatches = true, pdbMatchesDll = true, mvid = loaded.ManifestModule.ModuleVersionId, pdbId = contentId.Guid };
    }
    static (Tensor logits, Tensor ids, Tensor mask) Tensors(float[] logits, int[] ids, float[] mask)
    {
        int t = ids.Length;
        return (new Tensor((float[])logits.Clone(), new TensorShape(1,t,3), true), new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1,t)), new Tensor(new[] { 0f }.Concat(mask).ToArray(), new TensorShape(1,t)));
    }
    static float Score32(float[] logits, int[] ids, float[] mask)
    {
        var ts = Tensors(logits, ids, mask);
        return (float)ScoreMethod.Invoke(null, new object[] { ts.logits,ts.ids,ts.mask,false })!;
    }
    static float[] NativeBackward(float[] logits, int[] ids, float[] mask)
    {
        var ts = Tensors(logits, ids, mask);
        float score = (float)ScoreMethod.Invoke(null, new object[] { ts.logits,ts.ids,ts.mask,false })!;
        object graph = Activator.CreateInstance(Graph, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] { ts.logits,ts.ids,ts.mask,score,false }, CultureInfo.InvariantCulture)!;
        BackwardMethod.Invoke(null, new object[] { graph,1f });
        return ts.logits.Grad!.Data.ToArray();
    }
    static float[] Corrected32(float[] logits, int[] ids, float[] mask)
    {
        float total = 0;
        foreach (var m in mask) total += m;
        if (total <= 0) throw new ArgumentException("Weighted score requires a positive mask sum");
        var result = new float[logits.Length];
        for (int i = 0; i < mask.Length; i++)
        {
            if (mask[i] == 0) continue;
            float max = float.NegativeInfinity;
            for (int j = 0; j < 3; j++) max = MathF.Max(max,logits[i*3+j]);
            float sum = 0;
            var e = new float[3];
            for (int j = 0; j < 3; j++) { e[j] = MathF.Exp(logits[i*3+j]-max); sum += e[j]; }
            for (int j = 0; j < 3; j++) result[i*3+j] = ((j == ids[i+1] ? 1f : 0f)-e[j]/sum)*(mask[i]/total);
        }
        return result;
    }
    static double Score64(double[] logits, int[] ids, double[] mask)
    {
        double total = mask.Sum();
        if (total <= 0) throw new ArgumentException("Weighted score requires a positive mask sum");
        double score = 0;
        for (int i = 0; i < mask.Length; i++)
        {
            double max = logits.Skip(i*3).Take(3).Max();
            double sum = Enumerable.Range(0,3).Sum(j => Math.Exp(logits[i*3+j]-max));
            score += mask[i]*(logits[i*3+ids[i+1]]-max-Math.Log(sum));
        }
        return score/total;
    }
    static double[] Analytic64(double[] logits, int[] ids, double[] mask, bool corrected)
    {
        double denominator = corrected ? mask.Sum() : mask.Count(x => x > 0);
        var result = new double[logits.Length];
        for (int i = 0; i < mask.Length; i++)
        {
            if (mask[i] == 0) continue;
            double max = logits.Skip(i*3).Take(3).Max();
            double[] e = Enumerable.Range(0,3).Select(j => Math.Exp(logits[i*3+j]-max)).ToArray();
            double sum = e.Sum(), scale = (corrected ? mask[i] : 1)/denominator;
            for (int j = 0; j < 3; j++) result[i*3+j] = ((j == ids[i+1] ? 1d : 0d)-e[j]/sum)*scale;
        }
        return result;
    }
    static void AddRows(List<Row> output, string caseId, string dtype, double[] theta, double[] a, double[] b, JsonElement config, Func<int,double,double> score, bool single)
    {
        double tiny = config.GetProperty("tiny").GetDouble(), absTol = config.GetProperty("absTolerance").GetDouble(), relTol = config.GetProperty("relTolerance").GetDouble();
        foreach (double multiplier in Numbers(config.GetProperty("steps")))
            for (int c = 0; c < theta.Length; c++)
            {
                double h = Math.Max(1,Math.Abs(theta[c]))*multiplier;
                double plus = single ? (double)(float)(theta[c]+h) : theta[c]+h;
                double minus = single ? (double)(float)(theta[c]-h) : theta[c]-h;
                double sp = score(c,plus), sm = score(c,minus), n = (sp-sm)/(plus-minus);
                double ae = Math.Abs(a[c]-n), be = Math.Abs(b[c]-n);
                double ar = ae/Math.Max(tiny,Math.Max(Math.Abs(a[c]),Math.Abs(n))), br = be/Math.Max(tiny,Math.Max(Math.Abs(b[c]),Math.Abs(n)));
                output.Add(new Row(caseId,dtype,c,theta[c],h,plus,minus,sp,sm,n,a[c],b[c],ae,be,ar,br,Sign(n,tiny),Sign(a[c],tiny),Sign(b[c],tiny),ae<=absTol || ar<=relTol,be<=absTol || br<=relTol));
            }
    }
    static int Sign(double value,double tiny) => Math.Abs(value)<=tiny ? 0 : Math.Sign(value);
    static object CheckLegacyCapture(string caseId,float[] logits,int[] ids,float[] mask)
    {
        var ts = Tensors(logits,ids,mask);
        var batch = new DpoBatch { ChosenIds = ts.ids, RejectedIds = ts.ids, ChosenMask = ts.mask, RejectedMask = ts.mask };
        var method = Trainer.Assembly.GetType("DPO.Models.DpoExactPairMaterial",true)!.GetMethod("CaptureAndValidate",BindingFlags.NonPublic|BindingFlags.Static)!;
        var captured = (DpoBatch)method.Invoke(null,new object?[] { batch,3,ids.Length,null,null })!;
        return new { caseId, method = method.ToString(), materialVersion = captured.MaterialVersion, accepted = true, inputMask = ts.mask.Data.ToArray(), capturedMask = captured.ChosenMask.Data.ToArray(), scope = "Actual batch capture only; Step/admission/optimizer/domain consumer not executed" };
    }
    static object Edge(string caseId,float[] logits,int[] ids,float[] mask)
    {
        float score = Score32(logits,ids,mask);
        float[] gradient = NativeBackward(logits,ids,mask);
        bool correctedRejected = false; string? rejection = null;
        try { Corrected32(logits,ids,mask); } catch(ArgumentException e) { correctedRejected = true; rejection = e.Message; }
        return new { caseId, nativeScore = score, nativeGradient = gradient, nativeRejected = false, expectedNativeRejection = true, desiredRejectionContractMet = false, nativeAllFinite = float.IsFinite(score) && gradient.All(float.IsFinite), correctedRejected, rejection, interpretation = "Native zero/no-op is observed; weighted score is undefined for zero denominator. This is an edge contract gap, not evidence of correct weighted derivative." };
    }
    sealed record Row(string CaseId,string Dtype,int Coordinate,double Theta,double H,double ThetaPlus,double ThetaMinus,double ScorePlus,double ScoreMinus,double Numerical,double A,double B,double AAbs,double BAbs,double ARel,double BRel,int NumericalSign,int ASign,int BSign,bool APass,bool BPass);
}
