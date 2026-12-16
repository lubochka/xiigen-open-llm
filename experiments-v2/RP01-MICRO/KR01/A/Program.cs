using System.Diagnostics;
using System.Text.Json;
using AgentInfrastructure;
using TrainableRouter;
using TrainableRouter.Contracts;
using TrainableRouter.Training;

if (args.Length != 2) throw new ArgumentException("arm output.json");
var output = Path.GetFullPath(args[1]);
if (File.Exists(output)) throw new IOException("Preserve existing result");
using var armClaim = new FileStream(output + ".training.claim", FileMode.CreateNew, FileAccess.Write, FileShare.None);
var readCosts = new List<object>();
string[] candidates = ["code", "docs"];
var registry = new RoutingUnitMetadataRegistry([
    new("code","executor","programming",["text"],0.20,"KN-ROUTER-LEARNED-KEY-01"),
    new("docs","executor","documentation",["text"],0.20,"KN-ROUTER-LEARNED-KEY-01")
]);
RoutingTrainingExample[] train = [
    new("T1","C# .NET","",null,null,candidates,"code","docs","code lesson","wrong unit"),
    new("T2","manual guide","",null,null,candidates,"docs","code","docs lesson","wrong unit")
];
(string Text,string Gold)[] exam = [
    ("C# .NET","code"),(".NET C#","code"),
    ("csharp dotnet","code"),("manual guide","docs")
];
async Task<object[]> Read(string stage, IReadOnlyDictionary<string,UnitScoringProfile> profiles) {
    var readStart = Stopwatch.GetTimestamp();
    var readAllocated0 = GC.GetTotalAllocatedBytes(false);
    using var readProcess = Process.GetCurrentProcess();
    readProcess.Refresh(); var readCpu0 = readProcess.TotalProcessorTime;
    var flow = new TrainableRoutingFlow(new BaselineKeywordCandidateGenerator(profiles),new EmptyLog());
    var rows = new List<object>();
    foreach (var (query,gold) in exam) {
        var r = await flow.RouteAsync(new("Q"+rows.Count,query,"",null,null,candidates,new Dictionary<string,string>()));
        if (!r.IsSuccess) throw new InvalidOperationException(r.ErrorCode+": "+r.ErrorMessage);
        var d = r.Value!;
        rows.Add(new {query,gold,actual=d.ChosenUnitId,d.KnowledgeEdge,d.Confidence,
            correct=!d.KnowledgeEdge && d.ChosenUnitId==gold,d.RankedCandidates});
    }
    readProcess.Refresh();
    readCosts.Add(new { stage, routeCalls=rows.Count,
        elapsedMs=Stopwatch.GetElapsedTime(readStart).TotalMilliseconds,
        processAllocatedBytes=GC.GetTotalAllocatedBytes(false)-readAllocated0,
        processCpuMs=(readProcess.TotalProcessorTime-readCpu0).TotalMilliseconds });
    return rows.ToArray();
}
var before = await Read("before", new Dictionary<string,UnitScoringProfile>());
var trainer = new RoutingProfileTrainer(registry);
using var process = Process.GetCurrentProcess();
process.Refresh(); var cpu0=process.TotalProcessorTime;
var heap0=GC.GetTotalMemory(false);
var alloc0=GC.GetAllocatedBytesForCurrentThread();
var watch=Stopwatch.StartNew();
var trained=trainer.Train(train,registry);
watch.Stop();
var allocated=GC.GetAllocatedBytesForCurrentThread()-alloc0;
process.Refresh(); var cpuMs=(process.TotalProcessorTime-cpu0).TotalMilliseconds;
var heap1=GC.GetTotalMemory(false); var peak=process.PeakWorkingSet64;
if (!trained.IsSuccess) throw new InvalidOperationException(trained.ErrorMessage);
var profiles=trained.Value!;
var after=await Read("after",profiles);
var raw=new {arm=args[0],before,after,profiles,readerCosts=readCosts.ToArray(),trainCalls=1,trainRows=2,routeCalls=8,
    trainMs=watch.Elapsed.TotalMilliseconds,cpuMs,allocated,heap0,heap1,processPeak=peak,
    profileUtf8Bytes=JsonSerializer.SerializeToUtf8Bytes(profiles).Length,
    modelLayers=0,unitLevels=1,flowLevels=1};
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllText(output,JsonSerializer.Serialize(raw,new JsonSerializerOptions{WriteIndented=true}));

sealed class EmptyLog : IRoutingDecisionLog {
    public Task<OperationResult<bool>> AppendAsync(RoutingDecisionRecord d,CancellationToken ct=default)
        => throw new InvalidOperationException("RecordDecision is outside this experiment");
    public Task<OperationResult<IReadOnlyList<RoutingDecisionRecord>>> ListAsync(CancellationToken ct=default)
        => throw new InvalidOperationException("List is outside this experiment");
}
