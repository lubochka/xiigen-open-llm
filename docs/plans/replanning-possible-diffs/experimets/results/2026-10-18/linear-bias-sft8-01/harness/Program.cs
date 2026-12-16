using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TensorCore.Core;
using TensorCore.Layers;
using Parameter = TensorCore.Layers.Parameter;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using ModelServer;
using TrainableRouter.Training;
using ContinuousLearning;
using Inference;

internal static class Program
{
 const string Repo="C:/Projects/llm_mvp_core";
 const string Native=Repo+"/27.TranslationDomain.Tools/bin/Release/net9.0";
 const string Checkpoint=Repo+"/training-artifacts/experiments/code-documentation-simulation/simulation-csharp-main500-20261015-01/checkpoints/dpo_policy_step_000050.bin";
 const string C50="6f4d0284ea823ba99932b0f28576855c14205703115b48c983c7a9f03749179b";
 const string ConfigHash="e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
 static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true,Converters={new JsonStringEnumConverter()}};
 static string Out="";
 static readonly List<object> Steps=new(),Raw=new();
 static int Main(string[] args)
 {
  string root=Path.GetFullPath(args[0]),arm=args[1],tensorDll=Path.GetFullPath(args[2]);Out=Path.Combine(root,arm);Directory.CreateDirectory(Out);
  if(File.Exists(Path.Combine(Out,"started.json")))throw new InvalidOperationException("Existing attempt: no repeated unknown training");
  Save("started.json",new{arm,pid=Environment.ProcessId,utc=DateTime.UtcNow,args});var total=Stopwatch.StartNew();using var process=Process.GetCurrentProcess();int issued=0;
  try
  {
   Save("native-provenance.json",new[]{
    Guard(typeof(Tensor).Assembly,tensorDll,new[]{"00.TensorCore/Layers/Embedding.cs","00.TensorCore/Core/Tensor.cs","00.TensorCore/Core/TensorOps.cs","00.TensorCore/Layers/Linear.cs"}),
    Guard(typeof(Trainer).Assembly,Native+"/TrainingLoop.dll",new[]{"04.TrainingLoop/Trainer.cs","04.TrainingLoop/Optimizers/AdamW.cs","04.TrainingLoop/Schedulers/CosineWithWarmup.cs"}),
    Guard(typeof(LlmModel).Assembly,Native+"/TransformerModel.dll",new[]{"03.TransformerModel/LlmModel.cs","03.TransformerModel/Layers/RmsNorm.cs"}),
    Guard(typeof(TextGenerator).Assembly,Native+"/Inference.dll",new[]{"09.Inference/TextGenerator.cs"}),
    Guard(typeof(CodeDocumentationGenerationConfiguration).Assembly,Native+"/ModelServer.dll",new[]{"25.ModelServer/ContinuousLearning/CodeDocumentationGenerationConfiguration.cs"}),
    Guard(typeof(CodeDocumentationRepositoryOwnedModelCheckpointStartService).Assembly,Native+"/TrainableRouter.dll",new[]{"26.TrainableRouter/Training/CodeDocumentationRepositoryOwnedModelCheckpointStartService.cs"}),
    Guard(typeof(SimulationEnRuPrompt).Assembly,Native+"/ContinuousLearning.dll",new[]{"14.ContinuousLearning/Training/SimulationEnRuContinuation.cs"})});
   if(HashFile(Checkpoint)!=C50)throw new InvalidOperationException("C50 source changed");
   var verified=CodeDocumentationGenerationConfiguration.ReadVerified(n=>n switch{"XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED"=>"true","XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256"=>ConfigHash,_=>null},Repo);
   if(!verified.IsSuccess)throw new InvalidOperationException(verified.ErrorCode);var options=verified.Value!;
   var timer=Stopwatch.StartNew();var loaded=CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(options.StartRequest);
   if(!loaded.IsSuccess)throw new InvalidOperationException(loaded.ErrorCode);var model=loaded.Value!.Model;
   using(var stream=File.OpenRead(Checkpoint)){var validation=LlmModel.ValidateFullCheckpointArtifact(stream,model.Config,new FullCheckpointLoraTopology(options.StartRequest.LoraConfig!.Rank,options.StartRequest.LoraConfig.TargetModules),stream.Length,CancellationToken.None);if(!validation.IsSuccess)throw new InvalidOperationException(validation.ErrorCode);stream.Position=0;model.LoadCheckpoint(stream);}timer.Stop();
   var entries=model.GetCheckpointParameterEntries();if(entries.Count!=55||model.Config.NumLayers!=4)throw new InvalidOperationException("Unexpected saved topology");
   foreach(var entry in entries)entry.Parameter.Value.RequiresGrad=true;
   var optimizer=new AdamW(.9f,.95f,0f,1e-8f);
   var config=new TrainingConfig{BatchSize=1,MaxLr=1e-5f,MinLr=1e-5f,WarmupSteps=0,TotalSteps=8,GradClipNorm=1f,WeightDecay=0f,RootInitializationSeed=20261014};var trainer=new Trainer(config);
   var rng=model.CaptureRandomState("f220de4520adbec3ddb8c23eabb0d485f6bb052f0c0dc9a50a8a5d9c3448cbfb","4df9bab2d5115d8368c3f36fdf6c4f31ba8ed43bb65200c41a5c563795d02c35",0);
   var initial=new{source=Checkpoint,sourceSha256=C50,modelConfig=model.Config,trainableTensorCount=entries.Count(e=>e.Parameter.Value.RequiresGrad),baseTensorCount=model.BaseParameters.Count,parameterCount=entries.Sum(e=>(long)e.Parameter.Value.Data.Length),weightsSha256=Fingerprint(entries),rngSha256=Hash(JsonSerializer.SerializeToUtf8Bytes(rng,Json)),rng,tokenizerSha256=options.Tokenizer.ComputeStateSha256(),dropout=options.StartRequest.LoraConfig!.Dropout,optimizerStep=0,trainingConfig=config,loadMs=timer.Elapsed.TotalMilliseconds};
   Save("initial-state.json",initial);
   if(arm=="after"){using var old=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"before/initial-state.json")));foreach(var pair in new[]{("weightsSha256",initial.weightsSha256),("rngSha256",initial.rngSha256),("tokenizerSha256",initial.tokenizerSha256)})if(old.RootElement.GetProperty(pair.Item1).GetString()!=pair.Item2)throw new InvalidOperationException("Initial mismatch "+pair.Item1);}
   var train=JsonSerializer.Deserialize<TrainDoc>(File.ReadAllText(Path.Combine(root,"inputs/train.json")),Json)!;
   var panel=JsonSerializer.Deserialize<Panel>(File.ReadAllText(Path.Combine(root,"inputs/eval-inputs.json")),Json)!;
   if(train.Lessons.Count!=8||panel.Cases.Count!=24)throw new InvalidOperationException("Input count mismatch");
   var material=train.Lessons.Select(l=>{var prompt=SimulationEnRuPrompt.Build(l.Source);var p=options.Tokenizer.Encode(prompt).ToArray();var c=options.Tokenizer.Encode(l.Chosen).ToArray();if(options.Tokenizer.Decode(p.ToList())!=prompt||options.Tokenizer.Decode(c.ToList())!=l.Chosen)throw new InvalidOperationException("Lossy tokenizer");return new LessonMaterial(l.Id,l.Source,l.Chosen,prompt,p,c,p.Concat(c).ToArray());}).ToArray();Save("training-material.json",material);
   if(arm=="after"&&!File.ReadAllBytes(Path.Combine(root,"before/training-material.json")).SequenceEqual(File.ReadAllBytes(Path.Combine(Out,"training-material.json"))))throw new InvalidOperationException("Training token IDs differ");
   var originals=entries.ToDictionary(e=>e.Key,e=>e.Parameter.Value.Data.ToArray());var embedding=((Embedding)typeof(LlmModel).GetField("_tokenEmbedding",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(model)!).Weight;
   Console.WriteLine($"{arm}: loaded full C50, {entries.Count} trainable tensors, {model.Config.NumLayers} blocks, starting 8 updates");
   foreach(var lesson in material)
   {
    var before=embedding.Value.Data.ToArray();timer.Restart();issued++;Save("issued-step.json",new{issued,lesson.Id,utc=DateTime.UtcNow});
    float loss=trainer.TrainSupervisedNextTokenStep(model,optimizer,lesson.TokenIds,1f);timer.Stop();
    var delta=Delta(before,embedding.Value.Data);var step=new{step=issued,lesson.Id,tokens=lesson.TokenIds.Length,loss,elapsedMs=timer.Elapsed.TotalMilliseconds,embeddingDelta=delta,optimizer=OptimizerReceipt(optimizer,embedding),process=Memory()};Steps.Add(step);Save("training-steps.json",Steps);Console.WriteLine(JsonSerializer.Serialize(step,Json));
   }
   Save("parameter-updates.json",entries.Select(e=>new{e.Key,trainable=e.Parameter.Value.RequiresGrad,delta=Delta(originals[e.Key],e.Parameter.Value.Data)}).ToArray());
   model.SaveCheckpoint(Path.Combine(Out,"trained.bin"));Save("trained-state.json",new{weightsSha256=Fingerprint(entries),checkpointSha256=HashFile(Path.Combine(Out,"trained.bin")),checkpointBytes=new FileInfo(Path.Combine(Out,"trained.bin")).Length,steps=issued});
   foreach(var entry in entries)entry.Parameter.Value.Grad=null;
   var first=material[0].TokenIds;var logits=model.Forward(new Tensor(first.Take(first.Length-1).Select(x=>(float)x).ToArray(),new TensorShape(1,first.Length-1)),training:true);
   typeof(Trainer).GetMethod("BackwardLoss",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{logits,first.Skip(1).ToArray(),1f/(first.Length-1)});
   var reached=Reachable(logits);Save("native-gradient-probe.json",new{additionalForwardBackward=1,optimizerCalls=0,sourceLesson=material[0].Id,graphNodes=reached.Count,parameters=entries.Select(e=>new{e.Key,reachable=reached.Contains(e.Parameter.Value),gradNull=e.Parameter.Grad is null,gradient=e.Parameter.Grad is {} g?Stats(g.Data):null}).ToArray()});
   foreach(var entry in entries){entry.Parameter.Value.Grad=null;entry.Parameter.Value.RequiresGrad=false;}
   foreach(var item in panel.Cases)
   {
    string prompt=SimulationEnRuPrompt.Build(item.Source);timer.Restart();var result=new TextGenerator(model,options.Tokenizer).GenerateDetailed(prompt,48,0,0,1,20261014,null,CancellationToken.None);timer.Stop();
    Raw.Add(new{item.Id,item.Bucket,item.Source,prompt,actual=result.Text,receipt=result,elapsedMs=timer.Elapsed.TotalMilliseconds});Save("raw-outputs.json",Raw);Console.WriteLine($"{arm}: response {Raw.Count}/24 {item.Id}, {result.GeneratedTokenCount} tokens, {timer.Elapsed.TotalMilliseconds:F1} ms");
   }
   ComponentGuard();process.Refresh();
   Save("cost.json",new{elapsedHarnessMs=total.Elapsed.TotalMilliseconds,cpuMs=process.TotalProcessorTime.TotalMilliseconds,peakWorkingSetBytes=process.PeakWorkingSet64,workingSetBytes=process.WorkingSet64,managedAllocatedBytes=GC.GetTotalAllocatedBytes(true),steps=issued,answers=Raw.Count,additionalDiagnosticForwardBackward=1,neuralBlocks=model.Config.NumLayers,trainableTensorsDuringSft=55,unitFlow="N/A: direct native SFT and TextGenerator consumer",vram="N/A: CPU",scope="Own process, not complete author/build/group cost"});
   Save("environment.json",new{pid=Environment.ProcessId,runtime=RuntimeInformation.FrameworkDescription,os=RuntimeInformation.OSDescription,requestedModel="gpt-6-astra",requestedEffort="ultra",runtimeModelAttestation="NOT_AVAILABLE",assemblies=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&a.Location.Length>0).Select(a=>new{a.FullName,a.Location,sha256=HashFile(a.Location)}).ToArray()});
   Save("completion.json",new{status="NATIVE_FULL_MODEL_SFT8_AND_GENERATION",steps=issued,answers=Raw.Count,sourceCheckpointUnchanged=HashFile(Checkpoint)==C50,modelAfterGeneration=Fingerprint(entries)});return 0;
  }
  catch(Exception ex){Save("failure.json",new{error=ex.ToString(),issuedSteps=issued,completedSteps=Steps.Count,answers=Raw.Count});Console.Error.WriteLine(ex);return 2;}
 }
 static object OptimizerReceipt(AdamW optimizer,Parameter embedding)
 {
  var type=typeof(AdamW);var state=(IDictionary)type.GetField("_state",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(optimizer)!;var item=state[embedding];
  return new{step=type.GetField("_step",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(optimizer),stateEntries=state.Count,embeddingHasState=item is not null,embeddingFirstMoment=item is null?null:Stats((float[])item.GetType().GetField("Item1")!.GetValue(item)!),weightDecay=optimizer.WeightDecay};
 }
 static HashSet<Tensor> Reachable(Tensor root)
 {
  var result=new HashSet<Tensor>(ReferenceEqualityComparer.Instance);var children=typeof(Tensor).GetProperty("Children",BindingFlags.Instance|BindingFlags.NonPublic)!;
  void Visit(Tensor x){if(!result.Add(x))return;foreach(var child in (IEnumerable<Tensor>)children.GetValue(x)!)Visit(child);}Visit(root);return result;
 }
 static void ComponentGuard()
 {
  var layer=new Embedding(4,2);var values=new float[]{.1f,.2f,.3f,.4f,.5f,.6f,.7f,.8f};Array.Copy(values,layer.Weight.Value.Data,8);var ids=new Tensor(new float[]{1,1,2},new TensorShape(1,3));var upstream=new Tensor(new float[]{1,2,3,-1,-2,4},new TensorShape(1,3,2));
  layer.Weight.Value.RequiresGrad=true;var output=layer.Forward(ids);TensorOps.Sum(TensorOps.Multiply(output,upstream)).Backward();var grad=layer.Weight.Grad?.Data.ToArray();var rows=new List<object>();
  foreach(float h in new[]{.01f,.003f,.001f})for(int i=0;i<8;i++){float old=values[i];layer.Weight.Value.Data[i]=old+h;float plus=TensorOps.Sum(TensorOps.Multiply(layer.Forward(ids),upstream)).Data[0];layer.Weight.Value.Data[i]=old-h;float minus=TensorOps.Sum(TensorOps.Multiply(layer.Forward(ids),upstream)).Data[0];layer.Weight.Value.Data[i]=old;double numeric=(plus-minus)/(2d*h);double oracle=new double[]{0,0,4,1,-2,4,0,0}[i];double? error=grad is null?null:Math.Abs(grad[i]-numeric);rows.Add(new{coordinate=i,h,numeric,oracle,analytic=grad is null?(double?)null:grad[i],absError=error,pass=error is {} e&&(e<=3e-4||e/Math.Max(1e-7,Math.Max(Math.Abs(numeric),Math.Abs(grad![i])))<=5e-3)});}
  layer.Weight.Value.Grad=null;layer.Weight.Value.RequiresGrad=false;TensorOps.Sum(TensorOps.Multiply(layer.Forward(ids),upstream)).Backward();Save("component-guard.json",new{gradNull=grad is null,gradient=grad,frozenGradNull=layer.Weight.Grad is null,rows});
 }
 static object Guard(Assembly assembly,string dll,string[] sources)
 {
  string pdb=Path.ChangeExtension(dll,".pdb");using var pe=new PEReader(File.OpenRead(dll));var entry=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.CodeView);var cv=pe.ReadCodeViewDebugDirectoryData(entry);using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var reader=provider.GetMetadataReader();var id=new BlobContentId(reader.DebugMetadataHeader!.Id);
  if(cv.Guid!=id.Guid||entry.Stamp!=id.Stamp||cv.Age!=1||HashFile(assembly.Location)!=HashFile(dll))throw new InvalidOperationException("Native DLL/PDB/load mismatch: "+dll);
  var checks=sources.Select(s=>{var doc=reader.Documents.Select(h=>reader.GetDocument(h)).Single(d=>reader.GetString(d.Name).Replace('\\','/').EndsWith(s,StringComparison.OrdinalIgnoreCase));var expected=reader.GetBlobBytes(doc.Hash);var bytes=File.ReadAllBytes(Repo+"/"+s);if(reader.GetGuid(doc.HashAlgorithm)!=new Guid("8829d00f-11b8-4213-878b-770e8597ac16")||!SHA256.HashData(bytes).SequenceEqual(expected))throw new InvalidOperationException("Stale native source: "+s);return new{source=s,sha256=Hash(bytes),matches=true};}).ToArray();
  return new{dll,sha256=HashFile(dll),pdb,pdbSha256=HashFile(pdb),loaded=assembly.Location,checks};
 }
 static object Delta(float[] before,float[] after){int changed=0;double max=0,l2=0;for(int i=0;i<before.Length;i++){double d=(double)after[i]-before[i];if(d!=0)changed++;max=Math.Max(max,Math.Abs(d));l2+=d*d;}return new{changed,maxAbs=max,l2=Math.Sqrt(l2)};}
 static object Stats(float[] values)=>new{elements=values.Length,nonzero=values.Count(v=>v!=0),finite=values.All(float.IsFinite),maxAbs=values.Max(v=>Math.Abs((double)v)),l2=Math.Sqrt(values.Sum(v=>(double)v*v)),sha256=Hash(MemoryMarshal.AsBytes(values.AsSpan()).ToArray())};
 static object Memory(){using var p=Process.GetCurrentProcess();return new{workingSetBytes=p.WorkingSet64,peakWorkingSetBytes=p.PeakWorkingSet64};}
 static string Fingerprint(IReadOnlyList<LlmCheckpointParameterEntry> entries){using var h=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);foreach(var e in entries){h.AppendData(Encoding.UTF8.GetBytes(e.Key));h.AppendData(MemoryMarshal.AsBytes(e.Parameter.Value.Data.AsSpan()));}return Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant();}
 static string HashFile(string p)=>Hash(File.ReadAllBytes(p));
 static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
 static void Save(string n,object value)=>File.WriteAllText(Path.Combine(Out,n),JsonSerializer.Serialize(value,Json));
 sealed record TrainDoc(IReadOnlyList<Lesson> Lessons);
 sealed record Lesson(string Id,string Source,string Chosen);
 sealed record Panel(IReadOnlyList<Case> Cases);
 sealed record Case(string Id,string Bucket,string Source);
 sealed record LessonMaterial(string Id,string Source,string Chosen,string Prompt,int[] PromptIds,int[] ChosenIds,int[] TokenIds);
}
