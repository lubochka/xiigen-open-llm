using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TensorCore.Randomness;

namespace P2201;

public static class Program
{
    public static readonly string Root = Path.GetFullPath("experiments-v2/RP01-MICRO/P2201/results/attempt-0001");
    public static readonly JsonSerializerOptions Json = new() { WriteIndented=true, IncludeFields=true,
        NumberHandling=JsonNumberHandling.AllowNamedFloatingPointLiterals };
    private static readonly ExperimentProbe Setup = new();
    private static readonly List<Arm> Arms = [];
    private static ResourceResult? SetupResources;
    private static KnnLogicalUnit<string,PlanOutput>? LiveSetup;
    private static bool WarmSaved;

    public static int Main()
    {
        Directory.CreateDirectory(Root);
        using(var claim = new FileStream(Path.Combine(Root,"runtime.claim"),FileMode.CreateNew,FileAccess.Write,FileShare.Read))
        using(var writer = new StreamWriter(claim)) writer.WriteLine($"PID={Environment.ProcessId}; UTC={DateTime.UtcNow:O}");
        var clock=Stopwatch.StartNew();
        Exception? failure=null;
        try
        {
            var train=Lessons();
            var exam=Exam();
            // Query inputs carry no expected output. Oracle is separately captured before learning.
            var gold=train.Concat(exam).ToDictionary(x=>x.Id,x=>new PlanOutput(x.Output.Route,x.Output.Steps.ToImmutableArray()));
            var queries=train.Select(x=>new Query(x.Id,"TRAIN",x.Input))
                .Concat(exam.Select(x=>new Query(x.Id,"EXAM",x.Input))).ToArray();
            Write("fixtures.json",new { Train=train, Exam=exam, OracleOwnership="immutable evaluator values; never passed to ExecuteAsync" });
            var window=new ResourceWindow();
            KnnLogicalUnit<string,PlanOutput>.ActiveProbe=Setup;
            var prepared=KnnLogicalUnit<string,PlanOutput>.Prepare(train.Select(ToExample).ToArray(),x=>x);
            LiveSetup=prepared.Unit;
            for(int i=0;i<4;i++) LiveSetup.ContinueAdd(ToExample(train[i]),prepared.Vectors[i]);
            SetupResources=window.End();
            // Both persisted branches are frozen before A consumes any continuation draws.
            LiveSetup.SaveExperimentState(Path.Combine(Root,"warm-state"),includeLegacy:true);
            WarmSaved=true;
            Write("prepared-vectors.json",new {Ids=train.Select(x=>x.Id).ToArray(),prepared.Vectors});
            Write("warm-index.json",LiveSetup.InspectIndex());
            var warm=new Arm {Name="WARM",Unit=LiveSetup,StateSaved=true,AfterIndex=LiveSetup.InspectIndex()};
            Arms.Add(warm);
            ObservePanel(warm,queries,gold);

            foreach(var name in new[]{"A","B","C"})
            {
                var arm=new Arm {Name=name}; Arms.Add(arm);
                KnnLogicalUnit<string,PlanOutput>.ActiveProbe=arm.Probe;
                if(name=="A") arm.Unit=LiveSetup;
                else
                {
                    var loadWindow=new ResourceWindow();
                    arm.Unit=KnnLogicalUnit<string,PlanOutput>.RestoreExperimentState(Path.Combine(Root,"warm-state"),name=="B",x=>x);
                    arm.RestoreResources=loadWindow.End();
                }
                arm.BeforeIndex=arm.Unit.InspectIndex();
                var trainingWindow=new ResourceWindow();
                for(int i=4;i<8;i++) arm.Unit.ContinueAdd(ToExample(train[i]),prepared.Vectors[i]);
                arm.ContinuationResources=trainingWindow.End();
                arm.AfterIndex=arm.Unit.InspectIndex();
                arm.ContinuationDraws=arm.AfterIndex.Draws.Where(x=>x.Cursor>arm.BeforeIndex.Rng.ConsumedCursor).ToArray();
                // Durable paid state before downstream readout/report work.
                arm.Unit.SaveExperimentState(Path.Combine(Root,name+"-state")); arm.StateSaved=true;
                Write(name+"-index.json",arm.AfterIndex);
                ObservePanel(arm,queries,gold);
            }
            var counts=Counts();
            Require(counts.BpeFitsCompleted==1 && counts.BpeInputRows==8 && counts.PreparedUniqueVectors==8 &&
                counts.LessonPresentations==16 && counts.TrainingAddsCompleted==16 && counts.ExecuteRequests==48 &&
                counts.SearchesCompleted==48 && counts.RestoresCompleted==2 && counts.Vectorizations==56,"Primary dose mismatch");
            var a=Arms.Single(x=>x.Name=="A"); var b=Arms.Single(x=>x.Name=="B"); var c=Arms.Single(x=>x.Name=="C");
            Write("comparison.json",new {
                RngAlgorithm="TensorCore.SplitMix64; seed 42; capture/restore seed + exact consumed cursor; no replay draws",
                CMode="controlled cold restart without saved position; not native unseeded shared-System.Random parity",
                A_B_StreamEqual=a.ContinuationDraws.SequenceEqual(b.ContinuationDraws),
                A_C_StreamEqual=a.ContinuationDraws.SequenceEqual(c.ContinuationDraws),
                A_B_GraphEqual=GraphKey(a.AfterIndex!)==GraphKey(b.AfterIndex!),
                A_C_GraphEqual=GraphKey(a.AfterIndex!)==GraphKey(c.AfterIndex!),
                A_B_OutputsEqual=OutputsEqual(a,b),A_C_OutputsEqual=OutputsEqual(a,c),
                GainsFromWarm=Arms.Skip(1).Select(x=>new {x.Name,Gained=Changed(warm,x,true),Lost=Changed(warm,x,false)}).ToArray(),
                BComparedWithC=new {Gained=Changed(c,b,true),Lost=Changed(c,b,false)},
                DiagnosticBoundary="stream / graph / named outcomes are separate; no extra random draws or queries"
            });
        }
        catch(Exception ex) { failure=ex; Write("failure.json",new {Type=ex.GetType().FullName,ex.Message,ex.StackTrace}); }
        finally
        {
            // Preserve every paid live state on late failures; never relaunch learning for report errors.
            if(!WarmSaved && LiveSetup is not null) TrySave(LiveSetup,"partial-setup-state");
            foreach(var arm in Arms.Where(x=>!x.StateSaved && x.Unit is not null))
                TrySave(arm.Unit!,arm.Name+"-partial-state");
            clock.Stop();
            Write("metrics.json",new { Experiment="P22-PRIMARY-01", Status=failure is null ? "TERMINAL_COMPLETE" : "TERMINAL_FAILED",
                RuntimeMilliseconds=clock.Elapsed.TotalMilliseconds,Counts=Counts(),SetupResources,Arms,
                ColdObservations=0,UniqueTrainLessons=8,FullUnitTrainCalls=0,ServiceReplayDraws=0,
                LearningRandomDraws=(Arms.FirstOrDefault()?.AfterIndex?.Draws.Length ?? 0)+Arms.Skip(1).Sum(x=>x.ContinuationDraws.Length),
                ResourceOrder="setup -> warm -> A -> B -> C; panel includes ExecuteAsync, evaluator captures and JSONL append",
                Snapshot="6e58d068db4de36b82afff49fd8a8f98eba8eb9c; native Knn/Hnsw unchanged at entry HEAD" });
        }
        Console.WriteLine($"P22 terminal: {(failure is null ? "complete" : "failed")}; {JsonSerializer.Serialize(Counts())}");
        return failure is null ? 0 : 1;
    }
    private static void TrySave(KnnLogicalUnit<string,PlanOutput> unit,string dir)
    { try { unit.SaveExperimentState(Path.Combine(Root,dir)); } catch(Exception ex) { Write(dir+"-save-error.json",new {ex.Message}); } }
    private static void ObservePanel(Arm arm,Query[] queries,Dictionary<string,PlanOutput> gold)
    {
        KnnLogicalUnit<string,PlanOutput>.ActiveProbe=arm.Probe;
        var window=new ResourceWindow();
        foreach(var q in queries)
        {
            var result=arm.Unit!.ExecuteAsync(new LogicalUnitRequest<string>("P22-PRIMARY-01","order-memory","action-order","code-work-orchestration",
                q.Input,new LogicalExecutionFlags {UseConfidenceFloor=false,CompareAgainstOracle=false},new Dictionary<string,object>())).GetAwaiter().GetResult();
            var actual=result.IsSuccess ? result.Value!.Output : null;
            var expected=gold[q.Id]; // evaluator only, after actual consumer result
            var row=new Observation(q.Id,q.Split,q.Input,actual,expected,result.IsSuccess,result.ErrorCode,result.ErrorMessage,
                actual?.Route==expected.Route,actual is not null && actual.Steps.SequenceEqual(expected.Steps),SameOutput(actual,expected),
                result.Value?.Confidence,arm.Probe.LastHits.ToArray(),arm.Probe.LastTokenIds.ToArray(),arm.Probe.LastQuery.ToArray());
            arm.Observations.Add(row);
            File.AppendAllText(Path.Combine(Root,"outputs.jsonl"),JsonSerializer.Serialize(new {Arm=arm.Name,Observation=row})+Environment.NewLine);
        }
        arm.PanelResources=window.End();
        Write(arm.Name+"-observations.json",arm.Observations);
    }
    private static string GraphKey(GraphEvidence x)=>JsonSerializer.Serialize(new {x.Ids,x.Graph,x.EntryPoint,x.MaxLevel});
    private static bool OutputsEqual(Arm a,Arm b)=>a.Observations.Zip(b.Observations).All(x=>x.First.Id==x.Second.Id && SameOutput(x.First.Actual,x.Second.Actual));
    private static string[] Changed(Arm before,Arm after,bool gain)=>before.Observations.Zip(after.Observations)
        .Where(x=>gain ? !x.First.Correct && x.Second.Correct : x.First.Correct && !x.Second.Correct).Select(x=>x.First.Id).ToArray();
    private static bool SameOutput(PlanOutput? a,PlanOutput? b)=>a is not null && b is not null && a.Route==b.Route && a.Steps.SequenceEqual(b.Steps);
    private static LogicalKnnTrainingExample<string,PlanOutput> ToExample(Lesson x)=>new(x.Id,x.Input,x.Output,[],["code-work-orchestration"],[]);
    private static Lesson[] Lessons()=>[
        new("u1","review code then implement change",Review()),new("u2","inspect code then implement change",Review()),
        new("u3","review module before editing it",Review()),new("u4","inspect module before editing it",Review()),
        new("u5","implement change then review code",Build()),new("u6","implement change then inspect code",Build()),
        new("u7","edit module before reviewing it",Build()),new("u8","edit module before inspecting it",Build())];
    private static Lesson[] Exam()=>[
        new("e1","review code before implementing change",Review()),new("e2","inspect code before implementing change",Review()),
        new("e3","implement change before reviewing code",Build()),new("e4","implement change before inspecting code",Build())];
    private static PlanOutput Review()=>new("review-first",["review","implement"]);
    private static PlanOutput Build()=>new("build-first",["implement","review"]);
    private static IEnumerable<ExperimentProbe> Probes()=>new[]{Setup}.Concat(Arms.Select(x=>x.Probe));
    private static ActualCounts Counts()=>new(Probes().Sum(x=>x.BpeFitAttempts),Probes().Sum(x=>x.BpeFitsCompleted),Probes().Sum(x=>x.BpeInputRows),
        Probes().Sum(x=>x.PreparedUniqueVectors),Probes().Sum(x=>x.LessonPresentations),Probes().Sum(x=>x.TrainingAddAttempts),Probes().Sum(x=>x.TrainingAddsCompleted),
        Probes().Sum(x=>x.ExecuteRequests),Probes().Sum(x=>x.SearchAttempts),Probes().Sum(x=>x.SearchesCompleted),Probes().Sum(x=>x.InferenceFailures),
        Probes().Sum(x=>x.Vectorizations),Probes().Sum(x=>x.RestoreAttempts),Probes().Sum(x=>x.RestoresCompleted));
    private static void Require(bool condition,string message) {if(!condition) throw new InvalidOperationException(message);}
    private static void Write(string file,object value)=>WritePath(Path.Combine(Root,file),value);
    public static void WritePath(string path,object value)
    {
        using var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read);
        JsonSerializer.Serialize(file,value,Json);file.WriteByte((byte)'\n');file.Flush(true);
    }
}
public sealed record PlanOutput(string Route,ImmutableArray<string> Steps);
public sealed record Lesson(string Id,string Input,PlanOutput Output);
public sealed record Query(string Id,string Split,string Input);
public sealed record Hit(string Id,float Score);
public sealed record RngDraw(string NodeId,ulong Cursor,double Value);
public sealed record GraphEvidence(string[] Ids,float[][] Vectors,int[][][] Graph,int EntryPoint,int MaxLevel,int[] Levels,
    int Level0DirectedEdges,SplitMix64RandomState Rng,RngDraw[] Draws);
public sealed record Observation(string Id,string Split,string Input,PlanOutput? Actual,PlanOutput Gold,bool Success,string ErrorCode,string ErrorMessage,
    bool RouteCorrect,bool StepsCorrect,bool Correct,double? Confidence,Hit[] Hits,int[] TokenIds,float[] QueryVector);
public sealed record ActualCounts(int BpeFitAttempts,int BpeFitsCompleted,int BpeInputRows,int PreparedUniqueVectors,int LessonPresentations,
    int TrainingAddAttempts,int TrainingAddsCompleted,int ExecuteRequests,int SearchAttempts,int SearchesCompleted,int InferenceFailures,
    int Vectorizations,int RestoreAttempts,int RestoresCompleted);
public sealed class ExperimentProbe
{
    public int BpeFitAttempts,BpeFitsCompleted,BpeInputRows,PreparedUniqueVectors,LessonPresentations,TrainingAddAttempts,TrainingAddsCompleted;
    public int ExecuteRequests,SearchAttempts,SearchesCompleted,InferenceFailures,Vectorizations,RestoreAttempts,RestoresCompleted;
    public int[] LastTokenIds {get;set;}=[];
    public Hit[] LastHits {get;set;}=[];
    public float[] LastQuery {get;set;}=[];
    public string? LastError {get;set;}
}
public sealed class Arm
{
    public required string Name {get;init;}
    [JsonIgnore] public KnnLogicalUnit<string,PlanOutput>? Unit {get;set;}
    public ExperimentProbe Probe {get;}=new();
    public bool StateSaved {get;set;}
    public GraphEvidence? BeforeIndex {get;set;}
    public GraphEvidence? AfterIndex {get;set;}
    public RngDraw[] ContinuationDraws {get;set;}=[];
    public List<Observation> Observations {get;}=[];
    public ResourceResult? RestoreResources {get;set;}
    public ResourceResult? ContinuationResources {get;set;}
    public ResourceResult? PanelResources {get;set;}
    public int Correct=>Observations.Count(x=>x.Correct);
    public int TrainCorrect=>Observations.Count(x=>x.Split=="TRAIN"&&x.Correct);
    public int ExamCorrect=>Observations.Count(x=>x.Split=="EXAM"&&x.Correct);
    public int Refusals=>Observations.Count(x=>!x.Success);
}
public sealed record ResourceResult(double WallMilliseconds,double CpuMilliseconds,long AllocatedBytes,long HeapBeforeBytes,long HeapAfterBytes,
    long WorkingSetBeforeBytes,long WorkingSetAfterBytes,long CumulativeProcessPeakBytes);
public sealed class ResourceWindow
{
    private readonly long _allocated;
    private readonly long _heap=GC.GetTotalMemory(false);
    private readonly Process _process=Process.GetCurrentProcess();
    private readonly double _cpu;
    private readonly long _working;
    private readonly Stopwatch _watch;
    public ResourceWindow()
    {
        _process.Refresh();_cpu=_process.TotalProcessorTime.TotalMilliseconds;_working=_process.WorkingSet64;
        _allocated=GC.GetAllocatedBytesForCurrentThread();_watch=Stopwatch.StartNew();
    }
    public ResourceResult End()
    {
        _watch.Stop();var allocation=GC.GetAllocatedBytesForCurrentThread()-_allocated;var heap=GC.GetTotalMemory(false);_process.Refresh();
        return new(_watch.Elapsed.TotalMilliseconds,_process.TotalProcessorTime.TotalMilliseconds-_cpu,allocation,_heap,heap,_working,
            _process.WorkingSet64,_process.PeakWorkingSet64);
    }
}
