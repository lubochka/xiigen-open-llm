const fs=require('fs'),path=require('path'),vm=require('vm'),root=__dirname;
const read=n=>JSON.parse(fs.readFileSync(path.join(root,n),'utf8').replace(/^\uFEFF/,''));
const source=fs.readFileSync(path.join(root,'inputs/score.cjs'),'utf8');
const context={};vm.createContext(context);vm.runInContext(source.slice(source.indexOf('const normalize='),source.indexOf('const scored='))+'\nthis.assessFrozen=assess;',context);
const gold=read('inputs/panel-gold.json');
for(const arm of ['before','after']){
 if(!fs.existsSync(path.join(root,arm,'completion.json')))continue;
 const rows=read(arm+'/raw-outputs.json').map(r=>({...r,...context.assessFrozen(r,gold.cases.find(g=>g.id===r.id))}));
 const summary=['all','exact','near','composition','edge'].map(bucket=>{const s=rows.filter(r=>bucket==='all'||r.bucket===bucket),n=s.filter(r=>r.answered).length,c=s.filter(r=>r.correct).length;return{bucket,total:s.length,correct:c,answered:n,correctOverAll:c/s.length,correctOverAnswered:n?c/n:null,coverage:n/s.length,acceptedWrong:s.filter(r=>r.acceptedWrong).length,totalQueryMs:s.reduce((t,r)=>t+r.elapsedMs,0)};});
 fs.writeFileSync(path.join(root,arm,'scores.json'),JSON.stringify(rows,null,2));fs.writeFileSync(path.join(root,arm,'score-summary.json'),JSON.stringify(summary,null,2));console.log(arm,JSON.stringify(summary));
}
if(fs.existsSync(path.join(root,'after/scores.json'))){const before=read('before/scores.json'),after=read('after/scores.json');const delta={gained:after.filter(a=>a.correct&&!before.find(b=>b.id===a.id).correct).map(a=>a.id),lost:before.filter(b=>b.correct&&!after.find(a=>b.id===a.id).correct).map(b=>b.id),legacyExamplesIdentical:JSON.stringify(read('before/legacy-examples.json'))===JSON.stringify(read('after/legacy-examples.json')),rows:after.map(a=>{const b=before.find(b=>b.id===a.id);return{id:a.id,bucket:a.bucket,source:a.source,before:b.actual,beforeCorrect:b.correct,beforeAdapter:b.adapterId,after:a.actual,afterCorrect:a.correct,afterAdapter:a.adapterId};})};fs.writeFileSync(path.join(root,'comparison.json'),JSON.stringify(delta,null,2));console.log(JSON.stringify({gained:delta.gained,lost:delta.lost,legacyExamplesIdentical:delta.legacyExamplesIdentical}));}
