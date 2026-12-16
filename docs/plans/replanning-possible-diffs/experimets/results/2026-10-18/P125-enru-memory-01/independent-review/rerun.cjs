// One authorized isolated replication on new in-memory A/B/C; never load user checkpoints.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process'),os=require('os');
const review=__dirname,author=path.dirname(review),out=path.join(review,'rerun');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const save=(f,d)=>fs.writeFileSync(path.join(review,f),JSON.stringify(d,null,2)+'\n');
if(fs.existsSync(out))throw new Error('Refusing to reuse any experiment state');
const walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>{const p=path.join(d,e.name);return p===review?[]:e.isDirectory()?walk(p):[p];});
const before=walk(author).map(p=>({path:p,bytes:fs.statSync(p).size,sha256:hash(p)}));save('author-files-before.json',before);
const dll=path.join(author,'harness/bin/Release/net9.0/P125Harness.dll'),prov=read(path.join(author,'native-provenance.json'));
const protectedPaths=[...new Set([dll,prov.dll,prov.pdb,prov.loaded,...prov.checks.map(x=>x.source)].map(p=>path.resolve(p)))];
const protectedBefore=protectedPaths.map(p=>({path:p,sha256:hash(p)}));save('protected-files-before.json',protectedBefore);
const preflight={utc:new Date().toISOString(),reviewer:'/root/p86_independent_astra_review',requestedModel:'gpt-6-astra',requestedEffort:'ultra',runtimeModelAttestation:'NOT_AVAILABLE',
 isolation:'Harness reviewed: three new TranslationMachine(), no Import/LoadCheckpoint call; snapshots only under argument Out/states. Output directory must not exist. Gold/scorer copied only after native process exits successfully.',
 outputDirectory:out,harnessSha256:hash(dll),inputs:['train.json','eval-inputs.json'].map(p=>({path:p,sha256:hash(path.join(author,p))})),build:false};
save('rerun-preflight.json',preflight);fs.mkdirSync(out);
for(const f of ['train.json','eval-inputs.json'])fs.copyFileSync(path.join(author,f),path.join(out,f));
const receipts=[];
function invoke(command,args,label){
 const startedUtc=new Date().toISOString(),t=process.hrtime.bigint();
 const r=cp.spawnSync(command,args,{cwd:out,encoding:'utf8',timeout:60000,maxBuffer:4e6,windowsHide:true});
 const elapsedMs=Number(process.hrtime.bigint()-t)/1e6;
 fs.writeFileSync(path.join(review,label+'.stdout.log'),r.stdout||'');fs.writeFileSync(path.join(review,label+'.stderr.log'),r.stderr||'');
 receipts.push({command,args,cwd:out,startedUtc,endedUtc:new Date().toISOString(),elapsedMs,exitCode:r.status,signal:r.signal,error:r.error?.message||null,stdout:label+'.stdout.log',stderr:label+'.stderr.log'});
 save('command-receipts.json',receipts);return r.status===0;
}
const nativeOk=invoke('dotnet',[dll,out],'native');
let scorerOk=null;
if(nativeOk){for(const f of ['panel-gold.json','score.cjs'])fs.copyFileSync(path.join(author,f),path.join(out,f));scorerOk=invoke(process.execPath,[path.join(out,'score.cjs')],'scorer');}
const changed=xs=>xs.filter(x=>!fs.existsSync(x.path)||hash(x.path)!==x.sha256);
const receipt={...preflight,completedUtc:new Date().toISOString(),nativeOk,scorerOk,authorFilesChecked:before.length,changedAuthorFiles:changed(before),protectedFilesChecked:protectedBefore.length,changedProtectedFiles:changed(protectedBefore),
 environment:{os:os.type(),release:os.release(),node:process.version,nodeExecutable:process.execPath,architecture:process.arch,processors:os.cpus().length,timezone:Intl.DateTimeFormat().resolvedOptions().timeZone},
 scope:'One fresh-state native replication plus its post-output scorer; two memory batches/16 lessons if native completion succeeds; no neural update/build/network/user-checkpoint reuse. No retry after failure.'};
save('rerun-receipt.json',receipt);
console.log(JSON.stringify({nativeOk,scorerOk,commands:receipts.map(x=>({command:x.command,exitCode:x.exitCode,elapsedMs:x.elapsedMs})),authorFilesChecked:before.length,changedAuthorFiles:receipt.changedAuthorFiles.length,protectedFilesChecked:protectedBefore.length,changedProtectedFiles:receipt.changedProtectedFiles.length}));
if(!nativeOk||!scorerOk||receipt.changedAuthorFiles.length||receipt.changedProtectedFiles.length)throw new Error('Replication stopped; inspect receipts, do not repeat automatically');
