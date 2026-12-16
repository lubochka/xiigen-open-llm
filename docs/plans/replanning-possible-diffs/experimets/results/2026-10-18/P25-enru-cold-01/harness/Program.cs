using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

internal static class Program
{
    const string Repo="C:/Projects/llm_mvp_core";
    const string Native=Repo+"/27.TranslationDomain/bin/Release/net9.0";
    const string SourceSha="125c15ddb400dc00cfddb2367e1ea811917a87fb641c4e58ade22da2bea2e56c";
    const string DllSha="395995130c266d23a2f6ac1b2da9e90fc4544d64524b5eb8ed38221e85182683";
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true,Converters={new JsonStringEnumConverter()}};
    static string Out="";
    static readonly List<object> Raw=new(),States=new();
    static bool LoadStarted=false;
    static async Task<int> Main(string[] args)
    {
        Out=Path.GetFullPath(args[0]);using var process=Process.GetCurrentProcess();var total=Stopwatch.StartNew();
        try
        {
            if(File.Exists(Path.Combine(Out,"load-started.json")))throw new InvalidOperationException("Existing load marker: no automatic retry");
            Save("native-provenance.json",CheckProvenance());
            var panel=JsonSerializer.Deserialize<Panel>(File.ReadAllText(Path.Combine(Out,"eval-inputs.json")),Json)!;
            if(panel.Cases.Count!=24)throw new InvalidOperationException("Expected frozen panel24");
            string checkpoint=Path.Combine(Out,"input-checkpoint.json");
            if(Hash(File.ReadAllBytes(checkpoint))!=SourceSha)throw new InvalidOperationException("Checkpoint bytes differ from retained source");
            Save("environment.json",new{utc=DateTime.UtcNow,pid=Environment.ProcessId,startUtc=process.StartTime.ToUniversalTime(),runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,os=System.Runtime.InteropServices.RuntimeInformation.OSDescription,architecture=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),requestedModel="gpt-6-astra",requestedEffort="ultra",runtimeModelAttestation="NOT_AVAILABLE",newProcess=true,cacheObjectConstructed=false,osFileCacheReset=false,loadedAssemblies=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&a.Location.Length>0).Select(a=>new{a.FullName,a.Location,sha256=Hash(File.ReadAllBytes(a.Location))}).ToArray()});
            Save("load-started.json",new{utc=DateTime.UtcNow,checkpoint,pid=Environment.ProcessId});LoadStarted=true;
            long allocation=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();
            var loaded=await TranslationMachine.LoadCheckpointAsync(checkpoint);timer.Stop();
            Save("load-receipt.json",new{success=loaded.IsSuccess,loaded.ErrorCode,loaded.ErrorMessage,elapsedMs=timer.Elapsed.TotalMilliseconds,allocatedBytes=GC.GetTotalAllocatedBytes(true)-allocation,sourceSha256=SourceSha,sourceBytes=new FileInfo(checkpoint).Length,newTrainingCalls=0});
            if(!loaded.IsSuccess)throw new InvalidOperationException(loaded.ErrorCode+": "+loaded.ErrorMessage);
            var machine=loaded.Value!.Machine;
            // Source DTO is parsed for comparison only after the measured native load.
            var source=JsonSerializer.Deserialize<TranslationMachineCheckpoint>(File.ReadAllText(checkpoint),TranslationCheckpointJsonOptions.Standard)!;
            Save("source-canonical.json",source with{ExportedAtUtc=DateTimeOffset.UnixEpoch});
            await Snapshot(machine,"loaded");
            var orchestratorResult=await machine.GetOrchestratorAsync();
            if(!orchestratorResult.IsSuccess)throw new InvalidOperationException(orchestratorResult.ErrorMessage);
            var orchestrator=orchestratorResult.Value!;
            long inferenceAllocation=GC.GetTotalAllocatedBytes(true);var inferenceTimer=Stopwatch.StartNew();
            foreach(var item in panel.Cases)
            {
                var request=new LogicalOrchestratorRequest($"P25-cold-{item.Id}",TranslationRoutingFlow.ScenarioId,item.Source,new LogicalExecutionFlags(),new Dictionary<string,object>{{"source_language",panel.SourceLanguage},{"target_language",panel.TargetLanguage},{"topic_domain",panel.TopicDomain}});
                allocation=GC.GetTotalAllocatedBytes(true);timer.Restart();var result=await orchestrator.RunAsync(request);timer.Stop();var flow=result.Value?.FlowResult;
                Raw.Add(new{arm="cold",phase="after",item.Id,item.Bucket,item.Source,inputSha256=Hash(System.Text.Encoding.UTF8.GetBytes(item.Source)),success=result.IsSuccess,error=result.ErrorMessage,errorCode=result.ErrorCode,actual=result.Value?.FinalHumanResult,verdict=result.Value?.OverallVerdict,selectedFlow=result.Value?.SelectedFlowId,adapterId=flow?.Metrics.GetValueOrDefault("adapter_id"),metrics=flow?.Metrics,summary=flow?.Summary,warnings=flow?.Warnings,evidenceIds=flow?.EvidenceIds,selectedTrainingIds="NOT_EXPOSED_BY_ORDINARY_FLOW",elapsedMs=timer.Elapsed.TotalMilliseconds,allocatedBytes=GC.GetTotalAllocatedBytes(true)-allocation});
                Save("raw-outputs.json",Raw);
            }
            inferenceTimer.Stop();Save("inference-receipt.json",new{ordinaryCalls=Raw.Count,elapsedLoopMs=inferenceTimer.Elapsed.TotalMilliseconds,allocatedLoopBytes=GC.GetTotalAllocatedBytes(true)-inferenceAllocation,scope="Loop includes raw serialization; individual call time/alloc in raw records"});
            await Snapshot(machine,"after");process.Refresh();
            Save("cost.json",new{elapsedHarnessMs=total.Elapsed.TotalMilliseconds,cpuMs=process.TotalProcessorTime.TotalMilliseconds,workingSetBytes=process.WorkingSet64,peakWorkingSetBytes=process.PeakWorkingSet64,managedAllocatedBytes=GC.GetTotalAllocatedBytes(true),scope="Cold harness lifetime; includes provenance/load/export/save/24 calls and serialization, excludes build/launcher; descendant sampler separate",memoryTrainingCalls=0,newLessons=0,neuralUpdates=0,neuralModelInstances=0,externalModelCalls=0,ordinaryFlowCalls=Raw.Count,modelLayers="N/A: no neural model",vram="N/A: no GPU calls",declaredUnitInstances=8,declaredFlowInstances=1,sourceInferredUnitFlowDepth=2,actualInnerUnitDepth="NOT_INSTRUMENTED; actual selected Flow/adapter in raw"});
            Save("completion.json",new{status="EXECUTED_NATIVE_COLD_LOAD",utc=DateTime.UtcNow,pid=Environment.ProcessId,ordinaryOutputs=Raw.Count,loadCalls=1,newTrainingCalls=0,newLessons=0,neuralUpdates=0});
            Console.WriteLine($"Native cold load completed; ordinary outputs={Raw.Count}; new training calls=0.");return 0;
        }
        catch(Exception ex){Save("failure.json",new{utc=DateTime.UtcNow,error=ex.ToString(),loadStarted=LoadStarted,ordinaryOutputsSaved=Raw.Count,newTrainingCalls=0});Console.Error.WriteLine(ex);return 2;}
    }
    static async Task Snapshot(TranslationMachine machine,string label)
    {
        long allocation=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();var result=machine.ExportCheckpoint();timer.Stop();
        if(!result.IsSuccess)throw new InvalidOperationException(result.ErrorMessage);
        var state=result.Value!;double exportMs=timer.Elapsed.TotalMilliseconds;long exportAllocated=GC.GetTotalAllocatedBytes(true)-allocation;
        Save(label+"-canonical.json",state with{ExportedAtUtc=DateTimeOffset.UnixEpoch});
        string file=Path.Combine(Out,"states",label+".json");if(File.Exists(file))throw new InvalidOperationException("Refuse overwrite: "+file);
        allocation=GC.GetTotalAllocatedBytes(true);timer.Restart();var saved=await machine.SaveCheckpointAsync(file);timer.Stop();if(!saved.IsSuccess)throw new InvalidOperationException(saved.ErrorMessage);
        var executor=state.Executors.Single(e=>e.Direction==TranslationDirection.EN_RU);
        States.Add(new{label,canonicalSha256=Hash(JsonSerializer.SerializeToUtf8Bytes(state with{ExportedAtUtc=DateTimeOffset.UnixEpoch},Json)),checkpointSha256=Hash(File.ReadAllBytes(file)),checkpointPath=Path.GetRelativePath(Out,file),checkpointBytes=new FileInfo(file).Length,state.Version,state.HasStructuredTraining,state.AccuracyAfterLastBatch,exactCount=executor.ExactSourceMap.Count,phraseCount=executor.PhraseMap.Count,wordCount=executor.WordMap.Count,surfaceWordCount=executor.SurfaceWordMap.Count,knnTriples=state.KnnStore.Entries.Count,historicalIdentities=state.StructuredTrainingIdentities?.Count??0,historicalBatches=state.TrainingHistory.Count,exportMs,exportAllocatedBytes=exportAllocated,saveMs=timer.Elapsed.TotalMilliseconds,saveAllocatedBytes=GC.GetTotalAllocatedBytes(true)-allocation,newTrainingCalls=0});Save("state-receipts.json",States);
    }
    static object CheckProvenance()
    {
        string dll=Native+"/27.TranslationDomain.dll",pdb=Native+"/27.TranslationDomain.pdb";
        if(Hash(File.ReadAllBytes(dll))!=DllSha)throw new InvalidOperationException("DLL changed since P125");
        using var pe=new PEReader(File.OpenRead(dll));var entry=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.CodeView);var cv=pe.ReadCodeViewDebugDirectoryData(entry);
        using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var reader=provider.GetMetadataReader();var id=new BlobContentId(reader.DebugMetadataHeader!.Id);
        if(cv.Guid!=id.Guid||entry.Stamp!=id.Stamp||cv.Age!=1)throw new InvalidOperationException("PDB/DLL mismatch");
        string loaded=typeof(TranslationMachine).Assembly.Location;if(Hash(File.ReadAllBytes(loaded))!=DllSha)throw new InvalidOperationException("Loaded DLL differs");
        var checks=new List<object>();
        foreach(string name in new[]{"TranslationMachine.cs","TranslationTrainedUnits.cs","TranslationUnitContracts.cs","TranslationCheckpointContracts.cs","TranslationRoutingFlow.cs","TranslationDirectionAdapters.cs","TranslationSemanticTokenizer.cs","TranslationMemorySourceLaw.cs"})
        {
            string relative="27.TranslationDomain/"+name;var doc=reader.Documents.Select(h=>reader.GetDocument(h)).Single(d=>reader.GetString(d.Name).Replace('\\','/').EndsWith(relative,StringComparison.OrdinalIgnoreCase));var bytes=File.ReadAllBytes(Repo+"/"+relative);var expected=reader.GetBlobBytes(doc.Hash);var algorithm=reader.GetGuid(doc.HashAlgorithm);
            byte[] actual=algorithm==new Guid("8829d00f-11b8-4213-878b-770e8597ac16")?SHA256.HashData(bytes):algorithm==new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460")?SHA1.HashData(bytes):throw new InvalidOperationException("Unsupported checksum");
            if(!actual.SequenceEqual(expected))throw new InvalidOperationException("Source/PDB mismatch: "+relative);
            checks.Add(new{source=Repo+"/"+relative,sourceSha256=Hash(bytes),pdbDocumentChecksum=Convert.ToHexString(expected).ToLowerInvariant(),sourceMatches=true});
        }
        return new{dll,dllSha256=DllSha,pdb,pdbSha256=Hash(File.ReadAllBytes(pdb)),loaded,loadedHashMatches=true,pdbMatchesDll=true,mvid=typeof(TranslationMachine).Module.ModuleVersionId,checks};
    }
    static void Save(string name,object value)=>File.WriteAllText(Path.Combine(Out,name),JsonSerializer.Serialize(value,Json));
    static string Hash(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    sealed record Panel(string SourceLanguage,string TargetLanguage,string TopicDomain,IReadOnlyList<EvalCase> Cases);
    sealed record EvalCase(string Id,string Bucket,string Source);
}
