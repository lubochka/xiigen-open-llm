using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

// Actual product reader and builder invoked by reflection. No translation or scoring implementation.
internal static class Program
{
    const string Repo="C:/Projects/llm_mvp_core";
    const string Native=Repo+"/27.TranslationDomain/bin/Release/net9.0";
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true,Converters={new JsonStringEnumConverter()}};
    static string Out="";
    static readonly List<object> Raw=new(),States=new();
    static async Task<int> Main(string[] args)
    {
        string root=Path.GetFullPath(args[0]),arm=args[1],tools=Path.GetFullPath(args[2]);
        Out=Path.Combine(root,arm);Directory.CreateDirectory(Out);
        if(File.Exists(Path.Combine(Out,"attempt-started.json")))throw new InvalidOperationException("Arm already attempted");
        Save("attempt-started.json",new{utc=DateTime.UtcNow,arm,pid=Environment.ProcessId,args});
        var clock=Stopwatch.StartNew();using var process=Process.GetCurrentProcess();int trainingCalls=0;
        try
        {
            Save("native-provenance.json",CheckProvenance());
            AssemblyLoadContext.Default.Resolving+=(context,name)=>{string p=Path.Combine(Repo,"27.TranslationDomain.Tools/bin/Release/net9.0",name.Name+".dll");return File.Exists(p)?context.LoadFromAssemblyPath(p):null;};
            var assembly=AssemblyLoadContext.Default.LoadFromAssemblyPath(tools);
            Save("tools-provenance.json",CheckTools(assembly,tools));
            var type=assembly.GetType("TranslationDomainTools.Program",true)!;
            var read=type.GetMethod("ReadTranslationCorpusRowsAsync",BindingFlags.Static|BindingFlags.NonPublic)!;
            var build=type.GetMethod("BuildTranslationContinueExample",BindingFlags.Static|BindingFlags.NonPublic)!;
            async Task<TranslationLearningExample[]> Materialize(string file)
            {
                var task=(Task)read.Invoke(null,new object[]{Path.Combine(root,"inputs",file)})!;await task;
                var rows=(IEnumerable)task.GetType().GetProperty("Result")!.GetValue(task)!;
                return rows.Cast<object>().Select(r=>(TranslationLearningExample)build.Invoke(null,new[]{r})!).ToArray();
            }
            var examples=await Materialize("corpus.jsonl.gz");
            Save("materialized-examples.json",examples);Save("legacy-examples.json",await Materialize("legacy.jsonl.gz"));
            if(examples.Length!=8||examples.Any(e=>e.UnitId!=TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU)||e.HeldOut))throw new InvalidOperationException("Unexpected train material");
            var machine=new TranslationMachine();var initial=await Snapshot(machine,"initial");
            if(arm=="after")
            {
                using var previous=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"before","state-receipts.json")));
                if(previous.RootElement[0].GetProperty("canonicalSha256").GetString()!=initial.CanonicalSha256)throw new InvalidOperationException("Initial state differs");
            }
            var batch=new TranslationLearningBatch("translation-memory-ingress-01",TranslationMachine.DomainTag,examples,examples.Select(e=>e.SourceId).Distinct().ToArray());
            Save("training-batch.json",batch);long allocation=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();trainingCalls++;
            var trained=await machine.TrainStructuredBatchAsync(batch);timer.Stop();
            Save("training-receipt.json",new{elapsedMs=timer.Elapsed.TotalMilliseconds,managedAllocatedBytes=GC.GetTotalAllocatedBytes(true)-allocation,result=trained});
            if(!trained.IsSuccess||trained.Value!.RowsTrained!=8)throw new InvalidOperationException("Training did not admit 8 rows");
            await Snapshot(machine,"trained");
            var panel=JsonSerializer.Deserialize<Panel>(File.ReadAllText(Path.Combine(root,"inputs","eval-inputs.json")),Json)!;
            if(panel.Cases.Count!=24)throw new InvalidOperationException("Unexpected panel");
            var get=await machine.GetOrchestratorAsync();if(!get.IsSuccess)throw new InvalidOperationException(get.ErrorMessage);
            foreach(var item in panel.Cases)
            {
                var request=new LogicalOrchestratorRequest("ingress-"+item.Id,TranslationRoutingFlow.ScenarioId,item.Source,new LogicalExecutionFlags(),new Dictionary<string,object>{{"source_language",panel.SourceLanguage},{"target_language",panel.TargetLanguage},{"topic_domain",panel.TopicDomain}});
                allocation=GC.GetTotalAllocatedBytes(true);timer.Restart();var result=await get.Value!.RunAsync(request);timer.Stop();var flow=result.Value?.FlowResult;
                Raw.Add(new{arm,item.Id,item.Bucket,item.Source,success=result.IsSuccess,error=result.ErrorMessage,errorCode=result.ErrorCode,actual=result.Value?.FinalHumanResult,verdict=result.Value?.OverallVerdict,selectedFlow=result.Value?.SelectedFlowId,adapterId=flow?.Metrics.GetValueOrDefault("adapter_id"),metrics=flow?.Metrics,summary=flow?.Summary,warnings=flow?.Warnings,evidenceIds=flow?.EvidenceIds,elapsedMs=timer.Elapsed.TotalMilliseconds,managedAllocatedBytes=GC.GetTotalAllocatedBytes(true)-allocation});
                Save("raw-outputs.json",Raw);
            }
            await Snapshot(machine,"after-eval");process.Refresh();
            Save("cost.json",new{elapsedHarnessMs=clock.Elapsed.TotalMilliseconds,cpuMs=process.TotalProcessorTime.TotalMilliseconds,workingSetBytes=process.WorkingSet64,peakWorkingSetBytes=process.PeakWorkingSet64,managedAllocatedBytes=GC.GetTotalAllocatedBytes(true),scope="This process; external launcher samples descendants. Build and author work excluded.",trainingCalls,lessons=8,ordinaryFlowCalls=Raw.Count,neuralUpdates=0,neuralModelInstances=0,externalModelCalls=0,vram="N/A",modelLayers="N/A: no neural model",declaredUnitInstances=8,declaredFlowInstances=1,sourceInferredUnitFlowDepth=2,actualInnerUnitDepth="NOT_INSTRUMENTED"});
            Save("environment.json",new{utc=DateTime.UtcNow,pid=Environment.ProcessId,runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,os=System.Runtime.InteropServices.RuntimeInformation.OSDescription,requestedModel="gpt-6-astra",requestedEffort="ultra",runtimeModelAttestation="NOT_AVAILABLE",loadedAssemblies=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&a.Location.Length>0).Select(a=>new{a.FullName,a.Location,sha256=Hash(File.ReadAllBytes(a.Location))}).ToArray()});
            Save("completion.json",new{status="NATIVE_READER_BUILDER_TRAIN_FLOW",trainingCalls,ordinaryFlowCalls=Raw.Count});
            Console.WriteLine(arm+": 8 lessons, "+Raw.Count+" ordinary responses");return 0;
        }
        catch(Exception ex){Save("failure.json",new{error=ex.ToString(),trainingCalls,ordinaryResponses=Raw.Count});Console.Error.WriteLine(ex);return 2;}
    }
    static object CheckTools(Assembly assembly,string dll)
    {
        string pdb=Path.ChangeExtension(dll,".pdb"),source=Repo+"/27.TranslationDomain.Tools/Program.cs";
        using var pe=new PEReader(File.OpenRead(dll));var entry=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.CodeView);var cv=pe.ReadCodeViewDebugDirectoryData(entry);
        using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var reader=provider.GetMetadataReader();var id=new BlobContentId(reader.DebugMetadataHeader!.Id);
        if(cv.Guid!=id.Guid||entry.Stamp!=id.Stamp||cv.Age!=1)throw new InvalidOperationException("Tools PDB/DLL mismatch");
        var doc=reader.Documents.Select(h=>reader.GetDocument(h)).Single(d=>reader.GetString(d.Name).Replace('\\','/').EndsWith("27.TranslationDomain.Tools/Program.cs",StringComparison.OrdinalIgnoreCase));
        var expected=reader.GetBlobBytes(doc.Hash);var bytes=File.ReadAllBytes(source);
        if(reader.GetGuid(doc.HashAlgorithm)!=new Guid("8829d00f-11b8-4213-878b-770e8597ac16")||!SHA256.HashData(bytes).SequenceEqual(expected))throw new InvalidOperationException("Tools source/PDB mismatch");
        if(Hash(File.ReadAllBytes(assembly.Location))!=Hash(File.ReadAllBytes(dll)))throw new InvalidOperationException("Loaded Tools differs");
        return new{dll,dllSha256=Hash(File.ReadAllBytes(dll)),pdb,pdbSha256=Hash(File.ReadAllBytes(pdb)),source,sourceSha256=Hash(bytes),assembly.Location,mvid=assembly.ManifestModule.ModuleVersionId,sourceMatches=true,pdbMatches=true};
    }
    static async Task<StateReceipt> Snapshot(TranslationMachine machine,string label)
    {
        var result=machine.ExportCheckpoint();if(!result.IsSuccess)throw new InvalidOperationException(result.ErrorMessage);var state=result.Value!;
        string file=Path.Combine(Out,"states",label+".json");if(File.Exists(file))throw new InvalidOperationException("Refuse checkpoint overwrite: "+file);
        var saved=await machine.SaveCheckpointAsync(file);if(!saved.IsSuccess)throw new InvalidOperationException(saved.ErrorMessage);
        var executor=state.Executors.Single(x=>x.Direction==TranslationDirection.EN_RU);
        var frozen=new{state.SemanticTokenizer,state.QualityVerifier,otherExecutors=state.Executors.Where(x=>x.Direction!=TranslationDirection.EN_RU).ToArray()};
        var receipt=new StateReceipt(label,Hash(JsonSerializer.SerializeToUtf8Bytes(state with{ExportedAtUtc=DateTimeOffset.UnixEpoch},Json)),Hash(JsonSerializer.SerializeToUtf8Bytes(new{executor,state.KnnStore},Json)),Hash(JsonSerializer.SerializeToUtf8Bytes(frozen,Json)),state.Version,state.HasStructuredTraining,executor.ExactSourceMap.Count,executor.PhraseMap.Count,executor.WordMap.Count,executor.SurfaceWordMap.Count,state.KnnStore.Entries.Count,state.StructuredTrainingIdentities?.Count??0,state.TrainingHistory.Count,Path.GetRelativePath(Out,file),new FileInfo(file).Length,Hash(File.ReadAllBytes(file)));
        States.Add(receipt);Save("state-receipts.json",States);return receipt;
    }
    static object CheckProvenance()
    {
        string dll=Native+"/27.TranslationDomain.dll",pdb=Native+"/27.TranslationDomain.pdb";
        using var pe=new PEReader(File.OpenRead(dll));var entry=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.CodeView);var cv=pe.ReadCodeViewDebugDirectoryData(entry);
        using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var reader=provider.GetMetadataReader();var id=new BlobContentId(reader.DebugMetadataHeader!.Id);
        if(cv.Guid!=id.Guid||entry.Stamp!=id.Stamp||cv.Age!=1)throw new InvalidOperationException("PDB/DLL mismatch");
        string loaded=typeof(TranslationMachine).Assembly.Location;if(Hash(File.ReadAllBytes(loaded))!=Hash(File.ReadAllBytes(dll)))throw new InvalidOperationException("Loaded DLL differs");
        var checks=new List<object>();
        // TranslationKnnStore is declared in TranslationUnitContracts.cs, checked below.
        foreach(string name in new[]{"TranslationMachine.cs","TranslationTrainedUnits.cs","TranslationUnitContracts.cs","TranslationCheckpointContracts.cs","TranslationRoutingFlow.cs","TranslationDirectionAdapters.cs","TranslationSemanticTokenizer.cs","TranslationMemorySourceLaw.cs"})
        {
            string relative="27.TranslationDomain/"+name;var doc=reader.Documents.Select(h=>reader.GetDocument(h)).Single(d=>reader.GetString(d.Name).Replace('\\','/').EndsWith(relative,StringComparison.OrdinalIgnoreCase));var bytes=File.ReadAllBytes(Repo+"/"+relative);var expected=reader.GetBlobBytes(doc.Hash);var algorithm=reader.GetGuid(doc.HashAlgorithm);
            byte[] actual=algorithm==new Guid("8829d00f-11b8-4213-878b-770e8597ac16")?SHA256.HashData(bytes):algorithm==new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460")?SHA1.HashData(bytes):throw new InvalidOperationException("Unsupported checksum");
            if(!actual.SequenceEqual(expected))throw new InvalidOperationException("Source/PDB mismatch: "+relative);
            checks.Add(new{source=Repo+"/"+relative,sourceSha256=Hash(bytes),pdbDocumentChecksum=Convert.ToHexString(expected).ToLowerInvariant(),sourceMatches=true});
        }
        return new{dll,dllSha256=Hash(File.ReadAllBytes(dll)),pdb,pdbSha256=Hash(File.ReadAllBytes(pdb)),loaded,loadedHashMatches=true,pdbMatchesDll=true,mvid=typeof(TranslationMachine).Module.ModuleVersionId,checks};
    }
    static void Save(string name,object value)=>File.WriteAllText(Path.Combine(Out,name),JsonSerializer.Serialize(value,Json));
    static string Hash(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    sealed record TrainDoc(string SourceId,string SourceFixture,string SourceSha256,IReadOnlyList<Lesson> Lessons);
    sealed record Lesson(string Id,string Source,string Chosen,IReadOnlyList<Mapping> PhraseMappings);
    sealed record Mapping(string SourcePhrase,string TargetPhrase);
    sealed record Panel(string SourceLanguage,string TargetLanguage,string TopicDomain,IReadOnlyList<EvalCase> Cases);
    sealed record EvalCase(string Id,string Bucket,string Source);
    sealed record StateReceipt(string Label,string CanonicalSha256,string MemorySha256,string FrozenNonExecutorSha256,string Version,bool HasStructuredTraining,int ExactCount,int PhraseCount,int WordCount,int SurfaceWordCount,int KnnTriples,int StructuredIdentities,int TrainingBatches,string CheckpointPath,long CheckpointBytes,string CheckpointSha256);
}
