// P01 recovery: reproduce the missing optimizer payload, then native admitted DPO.
// Original attempt is immutable. No baseline tests or checksum campaigns.
// Post-execution review: only the existing-result refusal was moved below.
// Executed source is retained in results/dpo-recovery-2026-10-28/executed-source/.
// Historical DPO input/output step semantics are documented by reader-metadata.json.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
namespace P0101Experiment;

internal static class RecoveryProgram
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P0101";
    const string Output = Host + "/results/dpo-recovery-2026-10-28";
    const string Old = Host + "/results/attempt-0001";
    const string Bundle = Root + "/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    const string Stream = "rms-row-reduce-probe-v1";
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static int Sft, Dpo, ScoreCalls, GenerationCalls, SftStarted;
    static long DpoPolicyForwards, DpoReferenceForwards, DpoBackwards, DpoOptimizerCalls;
    static string Stage = "preparation";
    static readonly List<object> Steps = [];
    static void Write(string name, object value) => File.WriteAllText(Output + "/" + name, JsonSerializer.Serialize(value, Json));
    static void CheckTime() { if (Clock.Elapsed.TotalSeconds > 1200) throw new TimeoutException("P0101_RUNTIME_DEADLINE"); }
    static void Say(string text) => Console.WriteLine($"[{DateTimeOffset.Now:O}] {text}");
    static readonly Row[] Panel = [new("T1","TRAIN","C# result sign: 9-4 =","+"),new("T2","TRAIN","C# result sign: 4-9 =","-"),new("E1","EXAM","C# result sign: 8-3 =","+"),new("E2","EXAM","C# result sign: 3-8 =","-")];
    static LoraConfig Lora(int rank) => new() { Rank = rank, Alpha = rank * 2, Dropout = 0, TargetModules = ["q_proj","v_proj"] };
    static IReadOnlyList<AdamWParameterBinding> Bindings(LlmModel model) => model.GetCheckpointParameterEntries().Where(x=>x.Parameter.Value.RequiresGrad).Select(x=>new AdamWParameterBinding(x.Key,x.Parameter)).OrderBy(x=>x.Key,StringComparer.Ordinal).ToArray();
    static (string Topology,string Configuration) Identities(ModelConfig config, int rank, ulong seed)
    {
        var authority = new LoraPairRandomSeedAuthority(seed,Stream,Stream);
        return (LoraRandomStateIdentity.ComputeTopologySha256(config,Lora(rank),authority),LoraRandomStateIdentity.ComputeLoraConfigurationSha256(Lora(rank),authority));
    }
    static (float Plus,float Minus) Score(LlmModel model,BpeTokenizer tokenizer,string prompt)
    {
        var ids=tokenizer.Encode(prompt).ToArray(); ScoreCalls++;
        var logits=model.Forward(new Tensor(ids.Select(x=>(float)x).ToArray(),new TensorShape(1,ids.Length)),training:false);
        var width=logits.Shape.Dimensions[2]; var offset=(logits.Shape.Dimensions[1]-1)*width;
        var max=logits.Data.Skip(offset).Take(width).Max(); double sum=0;
        for(int i=0;i<width;i++)sum+=Math.Exp(logits.Data[offset+i]-max);
        var logZ=max+Math.Log(sum);
        return ((float)(logits.Data[offset+tokenizer.Encode("+")[0]]-logZ),(float)(logits.Data[offset+tokenizer.Encode("-")[0]]-logZ));
    }
    static Reading[] ReadPanel(LlmModel model,BpeTokenizer tokenizer,string arm,string stage,int optimizerStep)
    {
        var generator=new TextGenerator(model,tokenizer);
        return Panel.Select(row=> {
            CheckTime(); var started=DateTimeOffset.UtcNow; GenerationCalls++;
            var result=generator.GenerateDetailed(row.Prompt,1,0,0,1,62001,null,CancellationToken.None);
            var produced=result.Text.StartsWith(row.Prompt,StringComparison.Ordinal)?result.Text[row.Prompt.Length..]:result.Text;
            var scores=Score(model,tokenizer,row.Prompt);
            return new Reading(row.Id,row.Kind,row.Prompt,row.Gold,produced,produced==row.Gold,scores.Plus,scores.Minus,row.Gold=="+"?scores.Plus-scores.Minus:scores.Minus-scores.Plus,arm,stage,optimizerStep,started,DateTimeOffset.UtcNow);
        }).ToArray();
    }
    static object Difference(LlmModel current,LlmModel other,out int changed)
    {
        changed=0; double maximum=0; var records=new List<object>();
        var previous=other.GetCheckpointParameterEntries().ToDictionary(x=>x.Key);
        foreach(var entry in current.GetCheckpointParameterEntries()) {
            var older=previous[entry.Key]; if(!entry.Parameter.Value.Shape.Dimensions.SequenceEqual(older.Parameter.Value.Shape.Dimensions))throw new InvalidOperationException("STATE_SHAPE_MISMATCH");
            int n=0;double m=0;for(int i=0;i<entry.Parameter.Value.Data.Length;i++) {var a=entry.Parameter.Value.Data[i];var b=older.Parameter.Value.Data[i];if(BitConverter.SingleToInt32Bits(a)!=BitConverter.SingleToInt32Bits(b))n++;m=Math.Max(m,Math.Abs((double)a-b));}
            changed+=n;maximum=Math.Max(maximum,m);records.Add(new{entry.Key,changed_coordinates=n,max_absolute_delta=m});
        }
        return new{changed_coordinates=changed,max_absolute_delta=maximum,entries=records};
    }
    static void SaveState(string directory,LlmModel model,AdamWPortableState optimizer,LlmModelRandomStateSnapshot rng)
    {
        Directory.CreateDirectory(directory);model.SaveCheckpoint(directory+"/weights.bin");
        File.WriteAllBytes(directory+"/optimizer.bin",optimizer.ToBytes());
        File.WriteAllText(directory+"/rng.json",JsonSerializer.Serialize(rng,Json));
        File.WriteAllText(directory+"/state.json",JsonSerializer.Serialize(new{optimizer_step=optimizer.Step,random_step=rng.RandomStateStep,complete=true,utc=DateTimeOffset.UtcNow},Json));
    }
    public static int Main()
    {
        // Refuse before the failure writer: a direct DLL repeat must preserve receipts.
        if(File.Exists(Output+"/status.json")) {
            Console.Error.WriteLine("EXISTING_RECOVERY_REQUIRES_EXPLICIT_STAGE_CONTINUATION");
            return 3;
        }
        Directory.CreateDirectory(Output);
        try { Run(); return 0; }
        catch(Exception error) {
            Write("status.json",new{execution_status="PARTIAL",learning_validity="NOT_EVALUATED",hypothesis_status="OPEN",stage=Stage,sft_started=SftStarted,sft_updates=Sft,dpo_updates=Dpo,scoring_calls=ScoreCalls,generation_calls=GenerationCalls,error=error.ToString(),elapsed_ms=Clock.Elapsed.TotalMilliseconds});
            File.WriteAllText(Output+"/report.md",$"# P01: этап не завершён\n\nСтадия: {Stage}. Новые SFT updates: {Sft}; DPO updates: {Dpo}.\n\n{error}\n\nСохранённые стадии не повторять. Гипотеза остаётся открытой.\n");
            Console.Error.WriteLine(error);return 2;
        }
    }
    static void Run()
    {
        var tokenizer=BpeTokenizer.Load(Host+"/src/byte-identity-tokenizer.json");
        using var generation=JsonDocument.Parse(File.ReadAllBytes(Bundle+"/generation.json"));
        var config=JsonSerializer.Deserialize<ModelConfig>(generation.RootElement.GetProperty("model").GetRawText())??throw new InvalidOperationException("CONFIG");
        if(config.VocabSize!=256||config.HiddenDim!=64||config.NumLayers!=1||config.NumHeads!=4||config.NumKvHeads!=2||config.FfnHiddenDim!=176)throw new InvalidOperationException("CONFIG_DIFFERS");
        var train=File.ReadAllLines(Bundle+"/data.source.jsonl").Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>JsonDocument.Parse(x).RootElement.Clone()).ToArray();
        if(train.Length!=2)throw new InvalidOperationException("TRAIN_COUNT");
        for(int i=0;i<2;i++)if(train[i].GetProperty("id").GetString()!=Panel[i].Id||train[i].GetProperty("prompt").GetString()!=Panel[i].Prompt||train[i].GetProperty("answer").GetString()!=Panel[i].Gold)throw new InvalidOperationException("TRAIN_CONTENT");
        foreach(var row in Panel)if(!tokenizer.Encode(row.Prompt+row.Gold).SequenceEqual(System.Text.Encoding.UTF8.GetBytes(row.Prompt+row.Gold).Select(x=>(int)x)))throw new InvalidOperationException("TOKENIZER_BYTES");
        var donor=new LlmModel(config);LoraApplicator.ApplySeeded(donor,Lora(4),62002,Stream);donor.LoadCheckpoint(Bundle+"/S0.weights.bin");
        LlmModel Build(int rank,ulong seed) {var m=new LlmModel(config);for(int i=0;i<donor.BaseParameters.Count;i++)Array.Copy(donor.BaseParameters[i].Value.Data,m.BaseParameters[i].Value.Data,donor.BaseParameters[i].Value.Data.Length);LoraApplicator.ApplySeeded(m,Lora(rank),seed,Stream);return m;}
        var models=new[]{Build(4,62002),Build(8,62003)};
        var aEntries=models[0].GetCheckpointParameterEntries().Where(x=>x.Key.EndsWith("lora_a")).ToArray();
        var bEntries=models[1].GetCheckpointParameterEntries().ToDictionary(x=>x.Key);
        foreach(var entry in aEntries)Array.Copy(entry.Parameter.Value.Data,bEntries[entry.Key].Parameter.Value.Data,entry.Parameter.Value.Data.Length);
        var parity=new List<object>();foreach(var row in Panel) {var a=Score(models[0],tokenizer,row.Prompt);var b=Score(models[1],tokenizer,row.Prompt);var gap=Math.Max(Math.Abs(a.Plus-b.Plus),Math.Abs(a.Minus-b.Minus));parity.Add(new{row.Id,gap});if(gap>1e-4)throw new InvalidOperationException("W0_PARITY");}Write("parity.json",parity);
        var before=new Reading[2][];var after=new Reading[2][];var states=new AdamWPortableState[2];var rngs=new LlmModelRandomStateSnapshot[2];var sftCosts=new List<object>();
        for(int arm=0;arm<2;arm++) {
            var name=arm==0?"A":"B";Stage="SFT-"+name;Say(Stage);CheckTime();
            var trainer=new Trainer(new TrainingConfig{BatchSize=1,SeqLen=config.ContextLen,WarmupSteps=0,TotalSteps=400,MaxLr=.001f,MinLr=.001f,GradAccumSteps=1,GradClipNorm=1,WeightDecay=0});
            var optimizer=new AdamW(.9f,.95f,0,1e-8f);var watch=Stopwatch.StartNew();var allocated=GC.GetTotalAllocatedBytes(false);var cpu=Process.GetCurrentProcess().TotalProcessorTime;var losses=new List<float>();int targets=0;
            for(int step=0;step<400;step++) {CheckTime();var row=Panel[step%2];var ids=tokenizer.Encode(row.Prompt+row.Gold).ToArray();SftStarted++;losses.Add(trainer.TrainSupervisedNextTokenStep(models[arm],optimizer,ids,1));Sft++;targets+=ids.Length-1;}
            states[arm]=optimizer.ExportPortableState(Bindings(models[arm]));if(states[arm].Step!=400||states[arm].Entries.Count!=4)throw new InvalidOperationException("SFT_STATE_INCOMPLETE");
            var identity=Identities(config,arm==0?4:8,arm==0?62002UL:62003UL);rngs[arm]=models[arm].CaptureRandomState(identity.Topology,identity.Configuration,400);
            SaveState(Output+"/state-S400-arm-"+name,models[arm],states[arm],rngs[arm]);
            var cost=new{arm=name,updates=400,forward_calls_structural=400,backward_calls_structural=400,targets,elapsed_ms=watch.Elapsed.TotalMilliseconds,cpu_ms=(Process.GetCurrentProcess().TotalProcessorTime-cpu).TotalMilliseconds,allocated_bytes=GC.GetTotalAllocatedBytes(false)-allocated};sftCosts.Add(cost);Write("sft-"+name+".json",new{cost,losses});
            var old=Build(arm==0?4:8,arm==0?62002UL:62003UL);old.LoadCheckpoint(Old+"/state-S400-arm-"+name+"/weights.bin");
            var difference=Difference(models[arm],old,out var changed);Write("reproduction-"+name+".json",difference);if(changed!=0)throw new InvalidOperationException("S400_REPRODUCTION_DIFFERS:"+name+":"+changed);
            // Restore the just-written state before DPO, so the producer/consumer chain is real.
            models[arm].LoadCheckpoint(Output+"/state-S400-arm-"+name+"/weights.bin");
            states[arm]=AdamWPortableState.FromBytes(File.ReadAllBytes(Output+"/state-S400-arm-"+name+"/optimizer.bin"))??throw new InvalidOperationException("OPTIMIZER_READBACK");
            rngs[arm]=JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(Output+"/state-S400-arm-"+name+"/rng.json"))??throw new InvalidOperationException("RNG_READBACK");
            models[arm].RestoreRandomState(rngs[arm],new(identity.Topology,identity.Configuration));
            before[arm]=ReadPanel(models[arm],tokenizer,name,"S400-before-DPO-update-1",400);Write("before-"+name+".json",before[arm]);
        }
        if(before.Any(rows=>!rows.Single(x=>x.Id=="T1").Correct))throw new InvalidOperationException("INVALID_START");
        for(int arm=0;arm<2;arm++) {
            var name=arm==0?"A":"B";Stage="DPO-"+name;
            var reference=Build(arm==0?4:8,arm==0?62002UL:62003UL);reference.LoadCheckpoint(Output+"/state-S400-arm-"+name+"/weights.bin");foreach(var p in reference.Parameters())p.Value.RequiresGrad=false;
            RunDpo(models[arm],reference,tokenizer,Lora(arm==0?4:8),states[arm],rngs[arm],name);
            after[arm]=ReadPanel(models[arm],tokenizer,name,"DPO4-after-update-4",404);Write("after-"+name+".json",after[arm]);
            if(before[arm].Select(x=>(x.Id,x.Kind,x.Gold)).Distinct().Count()!=4||!before[arm].Select(x=>(x.Id,x.Kind,x.Gold)).SequenceEqual(after[arm].Select(x=>(x.Id,x.Kind,x.Gold))))throw new InvalidOperationException("PANEL_INTEGRITY");
        }
        var changes=before.SelectMany((rows,arm)=>rows.Select((row,i)=>new{arm=arm==0?"A":"B",row.Id,row.Kind,row.Gold,before=row.Produced,after=after[arm][i].Produced,gained=!row.Correct&&after[arm][i].Correct,lost=row.Correct&&!after[arm][i].Correct})).ToArray();
        Write("changes.json",changes);Write("metrics.json",new{sftCosts,steps=Steps,sft_updates=Sft,dpo_updates=Dpo,scoring_calls=ScoreCalls,generation_calls=GenerationCalls,generation_model_forwards_structural=GenerationCalls,dpo_policy_forwards_measured=DpoPolicyForwards,dpo_reference_forwards_measured=DpoReferenceForwards,dpo_backwards_measured=DpoBackwards,dpo_optimizer_calls_measured=DpoOptimizerCalls,total_model_forwards_mixed_evidence=Sft+ScoreCalls+GenerationCalls+DpoPolicyForwards+DpoReferenceForwards,total_model_backwards_mixed_evidence=Sft+DpoBackwards,count_evidence="SFT and one-token generation structurally derived from successful calls; scoring counted at call; DPO native timing counters",old_attempt_reported_sft=800,other_historical_attempt_cost="not reconciled",elapsed_ms=Clock.Elapsed.TotalMilliseconds,peak_working_set_bytes=Process.GetCurrentProcess().PeakWorkingSet64,changes});
        Write("status.json",new{execution_status="COMPLETED",training_performed=Sft==800&&Dpo==8,panel_integrity=true,learning_qualification="T1 qualified both arms before DPO",hypothesis_status="MEASURED_FOR_NAMED_PANEL",transfer_admission="NOT_GRANTED",sft_updates=Sft,dpo_updates=Dpo,utc=DateTimeOffset.UtcNow});
        var lines=new List<string>{"# P01: восстановление памяти оптимизатора и настоящее DPO","","Восстановили недостающие моменты отдельными 800 SFT updates (400 на rank), затем выполнили по4 native DPO updates. Это новые800, отдельно от800 в сохранённом attempt. Старые результаты сохранены. Веса восстановления численно совпали со старымиS400; optimizer400/RNG восстановлены из записанных файлов. DPO продолжил шаг400→404 с decay.01, без clipping, LR1e-5,beta.1.","","| Arm | ID | Gold | До DPO | После DPO | Изменение |","|---|---|---|---|---|---|"};
        for(int arm=0;arm<2;arm++)for(int i=0;i<4;i++){var a=before[arm][i];var b=after[arm][i];lines.Add($"| {(arm==0?"A rank4":"B rank8")} | {a.Id} | `{a.Gold}` | `{a.Produced}` | `{b.Produced}` | {(a.Correct&&!b.Correct?"потеря":!a.Correct&&b.Correct?"приобретение":"без смены правильности")} |");}
        lines.Add("\nПолные logP/margin и времена панели: before-A/B.json, after-A/B.json; реальные StepVector timings и ресурсы каждого update: dpo-*.json; стоимостьSFT: sft-A/B.json; все моменты, RNG и веса сохранены. Независимый review не выполнялся. Вывод ограничен четырьмя строками и одним прогоном; общий перенос правила и допуск в продукт не установлены. CPU/allocated/elapsed записаны отдельно; VRAM не измерена.");File.WriteAllLines(Output+"/report.md",lines);Say("COMPLETED");
    }
    static void RunDpo(LlmModel policy,LlmModel reference,BpeTokenizer tokenizer,LoraConfig lora,AdamWPortableState optimizer,LlmModelRandomStateSnapshot rng,string arm)
    {
        var dpoAssembly=typeof(DpoTrainer).Assembly;var clAssembly=typeof(LegalTrainingTeacherAdmissionAuthority).Assembly;
        var sourceSha=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Bundle+"/data.source.jsonl"))).ToLowerInvariant();
        var rich=Panel.Take(2).Select(row=>new ContinuousLearning.DpoPair(row.Prompt,row.Gold,row.Gold=="+"?"-":"+","code-documentation",DateTimeOffset.UtcNow){GovernanceDecision=new TrainingDataGovernanceDecision(true,false,new[]{"sha256:"+sourceSha}),ChosenAuthorship=new(DpoPairSideAuthorKind.DeterministicGenerator),RejectedAuthorship=new(DpoPairSideAuthorKind.DeterministicGenerator)}).ToArray();
        var governance=NativeAccess.Type(clAssembly,"ContinuousLearning.TrainingDataGovernanceAdmission");NativeAccess.RequireOk(NativeAccess.Invoke(NativeAccess.Method(governance,"Validate",1,true),null,new object?[]{rich}),"governance");
        var contentType=NativeAccess.Type(clAssembly,"ContinuousLearning.DpoPairTrainingContentAuthority");var content=(DpoTrainingContentBatch)NativeAccess.RequireOk(NativeAccess.Invoke(NativeAccess.Method(contentType,"Project",1,true),null,new object?[]{rich}),"content");
        var preferences=rich.Select(x=>new LogicalDpoPreferenceExample(x.Prompt,x.Chosen,x.Rejected){ChosenAuthorKind=x.ChosenAuthorship!.AuthorKind,RejectedAuthorKind=x.RejectedAuthorship!.AuthorKind}).ToArray();
        var prepared=LogicalDpoPreparedBatchMaterializer.Prepare(preferences,tokenizer);if(!prepared.IsSuccess||prepared.Value is null)throw new InvalidOperationException("PREPARE:"+prepared.ErrorCode);var batches=prepared.Value;if(batches.Count!=2)throw new InvalidOperationException("PAIR_COUNT");
        var exact=NativeAccess.Type(dpoAssembly,"DPO.Models.DpoExactPairMaterial");foreach(var batch in batches)NativeAccess.Invoke(NativeAccess.Method(exact,"CaptureAndValidate",5,true),null,batch.Batch,policy.Config.VocabSize,policy.Config.ContextLen,tokenizer.ComputeStateSha256(),DpoExactPairMaterial.Version);
        var adapters=lora.TargetModules.Select(x=>(LoraLinear)policy.GetAttachedProjectionAdapter(0,x)!).ToArray();
        var recipientType=NativeAccess.Type(dpoAssembly,"DPO.DpoProjectLoraRecipient");var recipient=NativeAccess.Invoke(NativeAccess.Method(recipientType,"Capture",4,true),null,policy,reference,adapters,lora)!;
        var bindings=(IReadOnlyList<AdamWParameterBinding>)NativeAccess.Property(recipientType,"Bindings").GetValue(recipient)!;
        var profile=(DpoExecutionProfile)NativeAccess.Invoke(NativeAccess.Method(typeof(DpoExecutionProfile),"Capture",2,true),null,batches[0].Batch,bindings)!;
        var stateDirectory=Output+"/state-S400-arm-"+arm;
        var savedWeights=File.ReadAllBytes(stateDirectory+"/weights.bin");var savedOptimizer=File.ReadAllBytes(stateDirectory+"/optimizer.bin");var savedRng=File.ReadAllBytes(stateDirectory+"/rng.json");
        bool SourceMatches()=>File.ReadAllBytes(stateDirectory+"/weights.bin").SequenceEqual(savedWeights)&&File.ReadAllBytes(stateDirectory+"/optimizer.bin").SequenceEqual(savedOptimizer)&&File.ReadAllBytes(stateDirectory+"/rng.json").SequenceEqual(savedRng)&&optimizer.ToBytes().SequenceEqual(savedOptimizer);
        var proof=(DpoContinuationProof)NativeAccess.Invoke(NativeAccess.Method(typeof(DpoContinuationProof),"IssueVerified",5,true),null,profile,optimizer,rng,Path.GetFullPath(stateDirectory),(Func<bool>)SourceMatches)!;
        var salt=RandomNumberGenerator.GetBytes(32);File.WriteAllBytes(Output+"/authority-salt-"+arm+".bin",salt);
        var created=LegalTrainingTeacherAdmissionAuthority.Create(Array.Empty<LegalTrainingTeacherPolicyEntry?>(),0,salt);if(!created.IsSuccess||created.Value is null)throw new InvalidOperationException("LEGAL:"+created.ErrorCode);var legal=created.Value;var live=true;
        var authorityType=NativeAccess.Type(clAssembly,"ContinuousLearning.ServerOwnedLegalTrainingTeacherAdmissionAuthority");var issue=NativeAccess.Method(authorityType,"Issue",8,true);var types=issue.GetParameters();
        var authority=NativeAccess.Invoke(issue,null,NativeAccess.DelegateFor(types[0].ParameterType,legal,"ValidateBatch"),(Func<bool>)(()=>live),null,NativeAccess.DelegateFor(types[3].ParameterType,legal,"SealLogicalCapabilityReplay"),NativeAccess.DelegateFor(types[4].ParameterType,legal,"VerifyLogicalCapabilityReplay"),NativeAccess.DelegateFor(types[5].ParameterType,legal,"SealLogicalCapabilityExecutableManifest"),NativeAccess.DelegateFor(types[6].ParameterType,legal,"VerifyLogicalCapabilityExecutableManifest"),NativeAccess.DelegateFor(types[7].ParameterType,legal,"ValidateBatch"))!;
        var leased=((IServerOwnedDpoTrainingLeaseBroker)authority).AcquireCodeDocumentationTrainingLease(content,"P01-PRIMARY-01:"+arm);if(!leased.IsSuccess||leased.Value is null)throw new InvalidOperationException("LEASE:"+leased.ErrorCode);using var lease=leased.Value;
        try {
            var mutation=lease.IssueDpoTrainerMutationAdmissionCapability();if(!mutation.IsSuccess||mutation.Value is null)throw new InvalidOperationException("MUTATION:"+mutation.ErrorCode);
            var observer=new DpoTrainerPublicationObserver{BeforePolicyFinalMove=bundle=>{var prefix="/dpo-"+arm+"-step-"+bundle.OptimizerStateStep;File.WriteAllBytes(Output+prefix+".optimizer.bin",bundle.OptimizerState.ToBytes());File.WriteAllText(Output+prefix+".rng.json",JsonSerializer.Serialize(bundle.RandomState,Json));}};
            var trainer=(DpoTrainer)NativeAccess.Invoke(NativeAccess.Method(typeof(DpoTrainer),"CreateForProjectLora",11,true),null,policy,reference,Output+"/dpo-"+arm,mutation.Value,recipient,profile,proof,observer,(Func<int,LlmModelRandomStateSnapshot>)(step=>policy.CaptureRandomState(rng.TopologySha256,rng.LoraConfigurationSha256,step)),(Action<LlmModelRandomStateSnapshot>)(state=>policy.RestoreRandomState(state,new(rng.TopologySha256,rng.LoraConfigurationSha256))),2)!;
            if(!trainer.TryRestoreContinuationState(rng,optimizer)||trainer.ExportOptimizerState().Step!=400)throw new InvalidOperationException("OPTIMIZER400_RESTORE");
            var settings=trainer.OptimizerSettings;if(settings.LearningRate!=1e-5f||settings.WeightDecay!=.01f||settings.Beta1!=.9f||settings.Beta2!=.95f||settings.Epsilon!=1e-8f)throw new InvalidOperationException("DPO_EFFECTIVE_CONFIG");Write("effective-"+arm+".json",new{settings,beta=.1,clipping="none",optimizer_step=trainer.ExportOptimizerState().Step,admission="server-issued live lease",members=NativeAccess.ReachedMembers});
            for(int step=1;step<=4;step++) {CheckTime();var timing=new DpoStepVectorTiming();var watch=Stopwatch.StartNew();var allocated=GC.GetTotalAllocatedBytes(false);var cpu=Process.GetCurrentProcess().TotalProcessorTime;var started=DateTimeOffset.UtcNow;DpoMetrics? metrics=null;
                try {metrics=trainer.StepVector(batches,400+step,timing);Dpo++;}finally{var snapshot=timing.Snapshot();DpoPolicyForwards+=snapshot.PolicyForward.CompletedCalls;DpoReferenceForwards+=snapshot.ReferenceForward.CompletedCalls;DpoBackwards+=snapshot.Backward.CompletedCalls;DpoOptimizerCalls+=snapshot.ApplyOptimizer.CompletedCalls;var record=new{arm,update=step,optimizer_step=trainer.ExportOptimizerState().Step,started,finished=DateTimeOffset.UtcNow,metrics,timing=snapshot,elapsed_ms=watch.Elapsed.TotalMilliseconds,cpu_ms=(Process.GetCurrentProcess().TotalProcessorTime-cpu).TotalMilliseconds,allocated_bytes=GC.GetTotalAllocatedBytes(false)-allocated};Steps.Add(record);Write("dpo-"+arm+"-"+step+".json",record);}
                SaveState(Output+"/state-DPO"+step+"-arm-"+arm,policy,trainer.ExportOptimizerState(),policy.CaptureRandomState(rng.TopologySha256,rng.LoraConfigurationSha256,400+step));
            }
        } finally {live=false;}
    }
    internal sealed record Row(string Id,string Kind,string Prompt,string Gold);
    internal sealed record Reading(string Id,string Kind,string Prompt,string Gold,string Produced,bool Correct,float LogPlus,float LogMinus,float GoldMargin,string Arm,string Stage,int OptimizerStep,DateTimeOffset Started,DateTimeOffset Finished);
}
