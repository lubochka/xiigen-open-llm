// Independent review arithmetic. This script does not invoke a model or native harness.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const review=__dirname,author=path.dirname(review),f32=Math.fround;
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const json=f=>read(path.join(author,f));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const input=json('inputs.json'),rows=json('coordinates.json'),cases=json('cases.json'),controls=json('controls.json'),summary=json('summary.json');
const errors=[],perRow=[],groups=[],controlChecks=[];
const ck=(v,m)=>{if(!v)errors.push(m);},near=(a,b)=>Math.abs(a-b)<=2e-13*Math.max(1,Math.abs(a),Math.abs(b));
const eq=(a,b)=>JSON.stringify(a)===JSON.stringify(b),sgn=x=>Math.abs(x)<=input.tiny?0:Math.sign(x);
const specs={embedding:input.embedding,...Object.fromEntries(input.linearCases.map(x=>[x.id,x]))};
const derived={};
for(const [id,s]of Object.entries(specs)) {
 const dw=Array(s.weight.length).fill(0),db=s.bias?Array(s.bias.length).fill(0):null;
 if(id==='embedding')for(let p=0;p<s.ids.length;p++)for(let h=0;h<2;h++)dw[s.ids[p]*2+h]+=s.upstream[p*2+h];
 else for(let p=0;p<2;p++)for(let o=0;o<s.outFeatures;o++){db[o]+=s.upstream[p*s.outFeatures+o];for(let k=0;k<2;k++)dw[o*2+k]+=s.upstream[p*s.outFeatures+o]*s.input[p*2+k];}
 derived[id]={weight:dw,...(db?{bias:db}:{})};
 ck(eq(dw,s.oracleWeight),'Input oracle weight '+id);if(db)ck(eq(db,s.oracleBias),'Input oracle bias '+id);
}
const forward=(id,param,coord,value)=>{
 const s=specs[id],w=s.weight.map(f32),b=s.bias?.map(f32);if(param==='weight')w[coord]=value;if(param==='bias')b[coord]=value;
 const output=[];
 if(id==='embedding')for(const token of s.ids)output.push(w[2*token],w[2*token+1]);
 else for(let p=0;p<2;p++)for(let o=0;o<s.outFeatures;o++)output.push(s.input[p*2]*w[o*2]+s.input[p*2+1]*w[o*2+1]+b[o]);
 return {output,loss:output.reduce((v,x,i)=>v+x*s.upstream[i],0)};
};
for(const c of cases) {
 const expected=derived[c.caseId],s=specs[c.caseId];
 ck(c.forwardBitwiseEqual&&eq(c.a.Output,c.b.Output),'Forward A/B '+c.caseId);
 const pred=forward(c.caseId,null,0,0);ck(c.a.Output.every((x,i)=>Math.abs(f32(x)-pred.output[i])<=input.forwardTolerance),'Independent forward '+c.caseId);
 for(const arm of ['a','b'])for(const [p,g]of Object.entries(expected)){
  const missing=arm==='a'&&(c.caseId==='embedding'||p==='bias');
  ck(c[arm].BeforeGradNull[p]===true,'Before gradient '+c.caseId+'/'+arm+'/'+p);
  ck(c[arm].Reachable[p]===!missing,'Reachability '+c.caseId+'/'+arm+'/'+p);
  ck(missing?c[arm].Gradients[p]===null:eq(c[arm].Gradients[p],g),'Measured gradient '+c.caseId+'/'+arm+'/'+p);
 }
}
for(const r of rows) {
 const label=[r.CaseId,r.Parameter,r.Coordinate,r.H].join('|'),spec=specs[r.CaseId],expected=derived[r.CaseId][r.Parameter][r.Coordinate],issues=[];
 const p=f32(r.ThetaPlus),m=f32(r.ThetaMinus),den=f32(p-m);
 const na=f32(f32(r.AScorePlus)-f32(r.AScoreMinus))/den,nb=f32(f32(r.BScorePlus)-f32(r.BScoreMinus))/den;
 const theta=f32(spec[r.Parameter][r.Coordinate]);
 if(r.Theta!==theta||f32(theta+r.H)!==p||f32(theta-r.H)!==m||!input.steps.some(h=>near(r.H,Math.max(1,Math.abs(theta))*h)))issues.push('theta/step');
 if(!near(r.NumericalA,na)||!near(r.NumericalB,nb)||na!==nb)issues.push('finite difference');
 if(r.Oracle!==expected||!near(r.OracleAbs,Math.abs(expected-na)))issues.push('independent oracle');
 for(const arm of ['A','B']){
  const val=r[arm],n=arm==='A'?na:nb,abs=val===null?null:Math.abs(val-n),rel=val===null?null:abs/Math.max(Math.abs(val),Math.abs(n),input.tiny);
  if(val===null){if(r[arm+'Abs']!==null||r[arm+'Rel']!==null||r[arm+'Sign']!==null||r[arm+'Pass'])issues.push(arm+' null handling');}
  else if(!near(abs,r[arm+'Abs'])||!near(rel,r[arm+'Rel'])||r[arm+'Sign']!==sgn(val)||r[arm+'Pass']!==(abs<=input.absTolerance||rel<=input.relTolerance))issues.push(arm+' arithmetic');
  if(val!==null&&val!==expected)issues.push(arm+' measured gradient vs independent derivative');
 }
 if(r.NumericalSign!==sgn(na))issues.push('numerical sign');
 const scorePlusDelta=Math.abs(forward(r.CaseId,r.Parameter,r.Coordinate,p).loss-f32(r.AScorePlus));
 const scoreMinusDelta=Math.abs(forward(r.CaseId,r.Parameter,r.Coordinate,m).loss-f32(r.AScoreMinus));
 // Reviewer rounding diagnostic only; does not alter preregistered gradient tolerances.
 if(scorePlusDelta>2e-6||scoreMinusDelta>2e-6)issues.push('independent score');
 ck(!issues.length,label+': '+issues.join(','));perRow.push({key:label,issues,scorePlusDelta,scoreMinusDelta});
}
const expectedKeys=[];
for(const [id,ps]of Object.entries(derived))for(const [p,g]of Object.entries(ps))for(let c=0;c<g.length;c++)for(const h of input.steps)expectedKeys.push([id,p,c,Math.max(1,Math.abs(f32(specs[id][p][c])))*h].join('|'));
ck(rows.length===expectedKeys.length&&new Set(perRow.map(x=>x.key)).size===rows.length&&expectedKeys.every(k=>perRow.some(x=>x.key===k)),'Complete unique grid');
for(const s of summary){
 const rs=rows.filter(r=>r.CaseId===s.CaseId&&r.Parameter===s.Parameter),rec={CaseId:s.CaseId,Parameter:s.Parameter,rows:rs.length,aMissing:rs.filter(r=>r.A===null).length,bMissing:rs.filter(r=>r.B===null).length,aPass:rs.filter(r=>r.APass).length,bPass:rs.filter(r=>r.BPass).length,bMaxAbs:Math.max(...rs.map(r=>r.BAbs)),aMaxAbs:rs.every(r=>r.AAbs===null)?null:Math.max(...rs.filter(r=>r.AAbs!==null).map(r=>r.AAbs)),oracleMaxAbs:Math.max(...rs.map(r=>r.OracleAbs)),aSignMismatch:rs.filter(r=>r.ASign!==null&&r.ASign!==r.NumericalSign).length,bSignMismatch:rs.filter(r=>r.BSign!==null&&r.BSign!==r.NumericalSign).length,nativeForwardNumericalABEqual:rs.every(r=>r.NumericalA===r.NumericalB)};
 for(const [k,v]of Object.entries(rec))ck(typeof v==='number'?near(v,s[k]):v===s[k],'Summary '+s.CaseId+'/'+s.Parameter+'/'+k);
 rec.stability=s.stability.map(st=>{const ns=rs.filter(r=>r.Coordinate===st.coordinate).map(r=>r.NumericalA),spread=Math.max(...ns)-Math.min(...ns),limit=input.absTolerance+input.relTolerance*Math.max(...ns.map(Math.abs));ck(near(spread,st.spread)&&near(limit,st.limit)&&st.stable===(spread<=limit),'Stability');return {...st,recomputedStable:spread<=limit};});groups.push(rec);
}
for(const c of controls){
 let ok=true;
 if(c.id==='direct_trainable_leaf')ok=c.reachable&&eq(c.gradient,derived.embedding.weight);
 else {
  const id=c.id==='embedding_frozen'?'embedding':c.id.startsWith('scalar_bias')?'scalar_bias':'vector_bias';
  for(const arm of ['a','b'])if(c[arm]){
   const s=c[arm],frozen=id==='embedding'?'weight':c.id.endsWith('_frozen_bias')?'bias':null;
   if(frozen)ok=ok&&s.Gradients[frozen]===null&&s.Trainable[frozen]===false&&s.Reachable[frozen]===false;
   if(id!=='embedding')ok=ok&&eq(s.Gradients.weight,derived[id].weight)&&s.Reachable.weight;
   if(c.id.endsWith('_biasless'))ok=ok&&!Object.hasOwn(s.Gradients,'bias');
  }
 }
 ck(ok,'Control '+c.id);controlChecks.push({id:c.id,passed:ok});
}
const frozen=json('frozen-before-run.json'),manifest=json('artifact-sha256.json');
const frozenChecks=frozen.files.map(x=>({...x,matches:hash(path.join(author,x.path))===x.sha256}));frozenChecks.forEach(x=>ck(x.matches,'Freeze '+x.path));
const manifestChecks=manifest.files.map(x=>({...x,matches:hash(path.join(author,x.path))===x.sha256}));manifestChecks.forEach(x=>ck(x.matches,'Manifest '+x.path));
const repeatChecks=['inputs.json','cases.json','controls.json','coordinates.json','summary.json','native-provenance.json'].map(p=>({path:p,authorSha256:hash(path.join(author,p)),rerunSha256:hash(path.join(review,'rerun',p)),identical:hash(path.join(author,p))===hash(path.join(review,'rerun',p))}));repeatChecks.forEach(x=>ck(x.identical,'Rerun '+x.path));
const timing={author:json('timing-memory.json'),reviewer:read(path.join(review,'rerun/timing-memory.json'))};
for(const [who,t]of Object.entries(timing))for(const x of t.timings)ck(near(x.microsecondsPerOperation,x.elapsedMs*1000/x.iterations),'Timing '+who+'/'+x.caseId+'/'+x.arm);
const result={reviewer:'/root/p86_independent_astra_review',utc:new Date().toISOString(),errors,rowCount:rows.length,uniqueRows:new Set(perRow.map(x=>x.key)).size,coordinateCount:groups.reduce((v,g)=>v+g.stability.length,0),derivedGradients:derived,groups,controlChecks,repeatChecks,frozenChecks,manifestChecks,
 chronology:{frozenUtc:frozen.utc,authorRuntimeUtc:json('environment.json').utc,freezeBeforeRuntime:Date.parse(frozen.utc)<Date.parse(json('environment.json').utc)},
 scoreCrosscheck:{scope:'Independent JS double weighted forward; raw Single JSON fields converted to exact float32 before derivative arithmetic',reviewerOnlyScoreRoundingBound:2e-6,maxScoreDifference:Math.max(...perRow.flatMap(x=>[x.scorePlusDelta,x.scoreMinusDelta]))},timing,perRow};
fs.writeFileSync(path.join(review,'arithmetic-validation.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({errors,rowCount:result.rowCount,uniqueRows:result.uniqueRows,coordinateCount:result.coordinateCount,derivedGradients:derived,groups:groups.map(({stability,...g})=>({...g,stableCoordinates:stability.filter(x=>x.recomputedStable).length})),controls:controlChecks,repeatChecks:repeatChecks.map(x=>({path:x.path,identical:x.identical})),frozenCount:frozenChecks.length,manifestCount:manifestChecks.length,scoreCrosscheck:result.scoreCrosscheck,rerunTimings:timing.reviewer.timings.map(x=>({caseId:x.caseId,arm:x.arm,microseconds:x.microsecondsPerOperation})),rerunWorkingSetMiB:timing.reviewer.workingSetAtEndBytes/2**20,rerunPeakMiB:timing.reviewer.peakWorkingSetBytes/2**20},null,2));
if(errors.length)process.exitCode=1;
