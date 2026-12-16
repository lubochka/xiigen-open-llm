// Independent reviewer: one invocation of the author's already-built harness.
const fs = require('fs'), path = require('path'), crypto = require('crypto'), cp = require('child_process'), os = require('os');
const review = __dirname, author = path.dirname(review), out = path.join(review, 'rerun');
const read = p => JSON.parse(fs.readFileSync(p, 'utf8').replace(/^\uFEFF/, ''));
const hash = p => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const save = (name, data) => fs.writeFileSync(path.join(review, name), JSON.stringify(data, null, 2) + '\n');
if (fs.existsSync(out)) throw new Error('Refusing to overwrite existing reviewer output: ' + out);
const walk = d => fs.readdirSync(d, {withFileTypes:true}).flatMap(e => {
  const p = path.join(d,e.name);
  if (p === review) return [];
  return e.isDirectory() ? walk(p) : [p];
});
const before = walk(author).map(p => ({path:p, bytes:fs.statSync(p).size, sha256:hash(p)}));
save('author-files-before.json', before);
const dll = path.join(author, 'harness/bin/Release/net9.0/P86Harness.dll');
const provenance = read(path.join(author,'native-provenance.json'));
const protectedPaths = [...new Set([dll, ...provenance.checks.flatMap(c => [c.source,c.pdb,c.dll,c.loadedPath])].map(p=>path.resolve(p)))];
const protectedBefore = protectedPaths.map(p=>({path:p,sha256:hash(p)}));
save('protected-files-before.json', protectedBefore);
const preflight = {
  reviewer:'/root/p86_independent_astra_review', utc:new Date().toISOString(),
  requestedModel:'gpt-6-astra', requestedReasoning:'ultra', runtimeModelAttestation:'NOT_AVAILABLE',
  command:'dotnet', args:[dll,out], workingDirectory:'C:/Projects/llm_mvp_core',
  harnessSha256:hash(dll), inputSha256:hash(path.join(author,'inputs.json')),
  scope:'One rerun of already-built harness; output only under independent-review/rerun. No build, training, inference, optimizer or git writes.'
};
save('rerun-preflight.json',preflight);
fs.mkdirSync(out);
fs.copyFileSync(path.join(author,'inputs.json'),path.join(out,'inputs.json'));
const startedUtc = new Date().toISOString(), start = process.hrtime.bigint();
const r=cp.spawnSync('dotnet',[dll,out],{cwd:preflight.workingDirectory,encoding:'utf8',timeout:30000,maxBuffer:2e6,windowsHide:true});
const elapsedMs=Number(process.hrtime.bigint()-start)/1e6;
fs.writeFileSync(path.join(review,'rerun.stdout.log'),r.stdout||'');
fs.writeFileSync(path.join(review,'rerun.stderr.log'),r.stderr||'');
const changed = rows=>rows.filter(x=>!fs.existsSync(x.path)||hash(x.path)!==x.sha256);
const receipt = {...preflight,startedUtc,endedUtc:new Date().toISOString(),elapsedMs,exitCode:r.status,signal:r.signal,error:r.error?.message||null,built:false,
  stdout:'rerun.stdout.log',stderr:'rerun.stderr.log',authorFilesChecked:before.length,changedAuthorFiles:changed(before),protectedFilesChecked:protectedBefore.length,changedProtectedFiles:changed(protectedBefore),
  environment:{osType:os.type(),osRelease:os.release(),architecture:process.arch,node:process.version,nodeExecutable:process.execPath,processorCount:os.cpus().length,timezone:Intl.DateTimeFormat().resolvedOptions().timeZone},
  nativeEnvironment:'rerun/environment.json'
};
save('rerun-command-receipt.json',receipt);
console.log(JSON.stringify({exitCode:r.status,elapsedMs,authorFilesChecked:before.length,changedAuthorFiles:receipt.changedAuthorFiles.length,protectedFilesChecked:protectedBefore.length,changedProtectedFiles:receipt.changedProtectedFiles.length,built:false}));
if(r.status!==0||receipt.changedAuthorFiles.length||receipt.changedProtectedFiles.length)throw new Error('Rerun failed or protected content changed; inspect receipt');
