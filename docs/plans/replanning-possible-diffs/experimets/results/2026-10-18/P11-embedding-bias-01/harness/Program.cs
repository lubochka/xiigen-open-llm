using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using TensorCore.Core;
using TensorCore.Layers;

// Actual native forward/autograd in A. B adds only the missing graph edge/callback.
// Oracle arrays are used for checks, never assigned to measured leaf gradients.
internal static class Program
{
    const string Repo = "C:/Projects/llm_mvp_core";
    const string Native = Repo + "/11.DPO/bin/Release/net9.0";
    static readonly PropertyInfo ChildrenProperty = typeof(Tensor).GetProperty("Children",BindingFlags.NonPublic|BindingFlags.Instance)!;
    static readonly PropertyInfo BackwardProperty = typeof(Tensor).GetProperty("BackwardFunc",BindingFlags.NonPublic|BindingFlags.Instance)!;
    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    static string Out = "";
    static JsonElement Config;
    static readonly List<object> Cases = new(), Controls = new(), Timings = new();
    static readonly List<Row> Rows = new();
    static int Main(string[] args)
    {
        Out = Path.GetFullPath(args[0]);
        var fullTimer = Stopwatch.StartNew();
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Out,"inputs.json")));
            Config = document.RootElement;
            Save("native-provenance.json",CheckProvenance());
            Save("environment.json",new { utc=DateTime.UtcNow,processId=Environment.ProcessId,runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,os=System.Runtime.InteropServices.RuntimeInformation.OSDescription,architecture=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),sdkFromCommandReceipt=true,requestedModel="gpt-6-astra",requestedEffort="ultra",runtimeModelAttestation="NOT_AVAILABLE",tensorCoreLocation=typeof(Tensor).Assembly.Location,tensorCoreMvid=typeof(Tensor).Module.ModuleVersionId });
            RunCase("embedding",()=>EmbeddingOperation(true));
            Controls.Add(new { id="embedding_frozen",a=Snapshot(EmbeddingOperation(false),false),b=Snapshot(EmbeddingOperation(false),true),expected="Both A/B weight Grad remains null; frozen leaf is absent from loss graph." });
            var e = Config.GetProperty("embedding");
            var direct = new Tensor(Floats(e,"weight"),new TensorShape(4,2),true);
            var directLoss = Loss(direct,new Tensor(Floats(e,"oracleWeight"),direct.Shape));
            bool directReach = Reachable(directLoss,direct);
            directLoss.Backward();
            Controls.Add(new { id="direct_trainable_leaf",reachable=directReach,gradient=direct.Grad?.Data.ToArray(),oracle=Floats(e,"oracleWeight"),matchesOracle=direct.Grad is not null && direct.Grad.Data.SequenceEqual(Floats(e,"oracleWeight")),expected="Positive autograd control; fixed-weighted scalar loss reaches a trainable leaf." });
            foreach(var c in Config.GetProperty("linearCases").EnumerateArray())
            {
                string id=c.GetProperty("id").GetString()!;
                RunCase(id,()=>LinearOperation(c,true,true));
                Controls.Add(new { id=id+"_frozen_bias",a=Snapshot(LinearOperation(c,false,true),false),b=Snapshot(LinearOperation(c,false,true),true),expected="Bias Grad null; weight gradient equals active oracle in both arms." });
                Controls.Add(new { id=id+"_biasless",a=Snapshot(LinearOperation(c,false,false),false),expected="Native no-bias Linear; same weight oracle; no bias parameter." });
            }
            Save("cases.json",Cases);
            Save("controls.json",Controls);
            Save("coordinates.json",Rows);
            var summary=Rows.GroupBy(r=>new {r.CaseId,r.Parameter}).Select(g=>new {g.Key.CaseId,g.Key.Parameter,rows=g.Count(),aMissing=g.Count(r=>r.A is null),bMissing=g.Count(r=>r.B is null),aPass=g.Count(r=>r.APass),bPass=g.Count(r=>r.BPass),aMaxAbs=g.Where(r=>r.AAbs.HasValue).Select(r=>r.AAbs).DefaultIfEmpty(null).Max(),bMaxAbs=g.Where(r=>r.BAbs.HasValue).Select(r=>r.BAbs).DefaultIfEmpty(null).Max(),oracleMaxAbs=g.Max(r=>r.OracleAbs),nativeForwardNumericalABEqual=g.All(r=>r.NumericalA==r.NumericalB),aSignMismatch=g.Count(r=>r.ASign.HasValue&&r.ASign!=r.NumericalSign),bSignMismatch=g.Count(r=>r.BSign.HasValue&&r.BSign!=r.NumericalSign),stability=g.GroupBy(r=>r.Coordinate).Select(x=>new {coordinate=x.Key,spread=x.Max(r=>r.NumericalA)-x.Min(r=>r.NumericalA),limit=AbsTol+RelTol*x.Max(r=>Math.Abs(r.NumericalA)),stable=x.Max(r=>r.NumericalA)-x.Min(r=>r.NumericalA)<=AbsTol+RelTol*x.Max(r=>Math.Abs(r.NumericalA))}).ToArray()}).ToArray();
            Save("summary.json",summary);
            using var proc=Process.GetCurrentProcess();proc.Refresh();
            Save("timing-memory.json",new {timings=Timings,workingSetAtEndBytes=proc.WorkingSet64,peakWorkingSetBytes=proc.PeakWorkingSet64,memoryScope="Only this harness process. Shared lifetime peak includes all cases/arms/startup; not isolated A/B peaks or whole computer/build process group.",vram="N/A: no GPU calls",updates=0,componentLayerRule="One Embedding or one Linear Module instantiated per case/arm; constructor excluded from timing. LlmModel not instantiated.",modelLayers="N/A: no neural model instantiated; component modules counted separately",unitFlowLevels="N/A: no Unit/Flow",elapsedHarnessMs=fullTimer.Elapsed.TotalMilliseconds});
            Save("completion.json",new {status="EXECUTED_TWO_NATIVE_COMPONENT_COMPARISONS",utc=DateTime.UtcNow,coordinateRows=Rows.Count,updates=0,productionChanged=false,actualB="Executable added Tensor graph edges/callbacks only, isolated harness; not production implementation",subjectQualityMeasured=false});
            Console.WriteLine($"P11.1/P11.2 executed; {Rows.Count} coordinate-step rows; updates=0.");
            foreach(var s in summary)Console.WriteLine(JsonSerializer.Serialize(s));
            return 0;
        }
        catch(Exception ex){Save("failure.json",new {utc=DateTime.UtcNow,error=ex.ToString()});Console.Error.WriteLine(ex);return 2;}
    }
    static double AbsTol=>Config.GetProperty("absTolerance").GetDouble();
    static double RelTol=>Config.GetProperty("relTolerance").GetDouble();
    static double Tiny=>Config.GetProperty("tiny").GetDouble();
    static float[] Floats(JsonElement e,string property)=>e.GetProperty(property).EnumerateArray().Select(x=>x.GetSingle()).ToArray();
    static void Save(string name,object value)=>File.WriteAllText(Path.Combine(Out,name),JsonSerializer.Serialize(value,JsonOptions));
    static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static List<Tensor> Children(Tensor t)=>(List<Tensor>)ChildrenProperty.GetValue(t)!;
    static Tensor Loss(Tensor output,Tensor upstream)=>TensorOps.Sum(TensorOps.Multiply(output,upstream));
    static bool Reachable(Tensor root,Tensor leaf)
    {
        var seen=new HashSet<Tensor>(ReferenceEqualityComparer.Instance);
        bool Visit(Tensor t){if(!seen.Add(t))return false;if(ReferenceEquals(t,leaf))return true;return Children(t).Any(Visit);}
        return Visit(root);
    }
    static int NodeCount(Tensor root)
    {
        var seen=new HashSet<Tensor>(ReferenceEqualityComparer.Instance);
        void Visit(Tensor t){if(!seen.Add(t))return;foreach(var child in Children(t))Visit(child);}
        Visit(root);return seen.Count;
    }
    static void LinkEmbedding(Tensor output,Tensor weight,int[] ids,int hidden)
    {
        if(!weight.RequiresGrad)return;
        output.RequiresGrad=true;Children(output).Add(weight);
        BackwardProperty.SetValue(output,(Action)(()=>
        {
            if(!weight.RequiresGrad)return;
            weight.Grad??=TensorOps.ZerosLike(weight);
            for(int position=0;position<ids.Length;position++)
                for(int h=0;h<hidden;h++)weight.Grad.Data[ids[position]*hidden+h]+=output.Grad!.Data[position*hidden+h];
        }));
    }
    static void LinkBias(Tensor output,Tensor bias)
    {
        if(!bias.RequiresGrad)return;
        var children=Children(output);
        if(children.Count!=2)throw new InvalidOperationException("Native Add output must expose matmul and expanded-bias children");
        Tensor expanded=children[1];int width=bias.Data.Length;
        if(!expanded.Shape.Dimensions.SequenceEqual(output.Shape.Dimensions)||expanded.Data.Where((v,i)=>v!=bias.Data[i%width]).Any())throw new InvalidOperationException("Native expanded-bias child guard failed");
        expanded.RequiresGrad=true;Children(expanded).Add(bias);
        BackwardProperty.SetValue(expanded,(Action)(()=>
        {
            if(!bias.RequiresGrad)return;
            bias.Grad??=TensorOps.ZerosLike(bias);
            for(int i=0;i<expanded.Data.Length;i++)bias.Grad.Data[i%width]+=expanded.Grad!.Data[i];
        }));
    }
    static Operation EmbeddingOperation(bool trainable)
    {
        var e=Config.GetProperty("embedding");var layer=new Embedding(4,2);
        Floats(e,"weight").CopyTo(layer.Weight.Value.Data,0);layer.Weight.Value.RequiresGrad=trainable;
        int[] ids=e.GetProperty("ids").EnumerateArray().Select(x=>x.GetInt32()).ToArray();var tokens=new Tensor(ids.Select(x=>(float)x).ToArray(),new TensorShape(1,ids.Length));
        return new Operation("embedding",()=>layer.Forward(tokens),output=>LinkEmbedding(output,layer.Weight.Value,ids,2),new Tensor(Floats(e,"upstream"),new TensorShape(1,3,2)),Floats(e,"expectedForward"),new Dictionary<string,Tensor>{{"weight",layer.Weight.Value}},new Dictionary<string,float[]>{{"weight",Floats(e,"oracleWeight")}},1,trainable?8:0);
    }
    static Operation LinearOperation(JsonElement c,bool trainableBias,bool useBias)
    {
        int width=c.GetProperty("outFeatures").GetInt32();var layer=new Linear(2,width,useBias);
        Floats(c,"weight").CopyTo(layer.Weight.Value.Data,0);layer.Weight.Value.RequiresGrad=true;
        if(layer.Bias is not null){Floats(c,"bias").CopyTo(layer.Bias.Value.Data,0);layer.Bias.Value.RequiresGrad=trainableBias;}
        var input=new Tensor(Floats(c,"input"),new TensorShape(2,2),false);
        var leaves=new Dictionary<string,Tensor>{{"weight",layer.Weight.Value}};var oracle=new Dictionary<string,float[]>{{"weight",Floats(c,"oracleWeight")}};
        if(layer.Bias is not null){leaves["bias"]=layer.Bias.Value;oracle["bias"]=Floats(c,"oracleBias");}
        var expected=Floats(c,"expectedForward");if(!useBias){var b=Floats(c,"bias");for(int i=0;i<expected.Length;i++)expected[i]-=b[i%width];}
        return new Operation(c.GetProperty("id").GetString()!,()=>layer.Forward(input),output=>{if(layer.Bias is not null)LinkBias(output,layer.Bias.Value);},new Tensor(Floats(c,"upstream"),new TensorShape(2,width)),expected,leaves,oracle,1,2*width+(useBias&&trainableBias?width:0));
    }
    static SnapshotRecord Snapshot(Operation op,bool linked)
    {
        foreach(var leaf in op.Leaves.Values)leaf.Grad=null;
        var output=op.NativeForward();if(linked)op.Link(output);var loss=Loss(output,op.Upstream);
        var reachable=op.Leaves.ToDictionary(x=>x.Key,x=>Reachable(loss,x.Value));
        var beforeNull=op.Leaves.ToDictionary(x=>x.Key,x=>x.Value.Grad is null);
        int nodeCount=NodeCount(loss);loss.Backward();
        return new SnapshotRecord(output.Data.ToArray(),loss.Data[0],output.RequiresGrad,loss.RequiresGrad,nodeCount,reachable,beforeNull,op.Leaves.ToDictionary(x=>x.Key,x=>x.Value.Grad?.Data.ToArray()),op.Leaves.ToDictionary(x=>x.Key,x=>x.Value.RequiresGrad),op.Oracle,op.Expected,output.Data.Zip(op.Expected).Max(x=>Math.Abs(x.First-x.Second)),op.ComponentLayers,op.TrainableScalars);
    }
    static void RunCase(string id,Func<Operation> factory)
    {
        var a=Snapshot(factory(),false);var b=Snapshot(factory(),true);
        bool forwardSame=a.Output.Select(BitConverter.SingleToInt32Bits).SequenceEqual(b.Output.Select(BitConverter.SingleToInt32Bits));
        Cases.Add(new {caseId=id,a,b,forwardBitwiseEqual=forwardSame});
        var numericalA=factory();var numericalB=factory();
        foreach(var parameter in numericalA.Leaves.Keys)
            for(int coord=0;coord<numericalA.Leaves[parameter].Data.Length;coord++)
                foreach(var step in Config.GetProperty("steps").EnumerateArray())
                {
                    double theta=numericalA.Leaves[parameter].Data[coord],h=Math.Max(1,Math.Abs(theta))*step.GetDouble();
                    float plus=(float)(theta+h),minus=(float)(theta-h);
                    float ap=ScoreAt(numericalA,parameter,coord,plus,false),am=ScoreAt(numericalA,parameter,coord,minus,false),bp=ScoreAt(numericalB,parameter,coord,plus,true),bm=ScoreAt(numericalB,parameter,coord,minus,true);
                    double na=(ap-am)/(double)(plus-minus),nb=(bp-bm)/(double)(plus-minus),oracle=numericalA.Oracle[parameter][coord];
                    double? ag=a.Gradients[parameter]?[coord],bg=b.Gradients[parameter]?[coord];
                    double? ae=ag.HasValue?Math.Abs(ag.Value-na):null,be=bg.HasValue?Math.Abs(bg.Value-nb):null;
                    double? ar=ag.HasValue?ae/Math.Max(Tiny,Math.Max(Math.Abs(ag.Value),Math.Abs(na))):null,br=bg.HasValue?be/Math.Max(Tiny,Math.Max(Math.Abs(bg.Value),Math.Abs(nb))):null;
                    Rows.Add(new Row(id,parameter,coord,theta,h,plus,minus,ap,am,bp,bm,na,nb,oracle,ag,bg,ae,be,ar,br,Math.Abs(oracle-na),Sign(na),ag.HasValue?Sign(ag.Value):null,bg.HasValue?Sign(bg.Value):null,ag.HasValue&&(ae<=AbsTol||ar<=RelTol),bg.HasValue&&(be<=AbsTol||br<=RelTol)));
                }
        Timings.Add(Time(id,"A_native",factory(),false));Timings.Add(Time(id,"B_experimental_link",factory(),true));
    }
    static float ScoreAt(Operation op,string parameter,int coord,float value,bool linked)
    {
        var data=op.Leaves[parameter].Data;float old=data[coord];data[coord]=value;
        try{var output=op.NativeForward();if(linked)op.Link(output);return Loss(output,op.Upstream).Data[0];}finally{data[coord]=old;}
    }
    static object Time(string id,string arm,Operation op,bool linked)
    {
        void Once(){foreach(var leaf in op.Leaves.Values)leaf.Grad=null;var output=op.NativeForward();if(linked)op.Link(output);Loss(output,op.Upstream).Backward();}
        int warmup=Config.GetProperty("warmups").GetInt32(),n=Config.GetProperty("timingIterations").GetInt32();
        for(int i=0;i<warmup;i++)Once();long before=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();for(int i=0;i<n;i++)Once();timer.Stop();
        return new {caseId=id,arm,warmup,iterations=n,elapsedMs=timer.Elapsed.TotalMilliseconds,microsecondsPerOperation=timer.Elapsed.TotalMicroseconds/n,allocatedBytes=GC.GetTotalAllocatedBytes(true)-before,scope="One harness loop: current forward + native weighted scalar loss + backward + clear leaf Grad; B includes reflection link callback. Constructor/RNG excluded; no optimizer or model. Single timing series per arm; not a production speed estimate."};
    }
    static int Sign(double x)=>Math.Abs(x)<=Tiny?0:Math.Sign(x);
    static object CheckProvenance()
    {
        string dll=Native+"/TensorCore.dll",pdb=Native+"/TensorCore.pdb";
        using var pe=new PEReader(File.OpenRead(dll));var entry=pe.ReadDebugDirectory().Single(x=>x.Type==DebugDirectoryEntryType.CodeView);var cv=pe.ReadCodeViewDebugDirectoryData(entry);
        using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var reader=provider.GetMetadataReader();var id=new BlobContentId(reader.DebugMetadataHeader!.Id);
        if(cv.Guid!=id.Guid||entry.Stamp!=id.Stamp||cv.Age!=1)throw new InvalidOperationException("TensorCore PDB/DLL mismatch");
        string loaded=typeof(Tensor).Assembly.Location;if(Hash(File.ReadAllBytes(loaded))!=Hash(File.ReadAllBytes(dll)))throw new InvalidOperationException("Loaded TensorCore differs");
        var checks=new List<object>();
        foreach(string relative in new[]{"00.TensorCore/Layers/Embedding.cs","00.TensorCore/Layers/Linear.cs","00.TensorCore/Layers/Parameter.cs","00.TensorCore/Layers/Module.cs","00.TensorCore/Core/Tensor.cs","00.TensorCore/Core/TensorOps.cs"})
        {
            var doc=reader.Documents.Select(h=>reader.GetDocument(h)).Single(d=>reader.GetString(d.Name).Replace('\\','/').EndsWith(relative,StringComparison.OrdinalIgnoreCase));
            var bytes=File.ReadAllBytes(Repo+"/"+relative);var algo=reader.GetGuid(doc.HashAlgorithm);byte[] actual=algo==new Guid("8829d00f-11b8-4213-878b-770e8597ac16")?SHA256.HashData(bytes):algo==new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460")?SHA1.HashData(bytes):throw new InvalidOperationException("Unsupported checksum");
            byte[] expected=reader.GetBlobBytes(doc.Hash);if(!expected.SequenceEqual(actual))throw new InvalidOperationException("Source/PDB mismatch: "+relative);
            checks.Add(new {source=Repo+"/"+relative,sourceSha256=Hash(bytes),pdbDocumentChecksum=Convert.ToHexString(expected).ToLowerInvariant(),sourceMatches=true});
        }
        return new {dll,dllSha256=Hash(File.ReadAllBytes(dll)),pdb,pdbSha256=Hash(File.ReadAllBytes(pdb)),loaded,loadedHashMatches=true,pdbMatchesDll=true,pdbId=id.Guid,mvid=typeof(Tensor).Module.ModuleVersionId,checks};
    }
    sealed record Operation(string Id,Func<Tensor> NativeForward,Action<Tensor> Link,Tensor Upstream,float[] Expected,Dictionary<string,Tensor> Leaves,Dictionary<string,float[]> Oracle,int ComponentLayers,int TrainableScalars);
    sealed record SnapshotRecord(float[] Output,float Loss,bool OutputRequiresGrad,bool LossRequiresGrad,int LossGraphNodes,Dictionary<string,bool> Reachable,Dictionary<string,bool> BeforeGradNull,Dictionary<string,float[]?> Gradients,Dictionary<string,bool> Trainable,Dictionary<string,float[]> Oracle,float[] ExpectedForward,float MaxForwardError,int ComponentLayers,int TrainableScalars);
    sealed record Row(string CaseId,string Parameter,int Coordinate,double Theta,double H,float ThetaPlus,float ThetaMinus,float AScorePlus,float AScoreMinus,float BScorePlus,float BScoreMinus,double NumericalA,double NumericalB,double Oracle,double? A,double? B,double? AAbs,double? BAbs,double? ARel,double? BRel,double OracleAbs,int NumericalSign,int? ASign,int? BSign,bool APass,bool BPass);
}
