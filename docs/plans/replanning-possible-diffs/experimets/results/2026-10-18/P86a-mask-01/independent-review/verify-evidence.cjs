// Independent arithmetic review of recorded evidence; no native/model execution.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const review=__dirname, author=path.dirname(review);
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const json=n=>read(path.join(author,n));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const input=json('inputs.json'), rows=json('coordinates.json'), summaries=json('summary.json');
const errors=[], perRow=[], summaryChecks=[], oracleChecks=[];
const check=(condition,message)=>{if(!condition)errors.push(message);};
const close=(a,b,tol=2e-14)=>Math.abs(a-b)<=tol*Math.max(1,Math.abs(a),Math.abs(b));
const sign=(v,tiny)=>Math.abs(v)<=tiny?0:Math.sign(v);
const key=r=>[r.CaseId,r.Dtype,r.Coordinate,r.H].join('|');
const expectedRows=input.caseIds.length*input.logits.length*(input.float32.steps.length+input.float64.steps.length);
check(rows.length===expectedRows,'Unexpected row count');
check(new Set(rows.map(key)).size===rows.length,'Duplicate coordinate/step keys');
const score=(logits,mask)=>{
  let total=mask.reduce((a,b)=>a+b,0), value=0;
  for(let t=0;t<mask.length;t++) {
    const x=logits.slice(t*3,t*3+3), e=x.map(Math.exp), z=e.reduce((a,b)=>a+b,0);
    value+=mask[t]*Math.log(e[input.ids[t+1]]/z);
  }
  return value/total;
};
const oracle=(logits,mask,corrected)=>{
  const result=Array(logits.length).fill(0),den=corrected?mask.reduce((a,b)=>a+b,0):mask.filter(x=>x>0).length;
  for(let t=0;t<mask.length;t++)if(mask[t]>0) {
    const e=logits.slice(t*3,t*3+3).map(Math.exp),z=e.reduce((a,b)=>a+b,0),scale=(corrected?mask[t]:1)/den;
    for(let j=0;j<3;j++)result[t*3+j]=((j===input.ids[t+1]?1:0)-e[j]/z)*scale;
  }
  return result;
};
for(const r of rows) {
  const cfg=r.Dtype==='native_float32'?input.float32:input.float64;
  const ci=input.caseIds.indexOf(r.CaseId), mask=input.masks[ci];
  const theta=input.logits.map(x=>r.Dtype==='native_float32'?Math.fround(x):x);
  const n=(r.ScorePlus-r.ScoreMinus)/(r.ThetaPlus-r.ThetaMinus);
  const ae=Math.abs(r.A-n),be=Math.abs(r.B-n);
  const ar=ae/Math.max(Math.abs(r.A),Math.abs(n),cfg.tiny),br=be/Math.max(Math.abs(r.B),Math.abs(n),cfg.tiny);
  const issues=[];
  for(const [label,a,b]of [['Theta',r.Theta,theta[r.Coordinate]],['Numerical',r.Numerical,n],['AAbs',r.AAbs,ae],['BAbs',r.BAbs,be],['ARel',r.ARel,ar],['BRel',r.BRel,br]])if(!close(a,b))issues.push(label);
  const multiplier=r.H/Math.max(1,Math.abs(r.Theta));
  if(!cfg.steps.some(x=>close(x,multiplier)))issues.push('H outside preregistered sweep');
  const plus=r.Dtype==='native_float32'?Math.fround(r.Theta+r.H):r.Theta+r.H;
  const minus=r.Dtype==='native_float32'?Math.fround(r.Theta-r.H):r.Theta-r.H;
  if(plus!==r.ThetaPlus||minus!==r.ThetaMinus)issues.push('Representable perturbation mismatch');
  if(r.APass!==(ae<=cfg.absTolerance||ar<=cfg.relTolerance)||r.BPass!==(be<=cfg.absTolerance||br<=cfg.relTolerance))issues.push('Pass flag');
  if(r.NumericalSign!==sign(n,cfg.tiny)||r.ASign!==sign(r.A,cfg.tiny)||r.BSign!==sign(r.B,cfg.tiny))issues.push('Sign');
  if(Object.values(r).some(x=>typeof x==='number'&&!Number.isFinite(x)))issues.push('Nonfinite');
  const oa=oracle(theta,mask,false)[r.Coordinate], ob=oracle(theta,mask,true)[r.Coordinate];
  const oaDelta=Math.abs(oa-r.A),obDelta=Math.abs(ob-r.B);
  // Reviewer-only rounding check; this does not redefine experiment tolerances.
  const oracleTolerance=r.Dtype==='native_float32'?2e-7:1e-14;
  if(oaDelta>oracleTolerance||obDelta>oracleTolerance)issues.push('Independent closed-form oracle mismatch');
  const lp=theta.slice(), lm=theta.slice();lp[r.Coordinate]=r.ThetaPlus;lm[r.Coordinate]=r.ThetaMinus;
  const scorePlusDelta=Math.abs(score(lp,mask)-r.ScorePlus),scoreMinusDelta=Math.abs(score(lm,mask)-r.ScoreMinus);
  const scoreTolerance=r.Dtype==='native_float32'?3e-7:1e-14;
  if(scorePlusDelta>scoreTolerance||scoreMinusDelta>scoreTolerance)issues.push('Independent weighted score mismatch');
  check(!issues.length,key(r)+': '+issues.join(', '));
  perRow.push({key:key(r),issues,independentADelta:oaDelta,independentBDelta:obDelta,scorePlusDelta,scoreMinusDelta});
}
for(const s of summaries) {
  const rs=rows.filter(r=>r.CaseId===s.caseId&&r.Dtype===s.dtype),cfg=s.dtype==='native_float32'?input.float32:input.float64;
  check(rs.length===input.logits.length*cfg.steps.length,'Group count '+s.caseId+'/'+s.dtype);
  const aPass=rs.filter(r=>r.APass).length,bPass=rs.filter(r=>r.BPass).length;
  const aMaxAbs=Math.max(...rs.map(r=>r.AAbs)),bMaxAbs=Math.max(...rs.map(r=>r.BAbs));
  const aMaxRel=Math.max(...rs.map(r=>r.ARel)),bMaxRel=Math.max(...rs.map(r=>r.BRel));
  const aSignMismatch=rs.filter(r=>r.ASign!==r.NumericalSign).length,bSignMismatch=rs.filter(r=>r.BSign!==r.NumericalSign).length;
  const stability=Array.from({length:input.logits.length},(_,coordinate)=>{
    const group=rs.filter(r=>r.Coordinate===coordinate),ns=group.map(r=>r.Numerical);
    const spread=Math.max(...ns)-Math.min(...ns),limit=cfg.absTolerance+cfg.relTolerance*Math.max(...ns.map(Math.abs));
    const stored=s.stability.find(x=>x.coordinate===coordinate);
    check(stored&&close(stored.spread,spread)&&close(stored.limit,limit)&&stored.stable===(spread<=limit),'Stability mismatch');
    return {coordinate,spread,limit,stable:spread<=limit};
  });
  const rec={caseId:s.caseId,dtype:s.dtype,observations:rs.length,aPass,bPass,aMaxAbs,bMaxAbs,aMaxRel,bMaxRel,aSignMismatch,bSignMismatch,stableCoordinates:stability.filter(x=>x.stable).length,stability};
  for(const [k,v]of Object.entries(rec))if(typeof v==='number')check(close(s[k],v),'Summary mismatch '+s.caseId+'/'+s.dtype+'/'+k);
  const active=rs.filter(r=>r.Coordinate<6),unused=rs.filter(r=>r.Coordinate>=6);
  rec.activeAFails=active.filter(r=>!r.APass).length;
  rec.unusedExactZeros=unused.every(r=>r.A===0&&r.B===0&&r.Numerical===0);
  if(s.caseId==='zero_token')rec.maskedRowExactZeros=rs.filter(r=>r.Coordinate<3).every(r=>r.A===0&&r.B===0&&r.Numerical===0);
  summaryChecks.push(rec);
}
const frozen=json('frozen-before-run.json'),oldFrozen=json('attempt-01-stale-debug/frozen-before-run.json');
const frozenChecks=frozen.files.map(x=>({...x,currentSha256:hash(path.join(author,x.path)),matches:hash(path.join(author,x.path))===x.sha256}));
frozenChecks.forEach(x=>check(x.matches,'Frozen hash mismatch '+x.path));
const preregAndInputsUnchangedAcrossAttempts=['preregistration.md','inputs.json','run.ps1'].map(p=>({path:p,same:oldFrozen.files.find(x=>x.path===p).sha256===frozen.files.find(x=>x.path===p).sha256}));
preregAndInputsUnchangedAcrossAttempts.forEach(x=>check(x.same,'Unexpected prereg/input/wrapper change '+x.path));
const oldProgram=fs.readFileSync(path.join(author,'attempt-01-stale-debug/Program.cs.txt'),'utf8');
const oldProject=fs.readFileSync(path.join(author,'attempt-01-stale-debug/P86Harness.csproj.txt'),'utf8');
const amendmentOnlyChangesDebugToRelease=oldProgram.replaceAll('/Debug/net9.0','/Release/net9.0')===fs.readFileSync(path.join(author,'harness/Program.cs'),'utf8')&&oldProject.replaceAll('/Debug/net9.0','/Release/net9.0')===fs.readFileSync(path.join(author,'harness/P86Harness.csproj'),'utf8');
check(amendmentOnlyChangesDebugToRelease,'Amendment changed more than reference paths');
const manifest=json('artifact-sha256.json');
const manifestChecks=manifest.files.map(x=>({...x,match:hash(path.join(author,x.path))===x.sha256,bytesMatch:fs.statSync(path.join(author,x.path)).size===x.bytes}));
manifestChecks.forEach(x=>check(x.match&&x.bytesMatch,'Author manifest mismatch '+x.path));
const repeatChecks=['inputs.json','coordinates.json','summary.json','edges.json','legacy-caller.json','native-provenance.json'].map(f=>({path:f,authorSha256:hash(path.join(author,f)),reviewerSha256:hash(path.join(review,'rerun',f)),identical:hash(path.join(author,f))===hash(path.join(review,'rerun',f))}));
repeatChecks.forEach(x=>check(x.identical,'Rerun differs '+x.path));
const env=json('environment.json'),envR=read(path.join(review,'rerun/environment.json'));
const authorTiming=json('timing-memory.json'),reviewerTiming=read(path.join(review,'rerun/timing-memory.json'));
const timing=t=>({elapsedMs:t.elapsedMs,iterations:t.iterations,microsecondsPerCall:t.microsecondsPerCall,recomputedMicroseconds:t.elapsedMs*1000/t.iterations,workingSetBeforeMiB:t.workingSetBeforeBytes/2**20,workingSetAfterMiB:t.workingSetAfterBytes/2**20,peakWorkingSetMiB:t.peakWorkingSetBytes/2**20,allocatedBytesInTimedLoop:t.allocatedBytesInTimedLoop,scope:t.memoryScope});
check(close(authorTiming.microsecondsPerCall,authorTiming.elapsedMs*1000/authorTiming.iterations),'Author timing arithmetic');
check(close(reviewerTiming.microsecondsPerCall,reviewerTiming.elapsedMs*1000/reviewerTiming.iterations),'Reviewer timing arithmetic');
const chronology={frozenUtc:frozen.utc,runEnvironmentUtc:env.utc,authorRunEnded:json('command-receipts.json')[1].utcEnd,reviewerRunUtc:envR.utc,
  frozenPredatesAuthorRuntime:Date.parse(frozen.utc)<Date.parse(env.utc),scope:'Local recorded timestamps and matching content hashes; not external immutable timestamp attestation.'};
check(chronology.frozenPredatesAuthorRuntime,'Frozen receipt does not predate runtime');
const result={reviewer:'/root/p86_independent_astra_review',utc:new Date().toISOString(),scope:'Focused JSON/hash arithmetic validation; not another learning experiment',errors,
  rows:rows.length,nativeRows:rows.filter(r=>r.Dtype==='native_float32').length,simulationRows:rows.filter(r=>r.Dtype==='simulation_float64').length,uniqueKeys:new Set(rows.map(key)).size,
  groups:summaryChecks,oracle:{formula:'(oneHot-softmax)*mask/sum(mask), legacy comparator (oneHot-softmax)/positive-mask-count; independently written JS double calculations',nativeGradientRoundingTolerance:2e-7,doubleGradientTolerance:1e-14,nativeScoreRoundingTolerance:3e-7,doubleScoreTolerance:1e-14,maxADelta:Math.max(...perRow.map(x=>x.independentADelta)),maxBDelta:Math.max(...perRow.map(x=>x.independentBDelta)),maxScoreDelta:Math.max(...perRow.flatMap(x=>[x.scorePlusDelta,x.scoreMinusDelta]))},
  frozenChecks,preregAndInputsUnchangedAcrossAttempts,amendmentOnlyChangesDebugToRelease,manifestChecks,repeatChecks,chronology,
  timing:{author:timing(authorTiming),reviewer:timing(reviewerTiming)},perRow};
fs.writeFileSync(path.join(review,'arithmetic-validation.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({rows:result.rows,nativeRows:result.nativeRows,simulationRows:result.simulationRows,uniqueKeys:result.uniqueKeys,errors,oracle:result.oracle,repeatChecks:repeatChecks.map(x=>({path:x.path,identical:x.identical})),frozenCount:frozenChecks.length,manifestCount:manifestChecks.length,amendmentOnlyChangesDebugToRelease,groups:summaryChecks.map(({caseId,dtype,aPass,bPass,aMaxAbs,bMaxAbs,activeAFails,stableCoordinates})=>({caseId,dtype,aPass,bPass,aMaxAbs,bMaxAbs,activeAFails,stableCoordinates}))},null,2));
if(errors.length)process.exitCode=1;
