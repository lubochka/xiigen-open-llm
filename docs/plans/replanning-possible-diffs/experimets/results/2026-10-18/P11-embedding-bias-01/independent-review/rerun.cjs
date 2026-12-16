const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process'),os=require('os');
const review=__dirname,author=path.dirname(review),out=path.join(review,'rerun');
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const save=(f,v)=>fs.writeFileSync(path.join(review,f),JSON.stringify(v,null,2)+'\n');
if(fs.existsSync(out))throw new Error('Refusing to overwrite reviewer run');
const walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>{const p=path.join(d,e.name);return p===review?[]:e.isDirectory()?walk(p):[p];});
const before=walk(author).map(p=>({path:p,bytes:fs.statSync(p).size,sha256:hash(p)}));
save('author-files-before.json',before);
const dll=path.join(author,'harness/bin/Release/net9.0/P11Harness.dll'),prov=read(path.join(author,'native-provenance.json'));
const paths=[...new Set([dll,prov.dll,prov.pdb,prov.loaded,...prov.checks.map(x=>x.source)].map(p=>path.resolve(p)))];
const protectedBefore=paths.map(p=>({path:p,sha256:hash(p)}));save('protected-files-before.json',protectedBefore);
const preflight={reviewer:'/root/p86_independent_astra_review',requestedModel:'gpt-6-astra',requestedEffort:'ultra',runtimeModelAttestation:'NOT_AVAILABLE',
 command:'dotnet',args:[dll,out],cwd:'C:/Projects/llm_mvp_core',utc:new Date().toISOString(),harnessSha256:hash(dll),inputSha256:hash(path.join(author,'inputs.json')),
 scope:'One authorized rerun of existing isolated P11 DLL. No build, production change, training, inference, optimizer or git writes.'};
save('rerun-preflight.json',preflight);fs.mkdirSync(out);fs.copyFileSync(path.join(author,'inputs.json'),path.join(out,'inputs.json'));
const startedUtc=new Date().toISOString(),start=process.hrtime.bigint();
const r=cp.spawnSync('dotnet',[dll,out],{cwd:preflight.cwd,encoding:'utf8',timeout:30000,maxBuffer:2e6,windowsHide:true});
const elapsedMs=Number(process.hrtime.bigint()-start)/1e6;
fs.writeFileSync(path.join(review,'rerun.stdout.log'),r.stdout||'');fs.writeFileSync(path.join(review,'rerun.stderr.log'),r.stderr||'');
const changed=xs=>xs.filter(x=>!fs.existsSync(x.path)||hash(x.path)!==x.sha256);
const receipt={...preflight,startedUtc,endedUtc:new Date().toISOString(),elapsedMs,exitCode:r.status,signal:r.signal,error:r.error?.message||null,built:false,
 stdout:'rerun.stdout.log',stderr:'rerun.stderr.log',authorFilesChecked:before.length,changedAuthorFiles:changed(before),protectedFilesChecked:protectedBefore.length,changedProtectedFiles:changed(protectedBefore),
 environment:{os:os.type(),release:os.release(),architecture:process.arch,node:process.version,nodeExecutable:process.execPath,processors:os.cpus().length,timezone:Intl.DateTimeFormat().resolvedOptions().timeZone},nativeEnvironment:'rerun/environment.json'};
save('rerun-command-receipt.json',receipt);
console.log(JSON.stringify({exitCode:r.status,elapsedMs,authorFilesChecked:before.length,protectedFilesChecked:protectedBefore.length,changedAuthorFiles:receipt.changedAuthorFiles.length,changedProtectedFiles:receipt.changedProtectedFiles.length,built:false}));
if(r.status!==0||receipt.changedAuthorFiles.length||receipt.changedProtectedFiles.length)throw new Error('Rerun failed or protected content changed');
