const fs=require('fs'),path=require('path'),crypto=require('crypto');
const review=__dirname,author=path.dirname(review),rerun=path.join(review,'rerun');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const digest=x=>crypto.createHash('sha256').update(JSON.stringify(x)).digest('hex');
const load=(base,f)=>read(path.join(base,f)),json=f=>load(author,f),errors=[];
const ck=(v,m)=>{if(!v)errors.push(m);},eq=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const gold=json('panel-gold.json'),panel=json('eval-inputs.json'),train=json('train.json'),judgments=load(review,'semantic-judgments.json');
const norm=s=>(s||'').toLocaleLowerCase('ru').replaceAll('ё','е').replace(/^[\s.,!?;:«»"']+|[\s.,!?;:«»"']+$/gu,'').replace(/\s+/gu,' ').trim();
const swap=s=>s.replaceAll('проверь','__swap__').replaceAll('удали','проверь').replaceAll('__swap__','удали');
const inspectOutputs=(base)=>{
 const raw=load(base,'raw-outputs.json'),scored=load(base,'scores.json'),own=[];
 ck(raw.length===144,'144 outputs '+base);ck(new Set(raw.map(r=>[r.arm,r.phase,r.id].join('/'))).size===144,'Unique output grid '+base);
 for(const r of raw){
  const p=panel.cases.find(x=>x.id===r.id),g=gold.cases.find(x=>x.id===r.id),s=scored.find(x=>x.arm===r.arm&&x.phase===r.phase&&x.id===r.id),text=norm(r.actual);
  ck(p&&r.source===p.source&&r.bucket===p.bucket,'Panel identity '+r.id);ck(r.selectedFlow==='translation-routing-flow','Ordinary flow '+r.id);
  ck(crypto.createHash('sha256').update(r.source).digest('hex')===r.inputSha256,'Input hash '+r.id);
  const answered=r.success===true&&r.verdict==='TRANSLATED'&&text.length>0&&!String(r.adapterId).startsWith('bootstrap-')&&!String(r.adapterId).endsWith('-fallback');
  const action=new RegExp(g.action,'u').test(text),object=new RegExp(g.object,'u').test(text),negative=/(^|\s)не(\s|$)/u.test(text),question=/\?|(^|\s)ли(\s|$)/u.test(r.actual||'');
  const strict=answered&&g.accepted.some(x=>norm(x)===text)&&action&&object&&(g.mode==='negative'?negative:!negative)&&(g.mode==='question'?question:!question)&&(g.mode!=='quantity'||new RegExp(g.quantity,'u').test(text))&&(g.mode!=='two_objects'||new RegExp(g.secondObject,'u').test(text));
  ck(s.answered===answered&&s.correct===strict&&s.acceptedWrong===(answered&&!strict),'Author score '+r.arm+'/'+r.phase+'/'+r.id);
  let semantic,reason;
  if(r.phase==='before'||r.arm==='A'){
   ck(r.actual==='[EN_RU:BOOTSTRAP] '+r.source&&!answered&&r.verdict==='TRANSLATION_LOW_CONFIDENCE','Baseline abstention '+r.id);semantic='abstention';reason='English source retained behind bootstrap marker; no accepted Russian answer.';
  }else if(judgments.edges[r.id]){
   const e=judgments.edges[r.id];ck(r.source===e.source&&r.actual===e[r.arm+'_actual'],'Reviewed edge output '+r.arm+'/'+r.id);semantic=e[r.arm+'_status'];reason=e.reason;
  }else{
   const corrupted=r.arm==='C'&&judgments.C_swapped_action_ids.includes(r.id),expected=judgments.correct_meanings[r.id];
   ck(!!expected&&r.actual===(corrupted?swap(expected):expected)&&answered,'Reviewed command output '+r.arm+'/'+r.id);
   semantic=corrupted?'definite_meaning_error':'correct';reason=corrupted?'Learned swapped action changes validate/delete while keeping object.':'Command action and object match source meaning; Russian imperative and article omission are appropriate.';
  }
  own.push({arm:r.arm,phase:r.phase,id:r.id,bucket:r.bucket,source:r.source,actual:r.actual,adapter:r.adapterId,answered,strictCorrect:strict,actionError:answered&&!action,semantic,reason});
 }
 const summaries=[];for(const arm of ['A','B','C'])for(const phase of ['before','after'])for(const bucket of ['all','exact','near','composition','edge']){
  const a=own.filter(r=>r.arm===arm&&r.phase===phase&&(bucket==='all'||r.bucket===bucket));const count=f=>a.filter(f).length,correct=count(r=>r.strictCorrect),answered=count(r=>r.answered);
  summaries.push({arm,phase,bucket,total:a.length,strictCorrect:correct,answered,correctOverAll:correct/a.length,correctOverAnswered:answered?correct/answered:null,coverage:answered/a.length,strictAcceptedNoncorrect:count(r=>r.answered&&!r.strictCorrect),semanticCorrect:count(r=>r.semantic==='correct'),definiteMeaningErrors:count(r=>r.semantic==='definite_meaning_error'),ambiguousCoordination:count(r=>r.semantic==='ambiguous_coordination'),abstentions:count(r=>r.semantic==='abstention'),actionErrors:count(r=>r.actionError),routes:Object.fromEntries([...new Set(a.map(r=>r.adapter))].map(id=>[id,a.filter(r=>r.adapter===id).length]))});
 }
 const expectedAfter={A:[0,0],B:[19,22],C:[13,22]};for(const [arm,[c,a]]of Object.entries(expectedAfter)){const s=summaries.find(x=>x.arm===arm&&x.phase==='after'&&x.bucket==='all');ck(s.strictCorrect===c&&s.answered===a,'Expected aggregate '+arm);}
 return {rows:own,summaries};
};
const own=inspectOutputs(author),replica=inspectOutputs(rerun);
ck(eq(own.rows,replica.rows),'Independent semantic records differ on replication');
const raw=json('raw-outputs.json'),rawR=load(rerun,'raw-outputs.json');
const stripTiming=rows=>rows.map(({elapsedMs,...r})=>r);
ck(eq(stripTiming(raw),stripTiming(rawR)),'Native outputs differ beyond per-query elapsedMs');
const b=json('training-batch-B.json'),c=json('training-batch-C.json');
ck(b.examples.length===8&&c.examples.length===8,'Lesson batch counts');
const changeAudit=[];for(let i=0;i<8;i++){
 const be=b.examples[i],ce=c.examples[i],lesson=train.lessons[i],bc=JSON.parse(be.chosenOutputJson),cc=JSON.parse(ce.chosenOutputJson);
 const metadata=e=>{const {chosenOutputJson,...v}=e;return v;};
 ck(eq(metadata(be),metadata(ce)),'C changed non-target example data '+i);
 const expected={...bc,Text:swap(bc.Text),PhraseMappings:bc.PhraseMappings.map(m=>({...m,TargetPhrase:swap(m.TargetPhrase)}))};ck(eq(expected,cc),'C target restriction '+i);
 ck(be.unitId==='executor-en_ru'&&be.heldOut===false&&be.sourceId==='simulation'&&be.exampleId===lesson.id,'Training owner/provenance '+i);
 ck(JSON.parse(be.inputJson).SourceText===lesson.source&&bc.Text===lesson.chosen,'Actual training source/target '+i);
 changeAudit.push({exampleId:be.exampleId,onlyTargetActionSwap:true,chosenB:bc.Text,chosenC:cc.Text});
}
for(const base of [author,rerun]){
 const tr=load(base,'training-receipts.json');ck(tr.length===2,'Exactly two training calls');
 for(const t of tr)ck(t.examples===8&&t.owner==='executor-en_ru'&&t.result.isSuccess&&t.result.value.rowsTrained===8&&eq(t.result.value.promotedUnitIds,['executor-en_ru']),'Training result '+t.arm);
 ck(load(base,'completion.json').ordinaryOutputs===144&&load(base,'completion.json').trainingCalls===2&&load(base,'completion.json').neuralUpdates===0,'Completion counts');
}
function states(base){
 const receipts=load(base,'state-receipts.json'),snapshots={},checks=[];ck(receipts.length===11,'Eleven state snapshots');
 for(const r of receipts){
  const p=path.join(base,r.checkpointPath),s=read(p),e=s.executors.find(x=>x.direction==='EN_RU');snapshots[r.label]=s;
  ck(hash(p)===r.checkpointSha256&&fs.statSync(p).size===r.checkpointBytes,'Checkpoint bytes/hash '+r.label);
  const counts={exactCount:e.exact_source_map.length,phraseCount:e.phrase_map.length,wordCount:e.word_map.length,surfaceWordCount:e.surface_word_map.length,knnTriples:s.knn_store.entries.length,structuredIdentities:s.structured_training_identities?.length||0,trainingBatches:s.training_history.length};
  for(const [k,v]of Object.entries(counts))ck(v===r[k],'State count '+r.label+'/'+k);ck(s.version===r.version&&s.has_structured_training===r.hasStructuredTraining,'State metadata '+r.label);
  const frozen={tokenizer:s.semantic_tokenizer,verifier:s.quality_verifier,otherExecutors:s.executors.filter(x=>x.direction!=='EN_RU')};const memory={executor:e,knn:s.knn_store};
  checks.push({label:r.label,...counts,version:s.version,ready:s.has_structured_training,checkpointSha256:hash(p),checkpointBytes:fs.statSync(p).size,independentFrozenDigest:digest(frozen),independentMemoryDigest:digest(memory)});
 }
 ck(new Set(checks.map(x=>x.independentFrozenDigest)).size===1,'Non-executor private checkpoint state changed');
 const canonical=s=>{const {exported_at_utc,...rest}=s;return rest;};
 ck(eq(canonical(snapshots.A_initial),canonical(snapshots.B_initial))&&eq(canonical(snapshots.A_initial),canonical(snapshots.C_initial)),'Initial equivalence excluding only timestamp');
 ck(eq(canonical(snapshots.A_initial),canonical(snapshots.A_before))&&eq(canonical(snapshots.A_initial),canonical(snapshots.A_after)),'A changed');
 for(const arm of ['B','C']){
  ck(eq(canonical(snapshots[arm+'_initial']),canonical(snapshots[arm+'_before'])),'Before evaluation state mutation '+arm);
  ck(eq(canonical(snapshots[arm+'_trained']),canonical(snapshots[arm+'_after'])),'After evaluation state mutation '+arm);
  const st=checks.find(x=>x.label===arm+'_trained');ck(st.exactCount===8&&st.phraseCount===16&&st.knnTriples===24&&st.structuredIdentities===8&&st.trainingBatches===1&&st.ready&&st.version==='0.1.1','Actual memory/readiness bundle '+arm);
 }
 return checks;
}
const stateAuthor=states(author),stateRerun=states(rerun);
for(const s of stateAuthor){const r=stateRerun.find(x=>x.label===s.label);ck(s.independentFrozenDigest===r.independentFrozenDigest&&s.independentMemoryDigest===r.independentMemoryDigest,'Replicated memory/frozen state '+s.label);}
const frozen=json('frozen-before-run.json').files.map(x=>({...x,matches:hash(path.join(author,x.path))===x.sha256}));frozen.forEach(x=>ck(x.matches,'Frozen '+x.path));
const manifest=json('artifact-manifest.json').files.map(x=>({...x,matches:hash(path.join(author,x.path))===x.sha256&&fs.statSync(path.join(author,x.path)).size===x.bytes}));manifest.forEach(x=>ck(x.matches,'Manifest '+x.path));
const provenance=json('native-provenance.json');ck(eq(provenance,load(rerun,'native-provenance.json')),'Source guard replay differs');for(const x of provenance.checks)ck(hash(x.source)===x.sourceSha256&&x.sourceMatches,'Native source hash '+x.source);
const attempts=json('attempt-01-provenance-guard/failure.json');ck(attempts.ordinaryOutputsSaved===0&&attempts.trainingCallsSaved===0,'Failed attempt had runtime work');
const group=json('process-group-memory.json'),valid=group.samples.filter(x=>x.processes.length);for(const s of valid)ck(s.workingSetSumBytes===s.processes.reduce((v,p)=>v+p.workingSetBytes,0),'Group sample arithmetic');
const groupMax=Math.max(...valid.map(x=>x.workingSetSumBytes));ck(groupMax===59760640,'Observed group maximum');
const result={reviewer:'/root/p86_independent_astra_review',utc:new Date().toISOString(),errors,author:own,rerun:replica,replication:{outputsIdenticalExcludingOnlyElapsedMs:eq(stripTiming(raw),stripTiming(rawR)),independentSemanticRecordsEqual:eq(own.rows,replica.rows)},changeAudit,stateAuthor,stateRerun,frozenChecks:frozen,manifestChecks:manifest,nativeSourceCount:provenance.checks.length,
 scopeCorrection:'B cc03 remains a frozen-rubric nonpass, but classify as ambiguous coordination, not proven critical semantic reversal; two definite B accepted meaning errors remain.',
 memoryScope:'Frozen digest covers private tokenizer/verifier/other-executor checkpoint content. Shared KNN is intentionally changed; behavior of other directions was not tested.',
 resources:{authorCost:json('cost.json'),rerunCost:load(rerun,'cost.json'),authorTraining:json('training-receipts.json'),rerunTraining:load(rerun,'training-receipts.json'),sampledGroupMaximumBytes:groupMax,fullGroupPeakMeasured:false,reviewerDescendantSampling:false}};
fs.writeFileSync(path.join(review,'independent-validation.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({errors,rows:own.rows.length,replication:result.replication,after:own.summaries.filter(x=>x.phase==='after'&&x.bucket==='all'),states:stateAuthor.map(({label,exactCount,phraseCount,knnTriples,version,ready})=>({label,exactCount,phraseCount,knnTriples,version,ready})),frozenCount:frozen.length,manifestCount:manifest.length,nativeSourceCount:provenance.checks.length,sampledGroupMaximumBytes:groupMax},null,2));
if(errors.length)process.exitCode=1;
