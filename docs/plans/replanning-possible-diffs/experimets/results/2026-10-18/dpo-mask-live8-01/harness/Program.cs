using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using TensorCore.Core;
using TransformerModel;
using ModelServer;
using TrainableRouter.Training;
using Inference;
using RichPair=ContinuousLearning.DpoPair;

internal static class Program
{
 const string Repo="C:/Projects/llm_mvp_core";
 const string Checkpoint=Repo+"/training-artifacts/experiments/code-documentation-simulation/simulation-csharp-main500-20261015-01/checkpoints/dpo_policy_step_000050.bin";
 const string C50="6f4d0284ea823ba99932b0f28576855c14205703115b48c983c7a9f03749179b";
 const string ConfigHash="e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
 const string Topology="f220de4520adbec3ddb8c23eabb0d485f6bb052f0c0dc9a50a8a5d9c3448cbfb",LoraIdentity="4df9bab2d5115d8368c3f36fdf6c4f31ba8ed43bb65200c41a5c563795d02c35";
 static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true,Converters={new JsonStringEnumConverter()}};
 static string Out="";static readonly List<object> Steps=new(),Raw=new();
 static T Require<T>(OperationResult<T> result)=>result.IsSuccess?result.Value!:throw new InvalidOperationException(result.ErrorCode);
 static int Main(string[] args)
 {
  string root=Path.GetFullPath(args[0]),arm=args[1],dpoDll=Path.GetFullPath(args[2]),native=Path.Combine(root,"native-runtime");Out=Path.Combine(root,arm);Directory.CreateDirectory(Out);
  if(File.Exists(Path.Combine(Out,"started.json")))throw new Exception("Existing attempt; no unknown repeat");
  Save("started.json",new{arm,pid=Environment.ProcessId,args,utc=DateTime.UtcNow});var total=Stopwatch.StartNew();int issued=0;
  try
  {
   Save("native-provenance.json",new[]{
    Guard(typeof(DpoTrainer).Assembly,dpoDll,new[]{"11.DPO/DpoTrainer.cs","11.DPO/Models/DpoBatch.cs","11.DPO/Models/DpoExactPairMaterial.cs","11.DPO/Models/DpoTrainerPairAdmission.cs"}),
    Guard(typeof(Tensor).Assembly,native+"/TensorCore.dll",new[]{"00.TensorCore/Layers/Embedding.cs","00.TensorCore/Layers/Linear.cs","00.TensorCore/Core/Tensor.cs","00.TensorCore/Core/TensorOps.cs"}),
    Guard(typeof(RichPair).Assembly,native+"/ContinuousLearning.dll",new[]{"14.ContinuousLearning/Core/DpoTrainingGovernance.cs","14.ContinuousLearning/Core/LegalTrainingTeacherBoundary.cs","14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs","14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs"}),
    Guard(typeof(LogicalDpoPreparedBatchMaterializer).Assembly,native+"/CapabilityTraining.dll",new[]{"18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs"}),
    Guard(typeof(LlmModel).Assembly,native+"/TransformerModel.dll",new[]{"03.TransformerModel/LlmModel.cs"}),
    Guard(typeof(TextGenerator).Assembly,native+"/Inference.dll",new[]{"09.Inference/TextGenerator.cs"}),
    Guard(typeof(CodeDocumentationGenerationConfiguration).Assembly,native+"/ModelServer.dll",new[]{"25.ModelServer/ContinuousLearning/CodeDocumentationGenerationConfiguration.cs"}),
    Guard(typeof(CodeDocumentationRepositoryOwnedModelCheckpointStartService).Assembly,native+"/TrainableRouter.dll",new[]{"26.TrainableRouter/Training/CodeDocumentationRepositoryOwnedModelCheckpointStartService.cs"})});
   ComponentGuard();if(HashFile(Checkpoint)!=C50)throw new Exception("C50 changed");
   var timer=Stopwatch.StartNew();var options=Require(CodeDocumentationGenerationConfiguration.ReadVerified(n=>n switch{"XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED"=>"true","XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256"=>ConfigHash,_=>null},Repo));
   LlmModel Load(){var m=Require(CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(options.StartRequest)).Model;using var s=File.OpenRead(Checkpoint);var check=LlmModel.ValidateFullCheckpointArtifact(s,m.Config,new FullCheckpointLoraTopology(options.StartRequest.LoraConfig!.Rank,options.StartRequest.LoraConfig.TargetModules),s.Length,CancellationToken.None);if(!check.IsSuccess)throw new Exception(check.ErrorCode);s.Position=0;m.LoadCheckpoint(s);return m;}
   var policy=Load();var reference=Load();foreach(var p in reference.Parameters())p.Value.RequiresGrad=false;
   var entries=policy.GetCheckpointParameterEntries();var referenceEntries=reference.GetCheckpointParameterEntries();var trainable=entries.Where(e=>e.Parameter.Value.RequiresGrad).ToArray();var baseEntries=entries.Where(e=>!e.Parameter.Value.RequiresGrad).ToArray();
   if(entries.Count!=55||policy.Config.NumLayers!=4||trainable.Length!=16||baseEntries.Length!=39||options.StartRequest.LoraConfig!.Dropout!=0)throw new Exception("Unexpected native LoRA topology/trainable set");
   string initialAll=Fingerprint(entries),initialReference=Fingerprint(referenceEntries),initialBase=Fingerprint(baseEntries);if(initialAll!=initialReference)throw new Exception("Policy/reference source differs");timer.Stop();double loadMs=timer.Elapsed.TotalMilliseconds;
   var pairs=File.ReadLines(Path.Combine(root,"inputs/train8.jsonl")).Select(s=>JsonSerializer.Deserialize<Row>(s,Json)!).ToArray();if(pairs.Length!=8)throw new Exception("Expected 8 frozen pairs");
   var governance=new TrainingDataGovernanceDecision(true,false,new[]{"sha256:"+HashFile(Path.Combine(root,"inputs/train8.jsonl"))});
   var rich=pairs.Select(r=>new RichPair(r.Prompt,r.Chosen,r.Rejected,"translation",new DateTimeOffset(2026,10,18,0,0,0,TimeSpan.Zero)){GovernanceDecision=governance,ChosenAuthorship=new(DpoPairSideAuthorKind.DeterministicGenerator),RejectedAuthorship=new(DpoPairSideAuthorKind.DeterministicGenerator)}).ToArray();
   Require(TrainingDataGovernanceAdmission.Validate(rich));var content=Require(DpoPairTrainingContentAuthority.Project(rich));
   var preferences=rich.Select(r=>new LogicalDpoPreferenceExample(r.Prompt,r.Chosen,r.Rejected){ChosenAuthorKind=r.ChosenAuthorship!.AuthorKind,RejectedAuthorKind=r.RejectedAuthorship!.AuthorKind}).ToArray();
   var prepared=Require(LogicalDpoPreparedBatchMaterializer.Prepare(preferences,options.Tokenizer));
   var capture=typeof(DpoExactPairMaterial).GetMethod("CaptureAndValidate",BindingFlags.Static|BindingFlags.NonPublic)!;
   var material=new List<object>();var batches=prepared.Select((v,i)=>{var exact=v.Batch;var m=exact.ExactMaterial!;var cm=exact.ChosenResponseMask!.Data.ToArray();var rm=exact.RejectedResponseMask!.Data.ToArray();cm[m.PromptLength]=.25f;rm[m.PromptLength]=.25f;
    var batch=new DpoBatch{ChosenIds=exact.ChosenIds,RejectedIds=exact.RejectedIds,ChosenMask=new Tensor(cm,exact.ChosenMask.Shape),RejectedMask=new Tensor(rm,exact.RejectedMask.Shape),Admission=exact.Admission,MaterialVersion=DpoExactPairMaterial.LegacyVersion};
    var captured=(DpoBatch)capture.Invoke(null,new object?[]{batch,policy.Config.VocabSize,policy.Config.ContextLen,null,DpoExactPairMaterial.LegacyVersion})!;
    material.Add(new{pairs[i].Id,pairs[i].Prompt,pairs[i].Chosen,pairs[i].Rejected,m.PromptLength,m.ChosenLength,m.RejectedLength,m.SequenceLength,sourceExactDigest=m.DigestSha256,version=captured.MaterialVersion,admission=captured.Admission,chosenIds=captured.ChosenIds.Data,rejectedIds=captured.RejectedIds.Data,chosenMask=captured.ChosenMask.Data,rejectedMask=captured.RejectedMask.Data});return captured;}).ToArray();Save("training-material.json",material);
   var legal=Require(LegalTrainingTeacherAdmissionAuthority.Create([],0,SHA256.HashData(Encoding.UTF8.GetBytes("dpo-mask-live8-01-local-programmatic-owner"))));bool live=true;
   var authority=ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(legal.ValidateBatch,()=>live,null,legal.SealLogicalCapabilityReplay,legal.VerifyLogicalCapabilityReplay,legal.SealLogicalCapabilityExecutableManifest,legal.VerifyLogicalCapabilityExecutableManifest,legal.ValidateBatch);
   using var lease=Require(((IServerOwnedDpoTrainingLeaseBroker)authority).AcquireTranslationTrainingLease(content,"dpo-mask-live8-01-"+arm));
   var mutation=Require(lease.IssueDpoTrainerMutationAdmissionCapability());
   var trainer=new DpoTrainer(policy,reference,Path.Combine(Out,"checkpoints"),mutation,1e-5f,null,step=>policy.CaptureRandomState(Topology,LoraIdentity,step),state=>policy.RestoreRandomState(state,new(Topology,LoraIdentity)));
   Save("admission.json",new{governancePassed=true,contentProjectionPassed=true,canonicalPairPreparationPassed=true,legacyCapturePassed=true,translationLeaseIssued=true,mutationCapabilityIssued=true,legal.PolicyIdentityRef,externalCalls=0,materialVersion=DpoExactPairMaterial.LegacyVersion,projectExactProfileUsed=false,trainableKeys=trainable.Select(e=>e.Key),baseKeys=baseEntries.Select(e=>e.Key)});
   var rng=policy.CaptureRandomState(Topology,LoraIdentity,0);var initial=new{source=Checkpoint,sourceSha256=C50,weightsSha256=initialAll,referenceSha256=initialReference,baseSha256=initialBase,rngSha256=Hash(JsonSerializer.SerializeToUtf8Bytes(rng,Json)),rng,tokenizerSha256=options.Tokenizer.ComputeStateSha256(),modelConfig=policy.Config,optimizerSettings=trainer.OptimizerSettings,optimizerStep=trainer.ExportOptimizerState().Step,dropout=0,trainableTensorCount=trainable.Length,baseTensorCount=baseEntries.Length,loadMs};Save("initial-state.json",initial);
   if(arm=="after"){using var old=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"before/initial-state.json")));foreach(var item in new[]{("weightsSha256",initialAll),("referenceSha256",initialReference),("baseSha256",initialBase),("rngSha256",initial.rngSha256),("tokenizerSha256",initial.tokenizerSha256)})if(old.RootElement.GetProperty(item.Item1).GetString()!=item.Item2)throw new Exception("Initial mismatch "+item.Item1);if(!File.ReadAllBytes(Path.Combine(root,"before/training-material.json")).SequenceEqual(File.ReadAllBytes(Path.Combine(Out,"training-material.json"))))throw new Exception("Training material differs");}
   var reachable=Reach(policy.Forward(batches[0].ChosenIds,training:true));Save("reachability.json",new{diagnosticForwardCalls=1,optimizerUpdates=0,graphNodes=reachable.Count,trainable=trainable.Select(e=>new{e.Key,reachable=reachable.Contains(e.Parameter.Value)}),fractionalChosenTargets=batches[0].ChosenMask.Data.Count(x=>x==.25f),fractionalRejectedTargets=batches[0].RejectedMask.Data.Count(x=>x==.25f)});if(trainable.Any(e=>!reachable.Contains(e.Parameter.Value)))throw new Exception("Trainable LoRA not reachable");
   var originals=entries.ToDictionary(e=>e.Key,e=>e.Parameter.Value.Data.ToArray());Console.WriteLine($"{arm}: admitted legacy fractional masks; full C50 policy/reference, 16 LoRA tensors; starting 8 DPO steps");
   for(int i=0;i<8;i++)
   {
    issued++;Save("issued-step.json",new{issued,pairs[i].Id,utc=DateTime.UtcNow});timer.Restart();var metrics=trainer.Step(batches[i],issued);timer.Stop();double stepMs=timer.Elapsed.TotalMilliseconds;
    var optimizer=trainer.ExportOptimizerState();File.WriteAllBytes(Path.Combine(Out,$"optimizer-{issued:D6}.bin"),optimizer.ToBytes());
    if(Fingerprint(baseEntries)!=initialBase||Fingerprint(referenceEntries)!=initialReference||entries.Any(e=>e.Parameter.Value.Data.Any(x=>!float.IsFinite(x))))throw new Exception("Forbidden or nonfinite mutation");
    var item=new{step=issued,pairs[i].Id,metrics,elapsedMs=stepMs,policySha256=Fingerprint(entries),baseUnchanged=true,referenceUnchanged=true,optimizerStep=optimizer.Step,optimizerEntries=optimizer.Entries.Select(e=>new{e.Key,firstMoment=Stats(e.FirstMoment.ToArray()),secondMoment=Stats(e.SecondMoment.ToArray())}),process=Memory()};Steps.Add(item);Save("training-steps.json",Steps);Console.WriteLine($"{arm}: step {issued}/8, loss {metrics.Loss}, {stepMs:F1} ms");
   }
   Save("parameter-updates.json",entries.Select(e=>new{e.Key,trainable=e.Parameter.Value.RequiresGrad,delta=Delta(originals[e.Key],e.Parameter.Value.Data)}));
   policy.SaveCheckpoint(Path.Combine(Out,"trained.bin"));Save("trained-state.json",new{weightsSha256=Fingerprint(entries),checkpointSha256=HashFile(Path.Combine(Out,"trained.bin")),checkpointBytes=new FileInfo(Path.Combine(Out,"trained.bin")).Length,steps=8,baseSha256=Fingerprint(baseEntries),referenceSha256=Fingerprint(referenceEntries)});
   foreach(var p in policy.Parameters()){p.Value.RequiresGrad=false;p.Value.Grad=null;}
   var panel=JsonSerializer.Deserialize<Panel>(File.ReadAllText(Path.Combine(root,"inputs/eval-inputs.json")),Json)!;if(panel.Cases.Count!=24)throw new Exception("Panel count");
   foreach(var item in panel.Cases){string prompt=SimulationEnRuPrompt.Build(item.Source);timer.Restart();var result=new TextGenerator(policy,options.Tokenizer).GenerateDetailed(prompt,48,0,0,1,20261014,null,CancellationToken.None);timer.Stop();Raw.Add(new{item.Id,item.Bucket,item.Source,prompt,actual=result.Text,receipt=result,elapsedMs=timer.Elapsed.TotalMilliseconds});Save("raw-outputs.json",Raw);Console.WriteLine($"{arm}: response {Raw.Count}/24 {item.Id}");}
   live=false;using var process=Process.GetCurrentProcess();Save("cost.json",new{elapsedHarnessMs=total.Elapsed.TotalMilliseconds,cpuMs=process.TotalProcessorTime.TotalMilliseconds,peakWorkingSetBytes=process.PeakWorkingSet64,workingSetBytes=process.WorkingSet64,managedAllocatedBytes=GC.GetTotalAllocatedBytes(true),loadMs,updates=8,answers=24,modelCopies=2,blocksPerModel=4,trainableTensors=16,neuralBlocksTotal=8,unitFlow="N/A",vram="N/A: CPU",scope="Native process; cumulative allocations are not peak RAM"});
   Save("environment.json",new{pid=Environment.ProcessId,runtime=RuntimeInformation.FrameworkDescription,os=RuntimeInformation.OSDescription,requestedModel="gpt-6-astra",requestedEffort="ultra",runtimeModelAttestation="NOT_AVAILABLE",assemblies=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&a.Location.Length>0).Select(a=>new{a.FullName,a.Location,sha256=HashFile(a.Location)})});
   Save("checkpoint-artifacts.json",Directory.GetFiles(Path.Combine(Out,"checkpoints")).Select(p=>new{file=Path.GetFileName(p),bytes=new FileInfo(p).Length,sha256=HashFile(p)}));
   Save("completion.json",new{status="NATIVE_LEGACY_FRACTIONAL_DPO8_AND_GENERATION",steps=8,answers=24,sourceCheckpointUnchanged=HashFile(Checkpoint)==C50,referenceUnchanged=Fingerprint(referenceEntries)==initialReference,baseUnchanged=Fingerprint(baseEntries)==initialBase,modelAfterGeneration=Fingerprint(entries)});return 0;
  }
  catch(Exception ex){Save("failure.json",new{error=ex.ToString(),issuedSteps=issued,completedSteps=Steps.Count,answers=Raw.Count});Console.Error.WriteLine(ex);return 2;}
 }
 static void ComponentGuard()
 {
  var score=typeof(DpoTrainer).GetMethod("ComputeTargetLogProbs",BindingFlags.Static|BindingFlags.NonPublic)!;var back=typeof(DpoTrainer).GetMethod("BackwardLogProbs",BindingFlags.Static|BindingFlags.NonPublic)!;var graph=typeof(DpoTrainer).GetNestedType("PolicyLogProbGraph",BindingFlags.NonPublic)!;
  var original=new float[]{.2f,-.3f,.7f,-.4f,.5f,.1f,0,0,0};var ids=new Tensor(new float[]{0,2,1},new TensorShape(1,3));var cases=new List<object>();var rows=new List<object>();
  foreach(var test in new[]{("fractional25",.25f,1f,false),("fractional75",.75f,1f,false),("binary",1f,1f,false),("binary_exact_sum",1f,1f,true),("zero_token",0f,1f,false),("all_zero",0f,0f,false)})
  {
   var mask=new Tensor(new[]{0f,test.Item2,test.Item3},new TensorShape(1,3));var logits=new Tensor(original.ToArray(),new TensorShape(1,3,3),true);
   float Score()=> (float)score.Invoke(null,new object[]{logits,ids,mask,test.Item4})!;
   float value=Score();var g=Activator.CreateInstance(graph,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{logits,ids,mask,value,test.Item4},null)!;back.Invoke(null,new object[]{g,1f});var gradient=logits.Grad!.Data.ToArray();cases.Add(new{name=test.Item1,sumTargets=test.Item4,mask=mask.Data,score=value,gradient,finite=gradient.All(float.IsFinite)});
   foreach(float h in new[]{.01f,.003f,.001f})for(int j=0;j<9;j++){logits.Data[j]=original[j]+h;float plus=Score();logits.Data[j]=original[j]-h;float minus=Score();logits.Data[j]=original[j];double numeric=(plus-minus)/(2d*h),err=Math.Abs(numeric-gradient[j]),rel=err/Math.Max(1e-7,Math.Max(Math.Abs(numeric),Math.Abs(gradient[j])));rows.Add(new{name=test.Item1,coordinate=j,h,analytic=gradient[j],numeric,absError=err,relError=rel,signMatch=Math.Sign(numeric)==Math.Sign(gradient[j]),pass=err<=3e-4||rel<=5e-3});}
  }Save("component-guard.json",new{cases,rows,scoreIlSha256=Hash(score.GetMethodBody()!.GetILAsByteArray()!),backwardIlSha256=Hash(back.GetMethodBody()!.GetILAsByteArray()!)});
 }
 static HashSet<Tensor> Reach(Tensor root){var seen=new HashSet<Tensor>(ReferenceEqualityComparer.Instance);var children=typeof(Tensor).GetProperty("Children",BindingFlags.Instance|BindingFlags.NonPublic)!;void Visit(Tensor t){if(!seen.Add(t))return;foreach(var c in (IEnumerable<Tensor>)children.GetValue(t)!)Visit(c);}Visit(root);return seen;}
 static object Guard(Assembly assembly,string dll,string[] sources){using var pe=new PEReader(File.OpenRead(dll));var d=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.CodeView);var cv=pe.ReadCodeViewDebugDirectoryData(d);string pdb=Path.ChangeExtension(dll,".pdb");using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var reader=provider.GetMetadataReader();var id=new BlobContentId(reader.DebugMetadataHeader!.Id);if(cv.Guid!=id.Guid||d.Stamp!=id.Stamp||cv.Age!=1||HashFile(assembly.Location)!=HashFile(dll))throw new Exception("DLL/PDB/load mismatch "+dll);var checks=sources.Select(s=>{var doc=reader.Documents.Select(x=>reader.GetDocument(x)).Single(x=>reader.GetString(x.Name).Replace('\\','/').EndsWith(s,StringComparison.OrdinalIgnoreCase));if(reader.GetGuid(doc.HashAlgorithm)!=new Guid("8829d00f-11b8-4213-878b-770e8597ac16")||!SHA256.HashData(File.ReadAllBytes(Repo+"/"+s)).SequenceEqual(reader.GetBlobBytes(doc.Hash)))throw new Exception("Stale source "+s);return new{source=s,sha256=HashFile(Repo+"/"+s)};}).ToArray();return new{dll,sha256=HashFile(dll),pdb,pdbSha256=HashFile(pdb),loaded=assembly.Location,checks};}
 static string Fingerprint(IReadOnlyList<LlmCheckpointParameterEntry> entries){using var h=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);foreach(var e in entries){h.AppendData(Encoding.UTF8.GetBytes(e.Key));h.AppendData(MemoryMarshal.AsBytes(e.Parameter.Value.Data.AsSpan()));}return Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant();}
 static object Delta(float[] a,float[] b)=>new{changed=a.Where((x,i)=>x!=b[i]).Count(),maxAbs=a.Select((x,i)=>Math.Abs((double)x-b[i])).Max(),l2=Math.Sqrt(a.Select((x,i)=>Math.Pow((double)x-b[i],2)).Sum())};
 static object Stats(float[] a)=>new{elements=a.Length,nonzero=a.Count(x=>x!=0),finite=a.All(float.IsFinite),maxAbs=a.Max(x=>Math.Abs((double)x)),l2=Math.Sqrt(a.Sum(x=>(double)x*x)),sha256=Hash(MemoryMarshal.AsBytes(a.AsSpan()).ToArray())};
 static object Memory(){using var p=Process.GetCurrentProcess();return new{workingSetBytes=p.WorkingSet64,peakWorkingSetBytes=p.PeakWorkingSet64};}
 static string HashFile(string p)=>Hash(File.ReadAllBytes(p));static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();static void Save(string n,object v)=>File.WriteAllText(Path.Combine(Out,n),JsonSerializer.Serialize(v,Json));
 sealed record Row(string Id,string Prompt,string Chosen,string Rejected);sealed record Panel(IReadOnlyList<Case> Cases);sealed record Case(string Id,string Bucket,string Source);
}
