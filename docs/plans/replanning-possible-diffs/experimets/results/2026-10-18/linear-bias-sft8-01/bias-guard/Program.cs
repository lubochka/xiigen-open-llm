using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using TensorCore.Core;
using TensorCore.Layers;

const string Repo="C:/Projects/llm_mvp_core";
var json=new JsonSerializerOptions(JsonSerializerDefaults.Web){WriteIndented=true};
string output=Path.GetFullPath(args[0]),dll=Path.GetFullPath(args[1]);
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
object Guard()
{
 using var pe=new PEReader(File.OpenRead(dll));var d=pe.ReadDebugDirectory().Single(x=>x.Type==DebugDirectoryEntryType.CodeView);var cv=pe.ReadCodeViewDebugDirectoryData(d);
 string pdb=Path.ChangeExtension(dll,".pdb");using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var reader=provider.GetMetadataReader();var id=new BlobContentId(reader.DebugMetadataHeader!.Id);
 if(cv.Guid!=id.Guid||d.Stamp!=id.Stamp||cv.Age!=1||Hash(typeof(Linear).Assembly.Location)!=Hash(dll))throw new Exception("DLL/PDB/loaded mismatch");
 var sources=new[]{"00.TensorCore/Layers/Linear.cs","00.TensorCore/Core/Tensor.cs","00.TensorCore/Core/TensorOps.cs"}.Select(s=>{var doc=reader.Documents.Select(h=>reader.GetDocument(h)).Single(x=>reader.GetString(x.Name).Replace('\\','/').EndsWith(s,StringComparison.OrdinalIgnoreCase));if(reader.GetGuid(doc.HashAlgorithm)!=new Guid("8829d00f-11b8-4213-878b-770e8597ac16")||!SHA256.HashData(File.ReadAllBytes(Repo+"/"+s)).SequenceEqual(reader.GetBlobBytes(doc.Hash)))throw new Exception("Stale source "+s);return new{source=s,sha256=Hash(Repo+"/"+s)};}).ToArray();
 return new{dll,sha256=Hash(dll),pdb,pdbSha256=Hash(pdb),loaded=typeof(Linear).Assembly.Location,sources};
}
HashSet<Tensor> Reach(Tensor root)
{
 var seen=new HashSet<Tensor>(ReferenceEqualityComparer.Instance);var children=typeof(Tensor).GetProperty("Children",BindingFlags.Instance|BindingFlags.NonPublic)!;
 void Visit(Tensor t){if(!seen.Add(t))return;foreach(var c in (IEnumerable<Tensor>)children.GetValue(t)!)Visit(c);}Visit(root);return seen;
}
var provenance=Guard();var cases=new List<object>();var rows=new List<object>();
var inputs=new float[]{1,2,1,2,-1,3,2,-2};var weights=new float[]{.2f,-.3f,.4f,.5f};var biases=new float[]{.1f,-.2f};var upstream=new float[]{1,2,3,-1,-2,4,.5f,-.5f};
object Run(string name,bool trainWeight,bool trainBias,bool scalar=false,int branches=1)
{
 int outSize=scalar?1:2;var layer=new Linear(2,outSize);Array.Copy(weights,layer.Weight.Value.Data,outSize*2);Array.Copy(biases,layer.Bias!.Value.Data,outSize);
 layer.Weight.Value.RequiresGrad=trainWeight;layer.Bias.Value.RequiresGrad=trainBias;
 var input=scalar?new Tensor(inputs.Take(6).ToArray(),new TensorShape(1,3,2)):new Tensor(inputs,new TensorShape(2,2,2));
 var up=scalar?new Tensor(new float[]{1,3,-2},new TensorShape(1,3,1)):new Tensor(upstream,new TensorShape(2,2,2));
 var expectedForward=scalar?new float[]{-.3f,-.3f,-1}:new float[]{-.3f,1.2f,-.3f,1.2f,-1,.9f,1.1f,-.4f};
 var expectedWeight=scalar?new double[]{6,2}:new double[]{7,1,-4,15};var expectedBias=scalar?new double[]{2}:new double[]{2.5,4.5};
 var result=layer.Forward(input);var forward=result.Data.ToArray();var loss=TensorOps.Sum(TensorOps.Multiply(result,up));
 if(branches==2)loss=TensorOps.Add(loss,TensorOps.Sum(TensorOps.Multiply(layer.Forward(input),up)));
 var reachable=Reach(loss);loss.Backward();var wg=layer.Weight.Grad?.Data.ToArray();var bg=layer.Bias.Grad?.Data.ToArray();
 foreach(var parameter in new[]{("weight",layer.Weight.Value,wg,expectedWeight,trainWeight),("bias",layer.Bias.Value,bg,expectedBias,trainBias)})
 {
  if(!parameter.Item5)continue;
  foreach(float h in new[]{.01f,.003f,.001f})for(int i=0;i<parameter.Item2.Data.Length;i++)
  {
   float old=parameter.Item2.Data[i];parameter.Item2.Data[i]=old+h;double plus=TensorOps.Sum(TensorOps.Multiply(layer.Forward(input),up)).Data[0]*branches;
   parameter.Item2.Data[i]=old-h;double minus=TensorOps.Sum(TensorOps.Multiply(layer.Forward(input),up)).Data[0]*branches;parameter.Item2.Data[i]=old;
   double numeric=(plus-minus)/(2*h),oracle=parameter.Item4[i]*branches;double? actual=parameter.Item3 is null?null:parameter.Item3[i];double? error=actual is null?null:Math.Abs(actual.Value-numeric);double? rel=error/Math.Max(1e-7,Math.Max(Math.Abs(numeric),Math.Abs(actual??0)));
   rows.Add(new{name,parameter=parameter.Item1,coordinate=i,h,actual,numeric,oracle,absError=error,relError=rel,signMatch=actual is null?(bool?)null:Math.Sign(actual.Value)==Math.Sign(oracle),pass=actual is not null&&Math.Abs(actual.Value-oracle)<=1e-6&&(error<=3e-4||rel<=5e-3)});
  }
 }
 bool GradMatches(float[]? actual,double[] expected,bool trainable)=>trainable?actual is not null&&actual.Select((x,i)=>Math.Abs(x-expected[i]*branches)<=1e-6).All(x=>x):actual is null;
 var initialWeight=layer.Weight.Value.Data.ToArray();var initialBias=layer.Bias.Value.Data.ToArray();
 // One local bias-only diagnostic update, outside the full-model Trainer experiment.
 if(name=="only_bias"&&bg is not null)for(int i=0;i<bg.Length;i++)layer.Bias.Value.Data[i]-=.1f*bg[i];
 return new{name,trainWeight,trainBias,branches,shape=input.Shape.Dimensions,forward,expectedForward,forwardPass=forward.Select((x,i)=>Math.Abs(x-expectedForward[i])<=1e-6).All(x=>x),weightReachable=reachable.Contains(layer.Weight.Value),biasReachable=reachable.Contains(layer.Bias.Value),weightGrad=wg,biasGrad=bg,weightGradNull=wg is null,biasGradNull=bg is null,weightGradientPass=GradMatches(wg,expectedWeight,trainWeight),biasGradientPass=GradMatches(bg,expectedBias,trainBias),initialWeight,finalWeight=layer.Weight.Value.Data,initialBias,finalBias=layer.Bias.Value.Data,biasOnlyDiagnosticUpdateApplied=name=="only_bias"&&bg is not null};
}
cases.Add(Run("both_trainable",true,true));cases.Add(Run("only_bias",false,true));cases.Add(Run("only_weight",true,false));cases.Add(Run("both_frozen",false,false));cases.Add(Run("scalar_bias",true,true,true));cases.Add(Run("two_branches",false,true,false,2));
File.WriteAllText(output,JsonSerializer.Serialize(new{provenance,cases,rows,scope="Native Linear component; no full-model training here"},json));
Console.WriteLine($"Saved {cases.Count} native cases and {rows.Count} coordinate/h rows: {output}");
