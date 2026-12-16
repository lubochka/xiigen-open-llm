const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process'),os=require('os');
const V=__dirname,R=path.dirname(V),P=path.join(path.dirname(R),'P125-enru-memory-01'),O=path.join(V,'rerun');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const write=(n,x)=>fs.writeFileSync(path.join(V,n),JSON.stringify(x,null,2));
function files(root){return fs.readdirSync(root,{withFileTypes:true}).flatMap(d=>{const p=path.join(root,d.name);return p===V?[]:d.isDirectory()?files(p):[{path:p,bytes:fs.statSync(p).size,sha256:sha(p)}];});}
if(fs.existsSync(O))throw Error('Fresh output required; never retry an existing cold run');
if(path.dirname(path.resolve(O))!==path.resolve(V))throw Error('Output escaped reviewer directory');
const provenance=read(path.join(R,'native-provenance.json'));
const snapshots={p125:files(P),p25:files(R),native:[...new Set([...provenance.checks.map(c=>c.source),provenance.dll,provenance.pdb])].map(p=>({path:p,bytes:fs.statSync(p).size,sha256:sha(p)}))};
write('immutable-files-before.json',snapshots);
const source=path.join(P,'states','B_trained.json');
if(sha(source)!=='125c15ddb400dc00cfddb2367e1ea811917a87fb641c4e58ade22da2bea2e56c'||sha(source)!==sha(path.join(R,'input-checkpoint.json')))throw Error('Source identity mismatch');
const pre={utc:new Date().toISOString(),reviewer:'/root/p86_independent_astra_review',requestedModel:'gpt-6-astra',requestedEffort:'ultra',runtimeModelAttestation:'NOT_AVAILABLE',parentPid:process.pid,output:O,build:false,training:false,isolation:'Fresh directory; native reads input checkpoint/eval only; original harness reviewed; no Train calls, all writes inside Out; gold and retained data supplied only after native completion.',environment:{node:process.version,nodeExecutable:process.execPath,os:os.type(),release:os.release(),architecture:os.arch(),timezone:Intl.DateTimeFormat().resolvedOptions().timeZone}};
write('rerun-preflight.json',pre);fs.mkdirSync(O);for(const f of ['input-checkpoint.json','eval-inputs.json'])fs.copyFileSync(path.join(R,f),path.join(O,f));
const commands=[];
function run(command,args,name){const started=new Date().toISOString(),t=process.hrtime.bigint();const x=cp.spawnSync(command,args,{cwd:O,encoding:'utf8',windowsHide:true,timeout:60000,maxBuffer:4*1024*1024});const rec={command,args,cwd:O,parentPid:process.pid,childPid:x.pid,startedUtc:started,endedUtc:new Date().toISOString(),elapsedMs:Number(process.hrtime.bigint()-t)/1e6,exitCode:x.status,signal:x.signal,error:x.error?String(x.error):null,stdout:name+'.stdout.log',stderr:name+'.stderr.log'};fs.writeFileSync(path.join(V,rec.stdout),x.stdout||'');fs.writeFileSync(path.join(V,rec.stderr),x.stderr||'');commands.push(rec);write('command-receipts.json',commands);return x.status===0&&!x.error;}
let nativeOk=false,comparatorOk=false;
try{
 nativeOk=run('dotnet',[path.join(R,'harness','bin','Release','net9.0','P25Harness.dll'),O],'native');
 if(nativeOk){for(const f of ['compare.cjs','retained-p125-raw.json','retained-p125-state-receipts.json','panel-gold.json','p125-score-original.cjs'])fs.copyFileSync(path.join(R,f),path.join(O,f));comparatorOk=run(process.execPath,[path.join(O,'compare.cjs')],'comparator');}
}finally{
 const changed=Object.fromEntries(Object.entries(snapshots).map(([k,a])=>[k,a.filter(f=>!fs.existsSync(f.path)||sha(f.path)!==f.sha256)]));
 const receipt={...pre,completedUtc:new Date().toISOString(),nativeOk,comparatorOk,counts:Object.fromEntries(Object.entries(snapshots).map(([k,a])=>[k,a.length])),changed,sourceSha256:sha(source),harnessSha256:sha(path.join(R,'harness','bin','Release','net9.0','P25Harness.dll')),newTrainingCalls:0,newLessons:0,descendantSampling:false};write('rerun-receipt.json',receipt);
 console.log(JSON.stringify({nativeOk,comparatorOk,counts:receipt.counts,changed:Object.fromEntries(Object.entries(changed).map(([k,a])=>[k,a.length])),commands:commands.map(c=>({command:c.command,exitCode:c.exitCode,pid:c.childPid,elapsedMs:c.elapsedMs}))}));
}
if(!nativeOk||!comparatorOk)process.exitCode=2;
