using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

// Actual native memory training and the ordinary orchestrator only.
// This executable does not open panel-gold.json or implement a translator/scorer.
internal static class Program
{
    const string Repo="C:/Projects/llm_mvp_core";
    const string Native=Repo+"/27.TranslationDomain/bin/Release/net9.0";
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true,Converters={new JsonStringEnumConverter()}};
    static readonly JsonSerializerOptions UnitJson=new(){Converters={new JsonStringEnumConverter()}};
    static string Out="";
    static readonly List<object> Raw=new(),States=new(),Training=new();
    static async Task<int> Main(string[] args)
    {
        Out=Path.GetFullPath(args[0]);var clock=Stopwatch.StartNew();using var process=Process.GetCurrentProcess();
        try
        {
            Save("native-provenance.json",CheckProvenance());
            var train=JsonSerializer.Deserialize<TrainDoc>(File.ReadAllText(Path.Combine(Out,"train.json")),Json)!;
            var panel=JsonSerializer.Deserialize<Panel>(File.ReadAllText(Path.Combine(Out,"eval-inputs.json")),Json)!;
            if(train.SourceId!="simulation"||train.Lessons.Count!=8||panel.Cases.Count!=24)throw new InvalidOperationException("Frozen input count/provenance mismatch");
            Save("environment.json",new{utc=DateTime.UtcNow,pid=Environment.ProcessId,runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,os=System.Runtime.InteropServices.RuntimeInformation.OSDescription,architecture=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),requestedModel="gpt-6-astra",requestedEffort="ultra",runtimeModelAttestation="NOT_AVAILABLE",loadedAssemblies=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&a.Location.Length>0).Select(a=>new{a.FullName,a.Location,sha256=Hash(File.ReadAllBytes(a.Location))}).ToArray()});
            var machines=new Dictionary<string,TranslationMachine>{{"A",new()},{"B",new()},{"C",new()}};
            var initial=new Dictionary<string,StateReceipt>();
            foreach(var arm in machines.Keys)initial[arm]=await Snapshot(machines[arm],arm+"_initial");
            bool same=initial.Values.Select(s=>s.CanonicalSha256).Distinct().Count()==1;
            Save("initial-equivalence.json",new{equalCanonicalStates=same,excludedField="ExportedAtUtc only",states=initial});
            if(!same)throw new InvalidOperationException("Initial native states differ; refusing training");
            foreach(var arm in machines.Keys){await Evaluate(machines[arm],arm,"before",panel);await Snapshot(machines[arm],arm+"_before");}
            await Train(machines["B"],"B",train,false);await Snapshot(machines["B"],"B_trained");
            await Train(machines["C"],"C",train,true);await Snapshot(machines["C"],"C_trained");
            foreach(var arm in machines.Keys){await Evaluate(machines[arm],arm,"after",panel);await Snapshot(machines[arm],arm+"_after");}
            process.Refresh();
            Save("cost.json",new{elapsedHarnessMs=clock.Elapsed.TotalMilliseconds,cpuMs=process.TotalProcessorTime.TotalMilliseconds,workingSetBytes=process.WorkingSet64,peakWorkingSetBytes=process.PeakWorkingSet64,managedAllocatedBytes=GC.GetTotalAllocatedBytes(true),scope="Harness process lifetime, all arms plus snapshots/serialization. External launcher separately samples descendants. Build and authoring cost not included in these process counters.",neuralUpdates=0,neuralModelInstances=0,externalModelCalls=0,memoryTrainingCalls=Training.Count,ordinaryFlowCalls=Raw.Count,vram="N/A: no GPU calls",modelLayers="N/A: no neural model",declaredUnitInstances=8,declaredFlowInstances=1,declaredOrchestratorKind="InlineTranslationOrchestrator",sourceInferredUnitFlowDepth=2,actualInnerUnitDepth="NOT_INSTRUMENTED; selected Flow/adapter observable only"});
            Save("completion.json",new{status="EXECUTED_NATIVE_MEMORY_AND_ORDINARY_FLOW",utc=DateTime.UtcNow,ordinaryOutputs=Raw.Count,trainingCalls=Training.Count,neuralUpdates=0,coldRestorePerformed=false,scoring="Separate post-output scorer; no gold read by native harness"});
            Console.WriteLine($"Executed {Raw.Count} ordinary outputs and {Training.Count} bounded memory batches; neural updates=0.");return 0;
        }
        catch(Exception ex){Save("failure.json",new{utc=DateTime.UtcNow,error=ex.ToString(),ordinaryOutputsSaved=Raw.Count,trainingCallsSaved=Training.Count});Console.Error.WriteLine(ex);return 2;}
    }
    static async Task Train(TranslationMachine machine,string arm,TrainDoc train,bool swap)
    {
        string SwapAction(string value)=>swap?value.Replace("проверь","__SWAP__",StringComparison.Ordinal).Replace("удали","проверь",StringComparison.Ordinal).Replace("__SWAP__","удали",StringComparison.Ordinal):value;
        string owner=TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);
        var tokenizer=new TranslationSemanticTokenizer();
        var examples=train.Lessons.Select(l=>new TranslationLearningExample(l.Id,owner,TranslationRoutingFlow.FlowId,
            JsonSerializer.Serialize(new ExecutorInput(l.Source,"en","technical"),UnitJson),
            JsonSerializer.Serialize(new ExecutorOutput(SwapAction(l.Chosen),0.95,null,l.PhraseMappings.Select(m=>new ExecutorPhraseMapping(m.SourcePhrase,SwapAction(m.TargetPhrase))).ToArray()),UnitJson),
            JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing action and object - not a translation]",0.1,null),UnitJson),
            "synthetic_missing_translation",tokenizer.Tokenize(l.Source,"en").Signature,"simulation",false)).Where(e=>e.UnitId==owner).ToArray();
        if(examples.Length!=8||examples.Any(e=>e.HeldOut))throw new InvalidOperationException("Training filter failure");
        var batch=new TranslationLearningBatch("P125-enru-memory-01-"+arm,TranslationMachine.DomainTag,examples,new[]{"simulation"});
        Save("training-batch-"+arm+".json",batch);
        var timer=Stopwatch.StartNew();var result=await machine.TrainStructuredBatchAsync(batch);timer.Stop();
        Training.Add(new{arm,corruptedControl=swap,owner,examples=examples.Length,elapsedMs=timer.Elapsed.TotalMilliseconds,result,scope="One actual TrainStructuredBatchAsync call; no retry"});Save("training-receipts.json",Training);
        if(result.IsSuccess && (result.Value!.RowsTrained!=8||!result.Value.PromotedUnitIds.SequenceEqual(new[]{owner})))throw new InvalidOperationException("Unexpected training owner/count");
        // A rejected control is retained as an observed rejection; never bypass admission.
    }
    static async Task Evaluate(TranslationMachine machine,string arm,string phase,Panel panel)
    {
        var orchestratorResult=await machine.GetOrchestratorAsync();
        if(!orchestratorResult.IsSuccess)throw new InvalidOperationException(orchestratorResult.ErrorMessage);
        var orchestrator=orchestratorResult.Value!;
        foreach(var item in panel.Cases)
        {
            var request=new LogicalOrchestratorRequest($"P125-{arm}-{phase}-{item.Id}",TranslationRoutingFlow.ScenarioId,item.Source,new LogicalExecutionFlags(),new Dictionary<string,object>{{"source_language",panel.SourceLanguage},{"target_language",panel.TargetLanguage},{"topic_domain",panel.TopicDomain}});
            var timer=Stopwatch.StartNew();var result=await orchestrator.RunAsync(request);timer.Stop();
            var flow=result.Value?.FlowResult;
            Raw.Add(new{arm,phase,item.Id,item.Bucket,item.Source,inputSha256=Hash(System.Text.Encoding.UTF8.GetBytes(item.Source)),success=result.IsSuccess,error=result.ErrorMessage,errorCode=result.ErrorCode,actual=result.Value?.FinalHumanResult,verdict=result.Value?.OverallVerdict,selectedFlow=result.Value?.SelectedFlowId,adapterId=flow?.Metrics.GetValueOrDefault("adapter_id"),metrics=flow?.Metrics,summary=flow?.Summary,warnings=flow?.Warnings,evidenceIds=flow?.EvidenceIds,selectedTrainingIds="NOT_EXPOSED_BY_ORDINARY_FLOW",elapsedMs=timer.Elapsed.TotalMilliseconds});
        }
        Save("raw-outputs.json",Raw);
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
