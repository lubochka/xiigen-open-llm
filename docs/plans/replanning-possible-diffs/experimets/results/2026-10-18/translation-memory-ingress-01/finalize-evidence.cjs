// Documentation/receipt derivation only: no model, training, inference, test or build.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process');
const root=__dirname,K='C:/Projects/llm_mvp_core',prefix=path.relative(K,root).replaceAll('\\','/');
const read=n=>JSON.parse(fs.readFileSync(path.join(root,n),'utf8').replace(/^\uFEFF/,''));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const put=(n,v)=>fs.writeFileSync(path.join(root,n),typeof v==='string'?v:JSON.stringify(v,null,2));
const states=Object.fromEntries(['before','after'].map(a=>[a,read(a+'/state-receipts.json')]));
const material=Object.fromEntries(['before','after'].map(a=>[a,read(a+'/materialized-examples.json')]));
const strip=rows=>rows.map(r=>{const c=JSON.parse(r.chosenOutputJson);delete c.PhraseMappings;return{...r,chosenOutputJson:JSON.stringify(c)};});
const assemblies=Object.fromEntries(['before','after'].map(a=>[a,Object.fromEntries(read(a+'/environment.json').loadedAssemblies.filter(x=>!x.fullName.startsWith('27.TranslationDomain.Tools,')).map(x=>[x.fullName,x.sha256]))]));
const protectedCheckpoint=path.join(root,'../P125-enru-memory-01/states/B_trained.json');
const provenance={
 initialCanonicalEqual:states.before[0].canonicalSha256===states.after[0].canonicalSha256,
 initialCanonicalSha256:states.before[0].canonicalSha256,canonicalExclusion:'ExportedAtUtc only',
 preparedMappingsInSharedInput:read('inputs/train.json').lessons.flatMap(x=>x.phraseMappings).length,
 deliveredMappings:Object.fromEntries(['before','after'].map(a=>[a,material[a].reduce((n,x)=>n+(JSON.parse(x.chosenOutputJson).PhraseMappings?.length||0),0)])),
 materializedExamplesEqualExceptChosenPhraseMappings:JSON.stringify(strip(material.before))===JSON.stringify(strip(material.after)),
 legacyExamplesByteIdentical:fs.readFileSync(path.join(root,'before/legacy-examples.json')).equals(fs.readFileSync(path.join(root,'after/legacy-examples.json'))),
 loadedAssemblyDifferencesExceptTools:[...new Set([...Object.keys(assemblies.before),...Object.keys(assemblies.after)])].filter(k=>assemblies.before[k]!==assemblies.after[k]),
 inputHashesUnchanged:read('input-hashes.json').every(x=>hash(path.join(root,x.file))===x.sha256),
 originalP125FilesMatchCopies:['train.json','eval-inputs.json','panel-gold.json','score.cjs'].map(n=>({file:n,identical:hash(path.join(root,'inputs',n))===hash(path.join(root,'../P125-enru-memory-01',n))})),
 protectedCheckpoint:{path:protectedCheckpoint,sha256:hash(protectedCheckpoint),acceptedHistoricalSha256:'125c15ddb400dc00cfddb2367e1ea811917a87fb641c4e58ade22da2bea2e56c',scope:'Current hash compared with previously accepted receipt; this packet did not load or train this checkpoint.'},
 baselineBinariesStillMatch:read('baseline-binaries.json').every(x=>hash(path.join(root,'baseline-binaries',x.name))===x.sha256),
 originalReleaseToolsStillMatchesBaseline:hash(K+'/27.TranslationDomain.Tools/bin/Release/net9.0/27.TranslationDomain.Tools.dll')===read('before/tools-provenance.json').dllSha256,
 liveSourceMatchesAfterGuard:hash(K+'/27.TranslationDomain.Tools/Program.cs')===read('after/tools-provenance.json').sourceSha256,
 currentHead:cp.execFileSync('git',['rev-parse','HEAD'],{cwd:K,encoding:'utf8'}).trim(),
 skillLoadStatus:'Targeted rereads and retained task context; not a fresh full-file reload of all governance.',
 trainingCalls:2,lessonsPerIndependentMachine:8,ordinaryFlowCalls:48,neuralUpdates:0,
 independentReview:'PENDING separate code/evidence reading; no independent rerun claimed in this packet'
};
put('evidence-validation.json',provenance);
const delta=read('comparison.json');
const table=delta.rows.map(r=>`| ${r.id} | ${r.source} | ${r.before} | ${r.after} | ${r.beforeCorrect?'✓':'—'} → ${r.afterCorrect?'✓':'—'} |`).join('\n');
put('report.md',`# Результат тех же 8 уроков до и после исправления

**До исправления — 11/24; после — 19/24.** Каждый новый экземпляр получил одинаковые 8 уроков, после чего ответил на те же 24 задания. Исправлена доставка уже заданных соответствий частей урока в существующий Executor: все 8 новых сочетаний стали правильными, потерь правильных ответов нет.

| Группа | До | После |
|---|---:|---:|
| Учебные примеры | 8/8 | 8/8 |
| Близкие формулировки | 3/3 | 3/3 |
| Новые сочетания знакомых частей | 0/8 | 8/8 |
| Краевые случаи | 0/5 | 0/5 |
| Правильные / все | 11/24 (45,8 %) | 19/24 (79,2 %) |
| Правильные / принятые ответы | 11/12 (91,7 %) | 19/22 (86,4 %) |
| Доля принятых ответов | 12/24 (50 %) | 22/24 (91,7 %) |
| Принятые ответы, не прошедшие строгую оценку | 1 | 3 |

Наблюдения сохранены: cc01 теряет отрицание, cc04 превращает вопрос о прошлом в команду. Они стали принятыми после исправления. cc03 не проходит прежнюю строгую оценку в обоих плечах: до — «проверь файл», после — «проверь файл кэш»; после сохранены оба объекта, но формулировка неоднозначна. cc02 и cc05 в обоих плечах остаются bootstrap без перевода. Эти наблюдения не превращены в новые условия применения механизма. Пользователь принял поведение как есть и разрешил публикацию.

Это измерение конкретной переводческой единицы на указанной панели. Новые сочетания составлены из знакомых частей того же материала.

## Все 24 ответа

«—» означает, что ответ не засчитан правильным; строка BOOTSTRAP — фактический ответ fallback, не правильный перевод. Оценщик и gold побайтно взяты из P125 без подстройки после ответов.

| ID | Задание | До: после 8 уроков | После: после тех же 8 уроков | Правильность |
|---|---|---|---|---|
${table}

## Что изменилось и почему сравнение одинаковое

В обоих входных корпусах заранее есть 16 соответствий частей. Старый настоящий \`ReadTranslationCorpusRowsAsync\` их не читал, а \`BuildTranslationContinueExample\` создавал \`ExecutorOutput\` без них. В старой обученной памяти: 8 точных примеров и 0 частей. Теперь optional \`phrase_mappings\` проходит через row и builder: в новой памяти 8 точных примеров и 16 частей. Сами TranslationMachine, ExecutorUnit, поиск, Flow, verifier, confidence и пороги не изменены. Для строк без поля все 8 материализованных примеров побайтно совпали между версиями; это контроль преобразователя без дополнительного обучения.

Проверенная цепочка: \`27.TranslationDomain.Tools/Program.cs\` → настоящие private reader/builder через reflection → \`TranslationMachine.TrainStructuredBatchAsync\` → \`GetOrchestratorAsync().RunAsync\`. Это исполняемая проверка общего преобразователя regeneration/continue, обучения и обычного Flow; полный CLI с registry/manifest здесь не запускался. RP01 использует отдельный ResearchCheckpointEnRuAdapter; его нейронный путь не изменялся.

До source edits выполнен baseline на старой DLL. После — отдельный процесс с новой Tools DLL и той же Domain DLL. PID: 21988 и 23480. Один пакет / 8 уроков / 24 ответа на каждый процесс; нейронных обновлений 0. Начальные полные состояния совпали после исключения только ExportedAtUtc: \`${provenance.initialCanonicalSha256}\`. После обучения в обоих плечах версия 0.1.1, 8 identities, 1 batch, 24 KNN entries; сохранённые состояния не менялись от оценки. Общий KNN не даёт основания утверждать сохранение качества других языков.

Source/chosen/mappings/SVO и порядок уроков сохранены из P125. Реальный corpus builder задаёт SourceId=pair_id и rejected envelope; эти транспортные поля одинаковы до/после и отличаются от прежнего прямого P125 batch. Gold читает только post-output scorer. [Проверки одинаковости](evidence-validation.json), [хеши входов](input-hashes.json), [материал до](before/materialized-examples.json), [после](after/materialized-examples.json).

## Время, память и воспроизводимость

| Наблюдение | До | После |
|---|---:|---:|
| Один пакет из 8 уроков, мс | 38,5685 | 34,5068 |
| Сумма 24 ответов, мс | 291,0535 | 52,9254 |
| Время процесса до cost receipt, мс | 922,532 | 545,0413 |
| Process peak working set, байт | 56 909 824 | 55 107 584 |
| Максимум наблюдённых сумм RAM процесса и потомков, байт | 66 539 520 | 82 214 912 |
| Снимки внешнего sampler | 5 | 2 |
| Сохранённое обученное состояние, байт | 7 515 | 8 954 |

Это одиночные наблюдения с JIT и разным порядком запуска, не доказательство ускорения или замедления. Sampler видел dotnet и conhost; краткоживущие потомки могли быть пропущены. Он не измеряет полный пик группы, RAM сборки, компьютера или стоимость всей работы автора/модели. Внутренние CPU/allocations и внешние сырые samples сохранены рядом. GPU не использовался; VRAM и слои нейронной модели N/A. Созданы 8 Units и 1 Flow; наблюдаемы выбранные Flow/adapter каждого ответа, внутренняя глубина Unit не инструментирована (по коду Unit внутри Flow). Trainer accuracyAfter=0 относится к MeasureUnitCoverage с SemanticTokenizer/ExecutorRuEn/QualityVerifier и не является оценкой этой панели EN→RU.

Harness собран один раз, exit 0. Первая focused Tools build завершилась exit 1 / CS0006: глобальный IntermediateOutputPath также изменил пути ref зависимостей. Ошибка сохранена. Условный props ограничил изоляцию самим Tools; вторая сборка exit 0, 6 предупреждений вне изменённых строк, 0 ошибок. Зависимости не пересобирались. Оба измерительных процесса и post-output scorer завершились exit 0. [Команды](commands.md), [сборка 1](tools-build.log), [сборка 2](tools-build-02.log), [raw до](before/raw-outputs.json), [raw после](after/raw-outputs.json), [сравнение](comparison.json).

В обоих процессах загружена Domain DLL SHA256 \`395995130c266d23a2f6ac1b2da9e90fc4544d64524b5eb8ed38221e85182683\`; PDB и 8 актуальных source checksums проверены. Tools source/PDB/DLL guards проверены отдельно в каждом плече. Старые Tools DLL/PDB и зависимости сохранены локально в \`baseline-binaries\`, старый source — \`source-before/Program.cs\`; новая сборка изолирована в \`after-build\`. Для независимого повторения baseline guard должен проверять сохранённый старый source, а не изменённый рабочий файл; guard не следует отключать. Авторский harness после измерений не менялся. [Provenance до](before/tools-provenance.json), [после](after/tools-provenance.json), [локальные бинарные hashes](baseline-binaries.json).

Requested model: gpt-6-astra / ultra, runtime-аттестация модели отсутствует. Пользователь разрешил публикацию. Авторский worker commit/push не выполнял; при финальном readback HEAD уже 2487d2c43ba76f3efe31d2355188355952e42100 (Fix Lesson transport). Кто выполнил этот commit и его remote-публикация здесь не проверялись. Отдельное независимое чтение code/evidence выполняется следующим worker. P56 не запускался. Старые результаты P125/P25 не переписаны.
`);
const commands=[['harness-build-receipt.json','Сборка harness'],['tools-build-receipt.json','Неуспешная изоляция Tools'],['tools-build-02-receipt.json','Успешная сборка Tools'],['before/command-receipt.json','Baseline: до изменения source'],['after/command-receipt.json','После исправления'],['score-command.json','Оценка сохранённых ответов']];
put('commands.md','# Команды и выходы\n\nРабочий каталог всех команд — каталог этого пакета. Вспомогательный `node prepare.cjs` создал только inputs/harness до baseline, exit 0. `node finalize-evidence.cjs` составляет отчёт из сохранённых файлов, без новых model calls.\n\n'+commands.map(([file,label])=>{const r=read(file);return '## '+label+'\n\n```text\n'+r.command+'\n```\n\nExit '+r.exitCode+'. [Receipt]('+file+').\n';}).join('\n')+'\nGit до source edits: `git fetch origin --prune`, exit 0; HEAD и upstream совпали, origin/main — предок HEAD, unmerged paths отсутствуют. Commit/push не выполнены.\n');
const baseFiles=['27.TranslationDomain.Tools/Program.cs','docs/projects/27-translation-domain-tools.md','docs/plans/replanning-possible-diffs/required-changes.md','docs/plans/replanning-possible-diffs/experimets/00-README.md','docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/README.md','docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/execution-log.md'];
const excluded=new Set(['baseline-binaries','source-before','after-build','tools-obj','tools-obj-fixed','bin','obj','states']);
function walk(dir){return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>excluded.has(e.name)?[]:e.isDirectory()?walk(path.join(dir,e.name)):e.name.endsWith('.gz')?[]:[path.join(dir,e.name)]);}
const names=[...new Set([...baseFiles,...walk(root).map(p=>path.relative(K,p).replaceAll('\\','/')),prefix+'/commit-files.txt',prefix+'/artifact-hashes.json'])].sort();
put('commit-files.txt',names.join('\n')+'\n');
put('artifact-hashes.json',names.filter(n=>!n.endsWith('/artifact-hashes.json')).map(file=>({file,sha256:hash(K+'/'+file)})));
console.log(JSON.stringify({initialCanonicalEqual:provenance.initialCanonicalEqual,deliveredMappings:provenance.deliveredMappings,materialIdenticalExceptMappings:provenance.materializedExamplesEqualExceptChosenPhraseMappings,legacyEqual:provenance.legacyExamplesByteIdentical,otherLoadedDifferences:provenance.loadedAssemblyDifferencesExceptTools,inputHashesUnchanged:provenance.inputHashesUnchanged,baselineBinariesStillMatch:provenance.baselineBinariesStillMatch,textFilesForPublication:names.length}));
