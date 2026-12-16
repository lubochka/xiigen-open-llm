// Q008 saved-data checker. No .NET/model/tokenizer calls and no input writes.
// Expected row universe comes from P07-PRIMARY-01 literals, not supplied rows.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
const root = path.resolve(process.argv[2] ?? '');
const armsPath = process.argv[3] ? path.resolve(process.argv[3]) : path.join(root, 'arms.json');
const read = name => JSON.parse(fs.readFileSync(path.join(root, name), 'utf8'));
const digest = bytes => crypto.createHash('sha256').update(bytes).digest('hex');
const fail = (stage, reason, detail) => { throw Object.assign(new Error(reason), { stage, reason, detail }); };
const need = (condition, stage, reason, detail) => { if (!condition) fail(stage, reason, detail); };
const equal = (a, b, stage, reason) => need(JSON.stringify(a) === JSON.stringify(b), stage, reason, { actual: a, expected: b });
const cases = [
  { id: '(a,b)', kind: 'EXAM_BOUNDARY', prompt: 'a', response: 'b', before: [97,98], A: [256], B: [97,98] },
  { id: '(a,c)', kind: 'EXAM_BOUNDARY', prompt: 'a', response: 'c', before: [97,99], A: [97,99], B: [97,99] },
  { id: '(x,y)', kind: 'CONTROL', prompt: 'x', response: 'y', before: null, A: [120,121], B: [120,121] }
];
const indexed = (rows, expected, stage) => {
  need(Array.isArray(rows), stage, 'ROWS_REQUIRED');
  const ids = rows.map(row => typeof row['граница'] === 'string' ? row['граница'].slice(0,5) : null);
  equal([...ids].sort(), [...expected].sort(), stage, 'EXACT_ROW_UNIVERSE');
  return new Map(rows.map((row,i) => [ids[i], row]));
};
try {
  const before = read('before.json'), after = read('after.json'), gold = read('gold-oracle.json');
  const arms = JSON.parse(fs.readFileSync(armsPath, 'utf8')), metrics = read('metrics.json'), status = read('status.json');
  const cold = read('tokenizer-untrained-state.json'), trained = read('tokenizer-trained-state.json');
  equal(cold, {Merges:[],Vocab:{}}, 'STATE', 'COLD_STATE');
  equal(trained.Merges, [{A:97,B:98,Result:256}], 'STATE', 'LEARNED_MERGE');
  equal(Object.keys(trained.Vocab), Array.from({length:257}, (_,i)=>String(i)), 'STATE', 'VOCAB_KEYS');
  const bytes = new Map();
  for (let id=0;id<257;id++) {
    const encoded=trained.Vocab[id], value=Buffer.from(encoded,'base64');
    need(value.toString('base64')===encoded,'STATE','CANONICAL_BASE64',id);
    equal([...value], id<256?[id]:[97,98], 'STATE', 'VOCAB_BYTES');
    bytes.set(id,value);
  }
  for (const [name, claimed] of [['tokenizer-untrained-state.json',before['разбиватель_до_обучения']['отпечаток_файла_sha256']],['tokenizer-trained-state.json',after['отпечаток_файла_sha256']]])
    equal(digest(fs.readFileSync(path.join(root,name))),claimed,'STATE','RECORDED_FILE_DIGEST');
  equal(gold['учебный_текст_разбивателя'],'ab ab ab ab','GOLD','TRAIN_LITERAL');
  equal(gold['байты_учебного_текста'],[...Buffer.from('ab ab ab ab','utf8')],'GOLD','TRAIN_BYTES');
  const goldRows=indexed(gold['границы'],cases.map(x=>x.id),'GOLD');
  const beforeRows=indexed(before['границы_до_обучения'],['(a,b)','(a,c)'],'BEFORE');
  const afterRows=indexed(arms['границы'],cases.map(x=>x.id),'AFTER');
  const summary=indexed(metrics['строки'],cases.map(x=>x.id),'METRICS');
  const results=[];
  for(const c of cases) {
    const g=goldRows.get(c.id), p=Buffer.from(c.prompt,'utf8'), v=Buffer.from(c.response,'utf8');
    equal(g['вопрос'],c.prompt,'GOLD','PROMPT');equal(g['ответ'],c.response,'GOLD','RESPONSE');
    equal(g['байты_вопроса'],[...p],'GOLD','PROMPT_BYTES');equal(g['байты_ответа'],[...v],'GOLD','RESPONSE_BYTES');
    equal(g['диапазон_байтов_ответа'],[p.length,p.length+v.length],'GOLD','RESPONSE_SPAN');
    equal(g['число_байтов_вопроса'],p.length,'GOLD','PROMPT_SIZE');equal(g['число_байтов_ответа'],v.length,'GOLD','RESPONSE_SIZE');
    for(const phase of c.before?['before','after']:['after']) {
      const row=(phase==='before'?beforeRows:afterRows).get(c.id);
      for(const arm of ['A','B']) {
        const actual=row['плечо_'+arm], ids=phase==='before'?c.before:c[arm];
        equal(actual['Плечо'],arm,'ROW','ARM');equal(actual['Идентификаторы'],ids,'ROW','TOKEN_IDS');
        let cursor=0;
        const spans=ids.map((id,i)=>{
          const payload=phase==='before'?Buffer.from([id]):bytes.get(id),start=cursor;cursor+=payload.length;
          const zone=cursor<=p.length?'целиком внутри вопроса':start>=p.length?'целиком внутри ответа':'пересекает границу вопрос/ответ';
          return {Позиция:i,Идентификатор:id,НачалоБайта:start,КонецБайта:cursor,ДлинаВБайтах:payload.length,Зона:zone,БайтовОтветаВнутри:Math.max(0,cursor-Math.max(start,p.length))};
        });
        const joined=Buffer.concat(ids.map(id=>phase==='before'?Buffer.from([id]):bytes.get(id)));
        need(joined.equals(Buffer.concat([p,v])),'ROW','SOURCE_BYTES',c.id);
        equal(actual['РазборПоБайтам'],spans,'ROW','BYTE_SPANS');
        const positions=spans.filter(s=>s['Зона']==='целиком внутри ответа').map(s=>s['Позиция']);
        equal(actual['ОцениваемыеПозицииОтвета'],positions,'OWNERSHIP','SCORED_RESPONSE_POSITIONS');
        equal(actual['ЧислоТокенов'],ids.length,'ROW','TOKEN_COUNT');
        equal(actual['ЧислоОцениваемыхПозиций'],positions.length,'ROW','SCORED_COUNT');
        equal(actual['ЧистыхТокеновОтвета'],positions.length,'ROW','PURE_COUNT');
        const mixed=spans.filter(s=>s['Зона']==='пересекает границу вопрос/ответ');
        equal(actual['СмешанныхТокеновНаГранице'],mixed.length,'ROW','MIXED_COUNT');
        equal(actual['БайтовОтветаВСмешанномТокене'],mixed.reduce((n,s)=>n+s['БайтовОтветаВнутри'],0),'ROW','MIXED_BYTES');
        equal(actual['ПокрытыВсеБайты'],cursor===p.length+v.length,'ROW','BYTE_COVERAGE');
        equal(actual['КруговаяПроверкаТекст'],phase==='before'?'':c.prompt+c.response,'ROW','WHOLE_DECODE');
        equal(actual['КруговаяПроверкаСовпала'],phase==='after','ROW','ROUNDTRIP');
        const result={phase,arm,id:c.id,kind:c.kind,ids,source_bytes:[...joined],spans,scored_positions:positions,derived_response_mask:ids.map((_,i)=>positions.includes(i)?1:0),derived_causal_targets:positions.filter(i=>i>=1).map(i=>({logit_row:i-1,target_id:ids[i]})),pure_targets:positions.length,mixed_tokens:mixed.length};
        results.push(result);
        if(phase==='after') {
          const m=summary.get(c.id);
          for(const [field,want]of [['токенов',ids.length],['оцениваемых_позиций_ответа',positions.length],['чистых_токенов_ответа',positions.length],['смешанных_токенов',mixed.length],['байтов_ответа_в_смешанном_токене',mixed.reduce((n,s)=>n+s['БайтовОтветаВнутри'],0)]])equal(m[arm+'_'+field],want,'METRICS','DERIVED_'+field);
          equal(m['круговая_проверка_'+arm],true,'METRICS','ROUNDTRIP');
        }
      }
      const same=JSON.stringify(row['плечо_A']['Идентификаторы'])===JSON.stringify(row['плечо_B']['Идентификаторы']);
      equal(row['последовательности_плеч_совпали'],same,'ROW','ARM_EQUALITY');
      const lost=Math.max(0,row['плечо_B']['ЧистыхТокеновОтвета']-row['плечо_A']['ЧистыхТокеновОтвета']);
      equal(row['исчезнувших_чистых_целей_ответа_в_A'],lost,'ROW','LOST_TARGET');
      if(phase==='after') {equal(summary.get(c.id)['последовательности_плеч_совпали'],same,'METRICS','ARM_EQUALITY');equal(summary.get(c.id)['исчезнувших_чистых_целей_ответа_в_A'],lost,'METRICS','LOST_TARGET');}
    }
  }
  const material=arms['материал_пары_из_продуктового_входа'];
  equal(material['версия_материала'],'segmented-byte-BPE-v2','MATERIAL','VERSION');
  for(const [key,value]of [['длина_вопроса_в_токенах',1],['длина_хорошей_стороны_в_токенах',2],['длина_плохой_стороны_в_токенах',2],['длина_последовательности',2],['размер_словаря_в_материале',257]])equal(material[key],value,'MATERIAL',key);
  equal(material['отпечаток_разбивателя_в_материале_sha256'],digest(fs.readFileSync(path.join(root,'tokenizer-trained-state.json'))),'MATERIAL','TOKENIZER_BINDING');
  equal(material['отпечаток_разбивателя_совпал_с_сохранённым'],true,'MATERIAL','TOKENIZER_EQUALITY');
  equal(after['размер_словаря_после'],257,'STATE','ACHIEVED');equal(after['число_слияний_после'],1,'STATE','MERGE_COUNT');
  equal(status.execution_status,'COMPLETED','STATUS','HISTORICAL_COMPLETION');
  const budget=metrics['бюджет'];
  for(const [key,value]of [['вызовов_Train_факт',1],['точных_материализаций_факт',1],['вызовов_Encode_прямых_факт',13],['вызовов_Encode_внутри_продуктового_кода',3],['вызовов_Encode_всего_факт',16]])equal(budget[key],value,'BUDGET',key);
  need(budget['перечень_прямых_вызовов'].length===13,'BUDGET','DIRECT_LEDGER_SIZE');
  console.log(JSON.stringify({accepted:true,scope:'saved ASCII evidence only; not native acceptance',rows:results,Train:0,Encode:0,Load:0,CreateBatch:0}));
} catch(error) {
  console.log(JSON.stringify({accepted:false,stage:error.stage??'HARNESS',reason:error.reason??error.message,detail:error.detail??null}));
  process.exitCode=error.stage?2:3;
}
