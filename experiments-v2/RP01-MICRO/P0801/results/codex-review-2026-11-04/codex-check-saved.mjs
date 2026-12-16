// Q009: the saved four ASCII rows, control vectors and receipts.
// This is a JS projection of the arithmetic and a reading of bytes. Native C# methods are not called.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
const [attempt, armsPath] = process.argv.slice(2);
let stage = 'arguments';
const checked = [];
const fail = (ok, reason) => { if (!ok) throw new Error(reason); };
const equal = (a,b,reason) => fail(JSON.stringify(a) === JSON.stringify(b), reason);
const close = (a,b,reason,tol=2e-7) => fail(Number.isFinite(a)&&Number.isFinite(b)&&Math.abs(a-b)<=tol, reason);
const sha = b => crypto.createHash('sha256').update(b).digest('hex');
const read = p => fs.readFileSync(p);
const load = p => JSON.parse(read(p).toString('utf8'));
const f = Math.fround;
const panel = [
  ['T1','C# result sign: 9-4 =','обучение и удержание','+'],
  ['T2','C# result sign: 4-9 =','обучение и удержание','-'],
  ['E1','C# result sign: 8-3 =','экзамен','+'],
  ['E2','C# result sign: 3-8 =','экзамен','-']
];
const controls = {C1:[5,4,0], C2:[10,0,-10]};
const draw = 0.12251277506468482;
function universe(rows, keys, key) {
  fail(Array.isArray(rows)&&rows.length===keys.length,'required count');
  const actual=rows.map(key);
  fail(new Set(actual).size===actual.length,'duplicate identity');
  equal([...actual].sort(),[...keys].sort(),'required identity universe');
}
function softmax(values) {
  const max=Math.max(...values);
  const ex=values.map(v=>f(Math.exp(f(v-max))));
  const sum=ex.reduce((a,v)=>f(a+v),0);
  return ex.map(v=>f(v/sum));
}
function distribution(logits,arm,p=.6) {
  fail(logits.every(Number.isFinite),'nonfinite logit');
  const x=logits.map(f), threshold=[...x].sort((a,b)=>b-a)[1];
  let kept=x.map(v=>v>=threshold?v:-Infinity);
  if(arm==='B'&&p<1) {
    const order=kept.map((v,i)=>({v,i})).sort((a,b)=>b.v-a.v||a.i-b.i);
    const probs=softmax(order.map(v=>v.v));
    let cumulative=0;
    const allowed=new Set();
    for(let i=0;i<order.length;i++){ if(cumulative<f(p))allowed.add(order[i].i); cumulative=f(cumulative+probs[i]); }
    kept=kept.map((v,i)=>allowed.has(i)?v:-Infinity);
  }
  const probs=softmax(kept), ids=probs.flatMap((v,i)=>v>0?[i]:[]);
  return {ids,probs:ids.map(i=>probs[i])};
}
function select(d,r,strict=false) {
  let acc=0;
  for(let i=0;i<d.ids.length;i++){acc+=d.probs[i];if(strict?r<acc:r<=acc)return d.ids[i];}
  throw new Error('saved draw outside positive support');
}
function verifyDistribution(ids,probs,d) {
  equal(ids,d.ids,'SUPPORT_FROM_LOGITS');
  fail(Array.isArray(probs)&&probs.length===d.probs.length,'probability count');
  probs.forEach((v,i)=>close(v,d.probs[i],'PROBABILITY_FROM_LOGITS'));
  close(probs.reduce((a,b)=>a+b,0),1,'probability mass');
}
function finiteTree(v) {
  if(typeof v==='number')fail(Number.isFinite(v),'nonfinite saved number');
  else if(v&&typeof v==='object')Object.values(v).forEach(finiteTree);
}
function parseState(b,optimizer=false) {
  let pos=0;
  const need=n=>fail(Number.isSafeInteger(n)&&n>=0&&pos+n<=b.length,'payload EOF@'+pos);
  const i=()=>{need(4);const x=b.readInt32LE(pos);pos+=4;return x;};
  const bytes=n=>{need(n);const x=b.subarray(pos,pos+n);pos+=n;return x;};
  const floats=n=>{const start=pos,payload=bytes(n*4);for(let k=0;k<n;k++)fail(Number.isFinite(payload.readFloatLE(k*4)),'nonfinite@'+(start+k*4));return {sha256:sha(payload),count:n};};
  const h={};
  if(optimizer){fail(bytes(8).toString()==='XIIGADWS','optimizer magic');h.version=i();h.step=i();}
  else{fail(i()===(0xC14F5241|0),'weights magic');h.version=i();h.kind=i();h.config=bytes(i()).toString('hex');}
  fail(h.version===2,'version');
  if(!optimizer)fail(h.kind===1,'full checkpoint kind');
  const count=i();fail(count===(optimizer?4:16),'record count');
  const entries=[];
  for(let n=0;n<count;n++){
    const len=i();fail(len>0&&len<=1024,'key length');
    const key=new TextDecoder('utf-8',{fatal:true}).decode(bytes(len));
    fail(!entries.some(x=>x.key===key),'duplicate state key');
    const rank=i();fail(rank>0&&rank<10,'rank');
    const dims=Array.from({length:rank},i);fail(dims.every(x=>x>0),'dimensions');
    const size=dims.reduce((a,b)=>a*b,1);
    if(optimizer){fail(i()===size,'moment length');entries.push({key,dims,first:floats(size),second:floats(size)});}
    else{need(8);const sizeBytes=Number(b.readBigInt64LE(pos));pos+=8;fail(sizeBytes===size*4,'weight length');entries.push({key,dims,...floats(size)});}
  }
  fail(pos===b.length,'trailing bytes');
  return {...h,entries,consumed:pos};
}
try {
  fail(attempt&&armsPath&&process.argv.length===4,'usage: node checker.mjs ATTEMPT ARMS');
  const before=load(path.join(attempt,'before.json')),after=load(path.join(attempt,'after.json'));
  const arms=load(armsPath),gold=load(path.join(attempt,'gold-oracle.json'));
  const consumer=load(path.join(attempt,'consumer-completion-0001/receipt.json'));
  const resource=load(path.join(attempt,'sampler-resource-0001/receipt.json'));
  [before,after,arms,gold,consumer,resource].forEach(finiteTree);
  const rowIds=panel.map(x=>x[0]);
  stage='fixed-panel';
  for(const file of [gold,before,after]){
    universe(file.rows,rowIds,x=>x.id);
    for(const [id,prompt,kind,answer] of panel){
      const row=file.rows.find(x=>x.id===id);
      equal([row.prompt,row.kind,row.gold],[prompt,kind,answer],'prompt/kind/arithmetic gold');
    }
  }
  const recomputed=[];
  for(const frame of [before,after]){
    stage='logits-to-greedy-and-logP';
    for(const row of frame.rows){
      fail(row.logits.length===256&&row.logits.every(Number.isFinite),'256 finite logits');
      equal(row.prompt_token_ids,[...Buffer.from(row.prompt,'utf8')],'prompt bytes');
      const x=row.logits.map(f),max=Math.max(...x),lZ=max+Math.log(x.reduce((s,v)=>s+Math.exp(v-max),0));
      const selected=x.indexOf(max),answer=Buffer.from([selected]).toString('utf8');
      equal([row.greedy_token_id,row.greedy_text,row.greedy_correct],[selected,answer,answer===row.gold],'greedy raw verdict');
      for(const [field,id] of [['log_probability_plus',43],['log_probability_minus',45],['log_probability_gold',row.gold.charCodeAt(0)],['log_probability_other',row.gold==='+'?45:43]])close(row[field],x[id]-lZ,field,1e-6);
      equal(row.gold_preferred,row.log_probability_gold>row.log_probability_other,'gold preference');
      equal([row.forward_calls,row.generated_token_count,row.stop_reason],[1,1,'LENGTH_LIMIT'],'reader counts');
      recomputed.push({stage:frame.stage,id:row.id,gold:row.gold,answer,correct:answer===row.gold,gold_nll:-(x[row.gold.charCodeAt(0)]-lZ),margin:row.log_probability_gold-row.log_probability_other});
    }
  }
  const keys=rowIds.flatMap(id=>['A/'+id,'B/'+id]);
  universe(arms.model_samples,keys,x=>x.arm+'/'+x.row_id);
  universe(arms.component_samples,['A/C1','B/C1','A/C2','B/C2'],x=>x.arm+'/'+x.row_id);
  close(arms.shared_draw,draw,'fixed draw',1e-15);
  const samples=[];
  for(const s of [...arms.model_samples,...arms.component_samples]){
    stage='primary-logits-policy-binding';
    const row=after.rows.find(x=>x.id===s.row_id),logits=row?row.logits:controls[s.row_id];
    fail(logits,'missing logits');
    equal(s.logits_source,row?'model':'component','source kind');
    const d=distribution(logits,s.arm);
    verifyDistribution(s.support_token_ids,s.support_probabilities,d);
    equal(s.support_size,d.ids.length,'support size');close(s.random_draw,draw,'draw binding',1e-15);
    stage='primary-draw-output-gold';
    const id=select(d,s.random_draw),answer=row?Buffer.from([id]).toString('utf8'):'не применяется';
    equal([s.selected_token_id,s.decoded_answer,s.correct_versus_independent_gold],[id,answer,row?answer===row.gold:false],'selected ID / decoded / gold verdict');
    samples.push({arm:s.arm,row_id:s.row_id,...d,selected:id,answer});
  }
  stage='component-p1-parity';
  universe(arms.top_p_one_parity,['C1','C2'],x=>x.id);
  for(const c of arms.top_p_one_parity){equal(c.top_p,1,'p1');equal(distribution(controls[c.id],'A',1),distribution(controls[c.id],'B',1),'p1 distributions');equal(c.distributions_identical,true,'p1 saved verdict');}
  stage='consumer-saved-binding';
  universe(consumer.comparison,keys,x=>x.arm+'/'+x.row_id);
  for(const c of consumer.comparison){
    const row=after.rows.find(x=>x.id===c.row_id),d=distribution(row.logits,c.arm);
    equal([c.prompt,c.kind,c.gold],[row.prompt,row.kind,row.gold],'consumer panel');
    for(const prefix of ['expected','actual'])verifyDistribution(c[prefix+'_support_token_ids'],c[prefix+'_support_probabilities'],d);
    const id=select(d,c.random_draw,true),answer=Buffer.from([id]).toString('utf8');
    close(c.random_draw,draw,'consumer draw',1e-15);close(c.rng_next_draw_after_generation,.3506202364110482,'second draw receipt',1e-15);
    equal([c.actual_token_id,c.expected_token_id,c.strict_boundary_choice,c.legacy_boundary_choice],[id,id,id,id],'consumer choices');
    equal([c.actual_decoded,c.expected_decoded,c.generated_text],[answer,answer,answer],'consumer raw outputs');
    equal(c.answer_correct_versus_independent_gold,answer===row.gold,'consumer verdict');
    equal(c.gold_in_support,d.ids.includes(row.gold.charCodeAt(0)),'gold support');
    close(c.gold_probability_after_filters,d.probs[d.ids.indexOf(row.gold.charCodeAt(0))]??0,'gold probability');
    equal([c.sampler_calls_for_this_generation,c.prefill_forward_calls,c.decode_forward_calls,c.generated_token_count],[1,1,0,1],'consumer observed counts');
    fail(c.caller_chain.includes('Inference.TextGenerator.GenerateCore'),'consumer caller receipt');
    fail(c.logits_match_saved_attempt&&c.reconstruction_matches_actual&&c.exactly_one_draw_consumed,'consumer saved receipts');
  }
  stage='resource-aggregate-binding';
  const rr=resource['результаты_по_плечам'];
  universe(rr,keys,x=>x['плечо'][0]+'/'+x['строка']);
  for(const s of rr){
    const d=distribution(after.rows.find(x=>x.id===s['строка']).logits,s['плечо'][0]);
    fail(s['выбранные_знаки'].every(x=>d.ids.includes(x['знак'])&&Number.isInteger(x['раз'])&&x['раз']>0),'resource supported histogram');
    fail(new Set(s['выбранные_знаки'].map(x=>x['знак'])).size===s['выбранные_знаки'].length,'duplicate histogram');
    equal(s['выбранные_знаки'].reduce((sum,x)=>sum+x['раз'],0),1000,'histogram total');
    equal(s['измеренных_вызовов'],1000,'measured calls');
  }
  const median=x=>[...x].sort((a,b)=>a-b)[2],mean=x=>x.reduce((a,b)=>a+b,0)/x.length;
  const costs=[];
  universe(resource['сравнение_по_строкам'],rowIds,x=>x['строка']);
  for(const row of resource['сравнение_по_строкам'])for(const axis of ['время','память']){
    const v=row[axis],a=v['медианы_повторов_A'],b=v['медианы_повторов_B'];
    fail(a.length===5&&b.length===5&&[...a,...b].every(x=>Number.isFinite(x)&&x>0),'five positive medians');
    const diff=b.map((x,i)=>x-a[i]),m=mean(diff),sd=Math.sqrt(diff.reduce((s,x)=>s+(x-m)**2,0)/4);
    equal(v['парные_разности_B_минус_A'],diff,'paired differences');
    for(const [field,value] of [['медиана_плеча_A_прежнее',median(a)],['медиана_плеча_B_нынешнее',median(b)],['средняя_парная_разность',m],['выборочное_отклонение_по_повторам',sd],['пол_шума',2*sd],['относительная_разница_процентов',100*m/median(a)]])close(v[field],value,'resource '+field,.000051);
    equal(v['различие_доказано'],Math.abs(m)>2*sd,'noise verdict');
    costs.push({id:row['строка'],axis,a:median(a),b:median(b),mean_delta:m,noise_floor:2*sd,median_ratio:median(b)/median(a)});
  }
  stage='static-state-format';
  const weights=parseState(read(path.join(attempt,'S1.weights.bin'))),optimizer=parseState(read(path.join(attempt,'S1.optimizer.bin')),true);
  equal(optimizer.step,404,'saved step');
  for(const e of optimizer.entries){const w=weights.entries.find(x=>x.key===e.key);fail(w&&e.key.startsWith('lora.'),'moment recipient');equal(e.dims,w.dims,'moment shape');}
  stage='trusted-input-provenance';
  // A comparison of fixed logits after the semantic stages; the arms do not get a hash gate.
  equal(sha(read(path.join(attempt,'after.json'))),'94c66a7047aca2b35fada02815934c82f29d193cf894467ba9dd953476ef3496','fixed after bytes');
  const metrics=load(path.join(attempt,'metrics.json'));
  for(const role of ['weights','optimizer','random'])equal(sha(read(path.join(attempt,metrics.learning.saved_state[role+'_file']))),metrics.learning.saved_state[role+'_sha256'],'saved S1 '+role);
  checked.push({panels:8,primary_samples:12,consumer_rows:8,p1_controls:2,resource_arm_histograms:8,resource_axis_rows:8,weights:16,moment_entries:4});
  console.log(JSON.stringify({status:'PASS_SAVED_PROJECTION',stage:'complete',checked,recomputed,samples,costs,static_state:{weights,optimizer},native_calls:0,limits:['Consumer raw callback logits are not separately saved; booleans are historical receipts.','Resource per-call draws/times/allocations are not saved; histogram and five-block medians only.','Float32 JS arithmetic tolerance 2e-7 is not native C# parity.','No fresh native load or model execution.']},null,2));
} catch(error) {
  console.log(JSON.stringify({status:'REJECTED',stage,reason:error.message,checked,native_calls:0},null,2));
  process.exitCode=2;
}
