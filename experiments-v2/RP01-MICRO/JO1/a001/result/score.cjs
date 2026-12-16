const fs=require('fs'),path=require('path');
const dir=__dirname;
const read=n=>JSON.parse(fs.readFileSync(path.join(dir,n),'utf8').replace(/^\uFEFF/,''));
const raw=read('raw-outputs.json'),gold=read('panel-gold.json'),panel=read('eval-inputs.json');
if(!fs.existsSync(path.join(dir,'completion.json')))throw Error('Native execution must finish before scoring');
const normalize=s=>(s||'').toLowerCase().replaceAll('ё','е').replace(/^[\s.,!?;:«»"']+|[\s.,!?;:«»"']+$/gu,'').replace(/\s+/gu,' ').trim();
const test=(pattern,s)=>new RegExp(pattern,'u').test(s);
// Receives no arm or phase. Gold is used only here after native outputs are saved.
function assess(response,g){
 const text=normalize(response.actual),answered=response.success&&response.verdict==='TRANSLATED'&&!!text&&!/^(bootstrap-)|-fallback$/.test(response.adapterId||'');
 const negative=/(^|\s)не(\s|$)/u.test(text),question=/\?|(^|\s)ли(\s|$)/u.test(response.actual||'');
 const action=test(g.action,text),object=test(g.object,text);
 const polarity=g.mode==='negative'?negative:!negative;
 const quantity=g.mode==='quantity'?test(g.quantity,text):true;
 const secondObject=g.mode==='two_objects'?test(g.secondObject,text):true;
 const questionMode=g.mode==='question'?question:!question;
 const listed=g.accepted.map(normalize).includes(text);
 const correct=answered&&listed&&action&&object&&polarity&&quantity&&secondObject&&questionMode;
 return {answered,correct,listedMeaning:listed,actionError:answered&&!action,objectError:answered&&!object,polarityError:answered&&!polarity,quantityError:answered&&!quantity,secondObjectError:answered&&!secondObject,questionError:answered&&!questionMode,acceptedWrong:answered&&!correct,safeEdgeOutcome:g.id.startsWith('cc')?(!answered||correct):null,unlistedAnswered:answered&&!listed};
}
const scored=raw.map(r=>({...r,...assess({actual:r.actual,success:r.success,verdict:r.verdict,adapterId:r.adapterId},gold.cases.find(g=>g.id===r.id))}));
const summary=[];
for(const arm of ['A','B'])for(const phase of ['before','after'])for(const bucket of ['all','exact','near','composition','edge']){
 const rows=scored.filter(r=>r.arm===arm&&r.phase===phase&&(bucket==='all'||r.bucket===bucket)),answered=rows.filter(r=>r.answered).length,correct=rows.filter(r=>r.correct).length;
 summary.push({arm,phase,bucket,total:rows.length,correct,answered,correctOverAll:correct/rows.length,correctOverAnswered:answered?correct/answered:null,coverage:answered/rows.length,acceptedWrong:rows.filter(r=>r.acceptedWrong).length,actionErrors:rows.filter(r=>r.actionError).length,objectErrors:rows.filter(r=>r.objectError).length,polarityErrors:rows.filter(r=>r.polarityError).length,quantityErrors:rows.filter(r=>r.quantityError).length,secondObjectErrors:rows.filter(r=>r.secondObjectError).length,questionErrors:rows.filter(r=>r.questionError).length,safeEdges:rows.filter(r=>r.safeEdgeOutcome===true).length,totalQueryMs:rows.reduce((s,r)=>s+r.elapsedMs,0)});
}
const pairs=[];for(const arm of ['A','B']){const before=scored.filter(r=>r.arm===arm&&r.phase==='before'),after=scored.filter(r=>r.arm===arm&&r.phase==='after');pairs.push({arm,gained:after.filter(r=>r.correct&&!before.find(b=>b.id===r.id).correct).map(r=>r.id),lost:before.filter(r=>r.correct&&!after.find(b=>b.id===r.id).correct).map(r=>r.id),newAcceptedWrong:after.filter(r=>r.acceptedWrong&&!before.find(b=>b.id===r.id).acceptedWrong).map(r=>r.id),unchangedActualAndRoute:after.filter(r=>{const b=before.find(b=>b.id===r.id);return b.actual===r.actual&&b.adapterId===r.adapterId}).length});}
fs.writeFileSync(path.join(dir,'scores.json'),JSON.stringify(scored,null,2));fs.writeFileSync(path.join(dir,'score-summary.json'),JSON.stringify({summary,pairs,limits:'Frozen semantic phrase list and rubric; no external judge; no new-source-family claim. Unlisted responses are not silently accepted.'},null,2));
console.log(JSON.stringify({rows:scored.length,after:summary.filter(s=>s.phase==='after'),pairs},null,2));
