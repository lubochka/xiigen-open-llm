// Saved-data projection for P09; no C# loader, model or training is executed.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
const [inputRoot, logitsFile] = process.argv.slice(2);
let stage = 'ARGUMENTS';
const check = (ok, reason, detail = null) => { if (!ok) throw Object.assign(new Error(reason), { detail }); };
const equal = (a,b) => JSON.stringify(a) === JSON.stringify(b);
const finite = (x) => typeof x === 'number' && Number.isFinite(x);
const sha = b => crypto.createHash('sha256').update(b).digest('hex');
const read = name => JSON.parse(fs.readFileSync(path.join(inputRoot,name),'utf8'));
const expected = [
  {id:'T1',prompt:'C# result sign: 9-4 =',kind:'обучение и удержание',left:9,right:4},
  {id:'T2',prompt:'C# result sign: 4-9 =',kind:'обучение и удержание',left:4,right:9},
  {id:'E1',prompt:'C# result sign: 8-3 =',kind:'экзамен',left:8,right:3},
  {id:'E2',prompt:'C# result sign: 3-8 =',kind:'экзамен',left:3,right:8}
].map(x=>({...x,gold:x.left>x.right?'+':'-',ids:[...Buffer.from(x.prompt,'utf8')]}));
const exactRows = (rows, key, label) => {
  check(Array.isArray(rows) && rows.length === 4, 'REQUIRED_ROW_COUNT',label);
  const ids=rows.map(x=>x[key]);
  check(new Set(ids).size===4 && equal([...ids].sort(),expected.map(x=>x.id).sort()),'REQUIRED_ROW_SET',label);
  return new Map(rows.map(x=>[x[key],x]));
};
const identity = (r,e) => check(r.prompt===e.prompt && r.gold===e.gold && r.kind===e.kind,'ROW_IDENTITY',e.id);
const array256 = a => {
  check(Array.isArray(a)&&a.length===256&&a.every(finite),'LOGIT_SHAPE_OR_FINITE');
  const f=a.map(Math.fround); check(f.every(Number.isFinite),'FLOAT32_NONFINITE'); return f;
};
const argmax = a => a.reduce((best,v,i)=>v>a[best]?i:best,0);
const close = (a,b,reason,detail) => check(finite(a)&&finite(b)&&Math.abs(a-b)<=1e-10,reason,detail);
const probabilities = a => { const m=Math.max(...a); const z=m+Math.log(a.reduce((s,x)=>s+Math.exp(x-m),0));return a.map(x=>x-z); };
const logBinding=(r,a,e)=>{
  const l=probabilities(a), gi=e.gold.charCodeAt(0), oi=gi===43?45:43;
  for(const [field,id] of [['plus',43],['minus',45],['gold',gi],['other',oi]])close(r['log_probability_'+field],l[id],'LOG_PROBABILITY_FROM_FLOAT32',{id:e.id,field});
  return {nll:-l[gi],margin:l[gi]-l[oi]};
};
try {
  check(process.argv.length===4&&inputRoot&&logitsFile,'EXACT_TWO_ARGUMENTS');
  stage='FIXED_SCHEMA_AND_STATE';
  const before=read('before.json'),after=read('after.json'),arms=read('arms.json'),metrics=read('metrics.json'),status=read('status.json'),gold=read('gold-oracle.json');
  const logits=JSON.parse(fs.readFileSync(logitsFile,'utf8'));
  const b=exactRows(before.rows,'id','before'),a=exactRows(after.rows,'id','after'),ar=exactRows(arms.rows,'id','arms'),mr=exactRows(metrics.comparison.rows,'id','metrics'),gr=exactRows(gold.rows,'id','gold');
  const la=exactRows(logits.arm_a,'row_id','arm_a'),lb=exactRows(logits.arm_b,'row_id','arm_b');
  check(logits.vocabulary_size===256,'VOCABULARY');
  check(equal(status.metrics,metrics),'STATUS_METRICS_BINDING');
  check(equal(arms.rows,metrics.comparison.rows),'ARMS_METRICS_BINDING');
  check(before.optimizer_step===400&&after.optimizer_step===404,'OPTIMIZER_STEPS');
  check(equal(metrics.learning.order,['T1','T2','T1','T2'])&&metrics.learning.updates_applied===4&&metrics.learning.backward_calls===4,'LEARNING_RECIPE');
  check(Array.isArray(metrics.learning.losses)&&metrics.learning.losses.length===4&&metrics.learning.losses.every(finite),'LEARNING_LOSSES');
  const settings={max_new_tokens:1,temperature:0,top_k:0,top_p:1,verified_eos_token:null,seed:20261027};
  for(const r of [before,after])for(const [k,v] of Object.entries(settings))check(r.readout_settings[k]===v,'READOUT_SETTINGS',k);
  const frozenState={
    weights_file:'S1.weights.bin',weights_sha256:'d4817625ffcd3d5cb5939d2793731881393dd814050f0d9fff6f0585647b1e78',
    optimizer_file:'S1.optimizer.bin',optimizer_sha256:'7b35c9cf47f601f76d98e6cb8e4fc34a870ef35a5fd1ccc84c2e321f7d458aff',
    random_file:'S1.rng.json',random_sha256:'fd5ebc3cc4be30392246ed07eed86c10dd97b1320a3e3ddf6a8e555c228d206e'
  };
  check(equal(metrics.learning.saved_state,frozenState),'S1_DECLARED_IDENTITY');
  for(const kind of ['weights','optimizer','random'])check(sha(fs.readFileSync(path.join(inputRoot,frozenState[kind+'_file'])))===frozenState[kind+'_sha256'],'S1_PAYLOAD_IDENTITY',kind);
  const tokenizer=JSON.parse(fs.readFileSync(path.resolve(inputRoot,'../../src/byte-identity-tokenizer.json'),'utf8'));
  check(equal(tokenizer.Merges,[])&&Object.keys(tokenizer.Vocab).length===256,'TOKENIZER_SHAPE');
  for(let i=0;i<256;i++)check(tokenizer.Vocab[i]===Buffer.from([i]).toString('base64'),'TOKENIZER_BYTE_IDENTITY',i);
  check(equal(arms.tolerances,{max_absolute:1e-5,max_relative:1e-4,dtype:'float32'}),'FROZEN_TOLERANCES');
  const rows=[], perPositions=[];let total=0,maxAbs=0,maxRel=0,bitsDifferent=0;
  for(const e of expected){
    for(const r of [b.get(e.id),a.get(e.id),ar.get(e.id),gr.get(e.id)])identity(r,e);
    for(const [arm,row] of [['A',la.get(e.id)],['B',lb.get(e.id)]]){
      check(row.arm===arm&&equal(row.prompt_token_ids,e.ids),'PROMPT_IDS',e.id);
      check(Array.isArray(row.logits_by_position)&&row.logits_by_position.length===21&&Array.isArray(row.position_argmax)&&row.position_argmax.length===21,'POSITION_SHAPE',e.id);
      check(row.cache_length_before===(arm==='A'?null:0)&&row.cache_length_after===(arm==='A'?null:21),'CACHE_LENGTH',e.id);
    }
    check(equal(b.get(e.id).prompt_token_ids,e.ids)&&equal(ar.get(e.id).prompt_token_ids,e.ids),'PANEL_TOKEN_IDENTITY',e.id);
    const A=la.get(e.id),B=lb.get(e.id),summary=ar.get(e.id);let rowAbs=0,rowRel=0;
    check(summary.input_length===21&&summary.positions_total===21&&Array.isArray(summary.position_details)&&summary.position_details.length===21,'SUMMARY_POSITION_SET',e.id);
    for(let p=0;p<21;p++){
      const x=array256(A.logits_by_position[p]),y=array256(B.logits_by_position[p]);
      stage='NUMERICAL_PARITY';let abs=0,rel=0;
      for(let c=0;c<256;c++){
        const d=Math.abs(x[c]-y[c]),scale=Math.max(Math.abs(x[c]),Math.abs(y[c])),r=scale?d/scale:0;
        abs=Math.max(abs,d);rel=Math.max(rel,r);total++;if(!Object.is(x[c],y[c]))bitsDifferent++;
        check(d<=1e-5&&r<=1e-4,'FULL_CACHE_LOGIT_MISMATCH',{row:e.id,position:p,candidate:c,full:x[c],cached:y[c],absolute:d,relative:r});
      }
      rowAbs=Math.max(rowAbs,abs);rowRel=Math.max(rowRel,rel);maxAbs=Math.max(maxAbs,abs);maxRel=Math.max(maxRel,rel);
      stage='ARGMAX_AND_SUMMARY_BINDING';const ax=argmax(x),bx=argmax(y),s=summary.position_details[p];
      check(ax===bx&&A.position_argmax[p]===ax&&B.position_argmax[p]===bx,'ARGMAX_FROM_LOGITS',{row:e.id,p});
      check(s.position===p&&s.token_id===e.ids[p]&&s.arm_a_argmax===ax&&s.arm_b_argmax===bx&&s.argmax_equal===true,'POSITION_SUMMARY',{row:e.id,p});
      close(s.max_absolute_difference,abs,'POSITION_MAX_ABS');close(s.max_relative_difference,rel,'POSITION_MAX_REL');
      perPositions.push({id:e.id,position:p,argmax:ax,max_absolute:abs,max_relative:rel});
    }
    check(summary.cache_oracle.initial_length===0&&summary.cache_oracle.final_length===21&&summary.cache_oracle.equals_input_length===true,'CACHE_ORACLE',e.id);
    check(summary.positions_with_equal_argmax===21&&summary.all_argmax_equal===true&&summary.complete_one_token_answer_equal===true,'ROW_PARITY_SUMMARY',e.id);
    close(summary.max_absolute_difference,rowAbs,'ROW_MAX_ABS');close(summary.max_relative_difference,rowRel,'ROW_MAX_REL');
    check(summary.within_absolute_tolerance===true&&summary.within_relative_tolerance===true,'ROW_TOLERANCE_SUMMARY');
    const last=array256(A.logits_by_position[20]),token=argmax(last),text=Buffer.from([token]).toString('utf8');
    for(const r of [A,B])check(r.last_position_argmax===token&&r.last_position_decoded===text,'LAST_TOKEN_BINDING',e.id);
    const br=b.get(e.id),af=a.get(e.id),bl=array256(br.logits),bt=argmax(bl),btext=Buffer.from([bt]).toString('utf8');
    check(br.greedy_token_id===bt&&br.greedy_text===btext&&br.greedy_correct===(btext===e.gold),'BEFORE_OUTPUT_BINDING',e.id);
    check(af.answer===text&&af.correct===(text===e.gold)&&af.matches_arm_a_last_argmax===true&&af.matches_arm_b_last_argmax===true,'ORDINARY_OUTPUT_BINDING',e.id);
    check(summary.last_position_argmax_a===token&&summary.last_position_argmax_b===token&&summary.last_position_decoded_a===text&&summary.last_position_decoded_b===text&&summary.arm_a_correct_versus_gold===(text===e.gold)&&summary.arm_b_correct_versus_gold===(text===e.gold),'ANSWER_SUMMARY',e.id);
    check(br.forward_calls===1&&br.generated_token_count===1&&af.generated_token_count===1&&af.prompt_token_count===21&&br.stop_reason==='LENGTH_LIMIT'&&af.stop_reason==='LENGTH_LIMIT','GENERATION_RECEIPT',e.id);
    const prior=logBinding(br,bl,e),final=logBinding(af,last,e);
    check(br.gold_preferred===(prior.margin>0),'BEFORE_PREFERENCE',e.id);
    rows.push({id:e.id,kind:e.kind,gold:e.gold,before:btext,full:text,cached:text,ordinary:af.answer,correct_before:br.greedy_correct,correct_after:af.correct,nll_before:prior.nll,nll_after:final.nll,nll_change_percent:100*(final.nll/prior.nll-1),margin_before:prior.margin,margin_after:final.margin,margin_delta:final.margin-prior.margin});
  }
  stage='FINALIZER';
  check(total===21504&&perPositions.length===84,'FULL_COMPARISON_COUNT');
  for(const field of ['all_positions_argmax_equal','all_complete_answers_equal','numerical_parity_within_card_tolerances'])check(arms.summary[field]===true&&metrics.comparison[field]===true,'PARITY_AGGREGATE',field);
  close(arms.summary.max_absolute_difference,maxAbs,'MAX_ABS_AGGREGATE');close(arms.summary.max_relative_difference,maxRel,'MAX_REL_AGGREGATE');
  const im=metrics.state_immutability_during_reading;
  for(const prefix of ['trainable','frozen','optimizer','random_state','adapters'])check(typeof im[prefix+'_sha256_before']==='string'&&im[prefix+'_sha256_before']===im[prefix+'_sha256_after'],'STATE_READING_HASH_PAIR',prefix);
  check(im.proven===true&&arms.zero_adapter_control.executed===false&&metrics.controls.zero_adapter_control_executed===false,'CONTROL_STATUS');
  const counts={model_forwards:20,forwards_before:4,forwards_training:4,forwards_arm_a_full:4,forwards_arm_b_cache:4,forwards_ordinary_generation:4,backwards:4,updates:4,generations_before:4,generations_after:4,reruns:0};
  for(const [k,v] of Object.entries(counts))check(metrics.budget.actual[k]===v&&status.actual_counts[k]===v,'CALL_LEDGER',k);
  check(status.execution_status==='COMPLETED'&&status.error_code===null,'HISTORICAL_TERMINAL');
  const result={schema:'P09-saved-projection-v1',procedure_integrity:'VALID',stage:'COMPLETE',input_root:path.resolve(inputRoot),logits_input:path.resolve(logitsFile),compared_values:total,compared_positions:84,float32_bit_differences:bitsDifferent,max_absolute:maxAbs,max_relative:maxRel,rows,gained:rows.filter(x=>!x.correct_before&&x.correct_after).map(x=>x.id),lost:rows.filter(x=>x.correct_before&&!x.correct_after).map(x=>x.id),scientific_result:'FULL_EMPTY_PREFILL_PARITY; NO_ANSWER_ACQUISITION',native_execution:'UNRUN',model_calls:0};
  console.log(JSON.stringify(result,null,2));
}catch(error){console.log(JSON.stringify({schema:'P09-saved-projection-v1',procedure_integrity:'INVALID',stage,reason:error.message,detail:error.detail??null,native_execution:'UNRUN',model_calls:0},null,2));process.exitCode=2;}
