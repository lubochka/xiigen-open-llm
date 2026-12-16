// Q011: saved numerical projection only. No model/library calls.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { performance } from 'node:perf_hooks';
const started=performance.now();
const [inputRoot, derivativeFile]=process.argv.slice(2);
const f=Math.fround;
let stage='INPUT', checked=0;
const used=[];
function fail(reason,detail){throw Object.assign(new Error(reason),{reason,detail,stage});}
function need(ok,reason,detail){if(!ok)fail(reason,detail);}
function finite(x,label){need(typeof x==='number'&&Number.isFinite(x),'NONFINITE_OR_MISSING',label);return x;}
function near(a,b,label,tol=1e-12){finite(a,label);finite(b,label);need(Math.abs(a-b)<=tol*Math.max(1,Math.abs(a),Math.abs(b)),'VALUE_BINDING_MISMATCH',{label,a,b});}
function read(file){const bytes=fs.readFileSync(file);used.push({path:path.resolve(file),bytes:bytes.length,sha256:crypto.createHash('sha256').update(bytes).digest('hex')});return JSON.parse(bytes);}
function exactSet(rows,wanted,key,label){need(Array.isArray(rows),'ARRAY_MISSING',label);const ids=rows.map(key);need(ids.length===wanted.length&&new Set(ids).size===ids.length&&wanted.every(x=>ids.includes(x)),'REQUIRED_SET_MISMATCH',{label,wanted,actual:ids});}
const rowKey=r=>r.coordinate+'|'+r.epsilon;
const coordinates=['q_proj','v_proj'], epsilons=[.001,.003,.01];
const wanted=coordinates.flatMap(c=>epsilons.map(e=>c+'|'+e));
const fixedPanel=[['T1',9,4,'обучение и удержание'],['T2',4,9,'обучение и удержание'],['E1',8,3,'экзамен'],['E2',3,8,'экзамен']];
try{
  need(process.argv.length===4&&inputRoot&&derivativeFile,'ARGUMENTS','node checker.mjs input_root derivative_file');
  const d=read(derivativeFile),m=read(path.join(inputRoot,'metrics.json'));
  const before=read(path.join(inputRoot,'before.json')),after=read(path.join(inputRoot,'after.json'));
  const oracle=read(path.join(inputRoot,'gold-oracle.json')),arms=read(path.join(inputRoot,'arms.json'));
  stage='REQUIRED_SET';
  exactSet(d.rows,wanted,rowKey,'flat comparisons');
  exactSet(d.coordinates,coordinates,r=>r.coordinate,'coordinate witnesses');
  exactSet(m.arms.arm_a_analytic,coordinates,r=>r.coordinate,'metrics analytic witnesses');
  exactSet(m.arms.arm_b_finite_difference,coordinates.flatMap(c=>epsilons.flatMap(e=>[-1,1].map(s=>c+'|'+e+'|'+s))),r=>rowKey(r)+'|'+r.sign,'12 FD evaluations');
  for(const c of d.coordinates)exactSet(c.per_epsilon,epsilons,r=>r.epsilon,c.coordinate+' epsilon witnesses');
  need(d.tolerances.max_absolute===1e-4&&d.tolerances.max_relative===1e-2&&d.tolerances.near_zero_threshold===1e-6,'TOLERANCE_CHANGED');
  const fd=m.arms.arm_b_finite_difference;
  for(const r of fd){for(const k of ['epsilon','sign','base_value','chosen_log_probability','rejected_log_probability','margin','loss','objective_derivative'])finite(r[k],rowKey(r)+':'+k);}
  const results=[];
  for(const r of d.rows){
    const key=rowKey(r);need(r.binding_key==='lora.block_0000.'+r.coordinate+'.lora_b'&&r.index===0,'COORDINATE_BINDING',key);
    for(const k of ['analytic_derivative','finite_difference','absolute_error','relative_error'])finite(r[k],key+':'+k);
    const plus=fd.find(x=>rowKey(x)===key&&x.sign===1),minus=fd.find(x=>rowKey(x)===key&&x.sign===-1);
    // Historical C#: float subtraction, then division by a double denominator.
    const recomputedFd=f(f(plus.loss)-f(minus.loss))/(2*r.epsilon);
    const error=Math.abs(r.analytic_derivative-recomputedFd),rel=error/Math.max(Math.abs(r.analytic_derivative),Math.abs(recomputedFd));
    const nearZero=Math.abs(recomputedFd)<1e-6;
    stage='DERIVATIVE';
    need(nearZero?error<=1e-4:(error<=1e-4||rel<=1e-2),'ANALYTIC_FD_DISAGREEMENT',{key,analytic:r.analytic_derivative,finite_difference:recomputedFd,absolute_error:error,relative_error:rel});
    if(!nearZero)need(Math.sign(r.analytic_derivative)===Math.sign(recomputedFd),'DERIVATIVE_SIGN_MISMATCH',key);
    stage='NUMERIC_BINDING';
    near(r.finite_difference,recomputedFd,key+':FD');near(r.absolute_error,error,key+':absolute');near(r.relative_error,rel,key+':relative');need(r.near_zero_finite_difference===nearZero,'NEAR_ZERO_FLAG',key);
    const c=d.coordinates.find(x=>x.coordinate===r.coordinate),a=m.arms.arm_a_analytic.find(x=>x.coordinate===r.coordinate),pe=c.per_epsilon.find(x=>x.epsilon===r.epsilon);
    need(c.binding_key===r.binding_key&&c.index===0,'MOMENT_BINDING_KEY',key);
    const settings=m.learning.optimizer_settings,signal=f(d.derivative_scaling.scaled_weight);
    need(m.learning.optimizer_step_before===0&&m.learning.optimizer_step_after===1&&m.learning.updates_applied===1&&settings.beta1===.9&&settings.beta2===.95&&d.derivative_scaling.vector_weight===1,'FRESH_OPTIMIZER_CONTRACT');
    near(signal,f(1+f(5/60)),key+':signal');
    const applied=f(f(c.first_moment_after_step)/f(1-f(settings.beta1))),analytic=applied/signal;
    const magnitude=Math.sqrt(f(f(c.second_moment_after_step)/f(1-f(settings.beta2))))/signal;
    near(r.analytic_derivative,analytic,key+':first moment');near(c.analytic_derivative,analytic,key+':coordinate analytic');near(c.analytic_derivative_as_applied_by_optimizer,applied,key+':applied');near(c.magnitude_recovered_from_second_moment,magnitude,key+':second moment');
    near(c.magnitude_recovery_absolute_difference,Math.abs(Math.abs(analytic)-magnitude),key+':moment consistency');
    for(const k of ['analytic_derivative','finite_difference','absolute_error','relative_error'])near(pe[k],r[k],key+':nested '+k);
    near(f(pe.loss_plus),f(plus.loss),key+':loss+');near(f(pe.loss_minus),f(minus.loss),key+':loss-');
    near(pe.margin_symmetry_should_be_near_zero,f(f(plus.margin)+f(minus.margin))/2,key+':symmetry');
    for(const k of ['start_value','value_after_step','first_moment_after_step','second_moment_after_step','analytic_derivative'])near(c[k],a[k],key+':metrics '+k);
    near(f(plus.base_value),f(c.start_value),key+':S0+');near(f(minus.base_value),f(c.start_value),key+':S0-');
    results.push({coordinate:r.coordinate,epsilon:r.epsilon,analytic,finite_difference:recomputedFd,absolute_error:error,relative_error:rel});checked++;
  }
  stage='PANEL';
  for(const [label,rows] of [['before',before.rows],['after',after.rows],['gold',oracle.rows],['arms',arms.panel]]){
    exactSet(rows,fixedPanel.map(x=>x[0]),r=>r.id,label);
    for(const [id,left,right,kind] of fixedPanel){const r=rows.find(x=>x.id===id),prompt='C# result sign: '+left+'-'+right+' =',gold=left>right?'+':'-';need(r.prompt===prompt&&r.gold===gold&&r.kind===kind,'FIXED_PANEL_BINDING',{label,id});
      if(label==='before'||label==='after'){
        need(JSON.stringify(r.prompt_token_ids)===JSON.stringify([...Buffer.from(prompt,'utf8')]),'PROMPT_BYTES',{label,id});
        need(Number.isInteger(r.greedy_token_id)&&r.greedy_token_id>=0&&r.greedy_token_id<256,'SELECTED_ID',{label,id});
        need(new TextDecoder().decode(Uint8Array.of(r.greedy_token_id))===r.greedy_text,'SELECTED_TEXT',{label,id});
        need(r.greedy_correct===(r.greedy_text===gold)&&r.generated_token_count===1&&r.forward_calls===1&&r.stop_reason==='LENGTH_LIMIT','READOUT_VERDICT',{label,id});
        for(const k of ['log_probability_plus','log_probability_minus','log_probability_gold','log_probability_other']){finite(r[k],label+id+k);need(r[k]<=0,'LOGP_POSITIVE');}
        near(r.log_probability_gold,r[gold==='+'?'log_probability_plus':'log_probability_minus'],label+id+':gold');near(r.log_probability_other,r[gold==='+'?'log_probability_minus':'log_probability_plus'],label+id+':other');need(r.gold_preferred===(r.log_probability_gold>r.log_probability_other),'GOLD_PREFERENCE');
      }
    }
  }
  const panels=fixedPanel.map(([id])=>{const b=before.rows.find(x=>x.id===id),a=after.rows.find(x=>x.id===id),p=arms.panel.find(x=>x.id===id);need(p.answer_before===b.greedy_text&&p.answer_after===a.greedy_text&&p.correct_before===b.greedy_correct&&p.correct_after===a.greedy_correct,'PANEL_DUPLICATE_BINDING',id);near(p.gold_preference_before,b.log_probability_gold-b.log_probability_other,id+':margin before');near(p.gold_preference_after,a.log_probability_gold-a.log_probability_other,id+':margin after');return{id,gold:b.gold,before:b.greedy_text,after:a.greedy_text,nll_before:-b.log_probability_gold,nll_after:-a.log_probability_gold,sign_margin_before:b.log_probability_gold-b.log_probability_other,sign_margin_after:a.log_probability_gold-a.log_probability_other,gained:!b.greedy_correct&&a.greedy_correct,lost:b.greedy_correct&&!a.greedy_correct};});
  const maximum=Math.max(...results.map(x=>x.absolute_error));
  console.log(JSON.stringify({status:'VALID_SAVED_PROJECTION',stage:'COMPLETE',checked_derivative_comparisons:checked,fd_evaluations:fd.length,panel_rows:8,max_absolute_error:maximum,absolute_tolerance_margin:1e-4/maximum,results,panels,model_calls:0,native_calls:0,input_bindings:used,elapsed_ms:performance.now()-started}));
}catch(e){console.log(JSON.stringify({status:'REJECTED',stage:e.stage??stage,reason:e.reason??e.name,detail:e.detail??e.message,checked_derivative_comparisons:checked,model_calls:0,native_calls:0,input_bindings:used,elapsed_ms:performance.now()-started}));process.exitCode=2;}
