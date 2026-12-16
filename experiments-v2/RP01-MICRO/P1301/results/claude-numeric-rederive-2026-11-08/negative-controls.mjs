// The negative controls of the checker of the statements of the fourteenth queue row (Q014).
//
// The meaning: the checker must REJECT corrupted data with a non-zero
// code named in advance. A control that rejects nothing proves nothing either.
//
// The strongest control here is the first: it changes an INPUT number of the experiment, and
// my derivation must change predictably (the cell with "not a number" becomes
// an ordinary one, filled cells 1 -> 2, the strength of the contribution 1.0166667 -> 1.0333333),
// after which it stops matching the recorded one. This is exactly what distinguishes a rederivation from
// the bytes from copying from the code being checked.
//
// Every control works on a SEPARATE COPY of the data outside the working directory
// of the project. The original files of the attempt do not change by a single byte.
//
// Launch:  node negative-controls.mjs --repo <root> --data <attempt directory> --work <directory of copies>

import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { spawnSync } from 'node:child_process';

const args = process.argv.slice(2);
const argOf = (n, d) => { const i = args.indexOf(n); return i >= 0 && args[i + 1] ? args[i + 1] : d; };
const REPO = path.resolve(argOf('--repo', '.'));
const DATA = path.resolve(argOf('--data', '.'));
const WORK = path.resolve(argOf('--work', path.join(process.env.TEMP || '.', 'p1301-negative-controls')));
const CHECKER = path.join(path.dirname(new URL(import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, '$1')), 'rederive-claims.mjs');

const sha256 = (b) => crypto.createHash('sha256').update(b).digest('hex');

// A snapshot of the original data before the controls: it is also the proof of immutability afterwards.
const manifest = (root) => {
  const out = [];
  const walk = (d) => {
    for (const e of fs.readdirSync(d, { withFileTypes: true })) {
      const p = path.join(d, e.name);
      if (e.isDirectory()) walk(p);
      else out.push(path.relative(root, p).split(path.sep).join('/') + ' ' + sha256(fs.readFileSync(p)));
    }
  };
  walk(root);
  out.sort();
  return { files: out.length, aggregate: sha256(Buffer.from(out.join('\n'), 'utf8')) };
};

const before = manifest(DATA);
console.log('снимок исходных данных до контролей: файлов ' + before.files + ', сводный отпечаток ' + before.aggregate);

const copyTree = (from, to) => {
  fs.rmSync(to, { recursive: true, force: true });
  fs.mkdirSync(to, { recursive: true });
  for (const e of fs.readdirSync(from, { withFileTypes: true })) {
    const s = path.join(from, e.name), t = path.join(to, e.name);
    if (e.isDirectory()) copyTree(s, t); else fs.copyFileSync(s, t);
  }
};

const runChecker = (dataRoot) => {
  const r = spawnSync(process.execPath,
    [CHECKER, '--data', dataRoot, '--repo', REPO, '--orig-data', DATA],
    { encoding: 'utf8', maxBuffer: 1 << 28 });
  const firstLine = String(r.stdout || '').split('\n')[0];
  const named = String(r.stdout || '').split('\n').filter((l) => /^\s*\[код \d+\]/.test(l));
  return { code: r.status, firstLine, named };
};

const editJson = (file, fn) => {
  const o = JSON.parse(fs.readFileSync(file, 'utf8'));
  fn(o);
  fs.writeFileSync(file, JSON.stringify(o, null, 1) + '\n', { encoding: 'utf8' });
};

// Every control: a name, an expected non-zero code, what we corrupt, what my rederivation
// must turn into.
const controls = [
  {
    name: 'подмена ВХОДНОГО числа опыта: ячейка «не число» заменена на 1',
    expect: 2,
    expectInNamed: /сила вклада \/ C1-NAN/,
    predicted: 'заполненных ячеек 1 -> 2, сила вклада 1.0166667 -> 1.0333333; записанное 1.0166667 перестаёт совпадать',
    apply: (root) => editJson(path.join(root, 'arms.json'), (o) => {
      const p = o.guard_probes.find((x) => x.case_id === 'C1-NAN');
      p.vector[1] = '1';
    }),
  },
  {
    name: 'подмена ЗАПИСАННОГО числа: сила вклада C2 выставлена в 1.0166667',
    expect: 2,
    expectInNamed: /сила вклада \/ C2-POSINF/,
    predicted: 'мой перевывод остаётся 1.0333333 (две заполненные ячейки) и расходится с подменённой записью',
    apply: (root) => editJson(path.join(root, 'arms.json'), (o) => {
      const p = o.guard_probes.find((x) => x.case_id === 'C2-POSINF');
      p.product_vector_signal = 1.0166667;
    }),
  },
  {
    name: 'бюджет: из панели «до» удалена одна строка',
    expect: 3,
    expectInNamed: /бюджет \/ порождения/,
    predicted: 'перевыведено порождений 11 вместо записанных 12',
    apply: (root) => editJson(path.join(root, 'before.json'), (o) => { o.rows.pop(); }),
  },
  {
    name: 'сверка исходников: подменён записанный идентификатор содержимого тренера',
    expect: 4,
    expectInNamed: /сверка исходников \/ 11\.DPO\/DpoTrainer\.cs/,
    predicted: 'идентификатор из хранилища не совпадёт с подменённой записью',
    apply: (root) => editJson(path.join(root, 'source-snapshot-compare.json'), (o) => {
      const f = o.files.find((x) => x.path === '11.DPO/DpoTrainer.cs');
      f.current_git_blob = '0'.repeat(40);
    }),
  },
  {
    name: 'контрольная точка: у копии отрезаны два байта (урок строк 009-011)',
    expect: 6,
    expectInNamed: /контрольная точка \/ A-C4-FINITE/,
    predicted: 'на диске 320616 байт против 320618 из указателя; размер и отпечаток из указателя ловят потерю',
    apply: (root) => {
      const f = path.join(root, 'checkpoints', 'A-C4-FINITE', 'dpo_policy_step_000001.bin');
      const b = fs.readFileSync(f);
      fs.writeFileSync(f, b.subarray(0, b.length - 2));
    },
  },
  {
    name: 'независимость первого прогона: в его описи подменён продуктовый исходник',
    expect: 7,
    expectInNamed: /первый прогон \/ расхождения описей/,
    predicted: 'различий описей станет 2 вместо 1, и второе будет не хозяином опыта',
    apply: (root) => editJson(path.join(root, 'run-01-staging-defect', 'source-hashes.json'), (o) => {
      const s = o.sources.find((x) => /DpoTrainer\.cs$/.test(x.path));
      s.sha256 = 'f'.repeat(64);
    }),
  },
  {
    name: 'журнал и JSON: в панели «до» подменена логарифмическая вероятность',
    expect: 8,
    expectInNamed: /журнал и JSON/,
    predicted: 'JSON разойдётся со строкой журнала того же измерения',
    apply: (root) => editJson(path.join(root, 'before.json'), (o) => {
      o.rows[0].log_probability_plus = -9.5;
    }),
  },
];

// The positive control: an uncorrupted copy must give exactly 0.
console.log('');
const posRoot = path.join(WORK, 'control-00-positive');
copyTree(DATA, posRoot);
const pos = runChecker(posRoot);
const posOk = pos.code === 0;
console.log('КОНТРОЛЬ 0 (положительный, копия не испорчена): код выхода ' + pos.code +
  ', ожидался 0 -> ' + (posOk ? 'ПРОЙДЕН' : 'ПРОВАЛЕН'));
console.log('   ' + pos.firstLine);

let failed = posOk ? 0 : 1;
const report = [{ control: 'положительный, копия не испорчена', expected_exit: 0, actual_exit: pos.code, rejected_as_named: posOk, first_line: pos.firstLine }];

controls.forEach((c, i) => {
  const root = path.join(WORK, 'control-' + String(i + 1).padStart(2, '0'));
  copyTree(DATA, root);
  c.apply(root);
  const r = runChecker(root);
  const codeOk = r.code === c.expect;
  const namedOk = r.named.some((l) => c.expectInNamed.test(l));
  const ok = codeOk && namedOk;
  if (!ok) failed += 1;
  console.log('');
  console.log('КОНТРОЛЬ ' + (i + 1) + ': ' + c.name);
  console.log('   что обязан был сделать мой вывод: ' + c.predicted);
  console.log('   код выхода ' + r.code + ', ожидался ' + c.expect +
    '; назван нужный контроль: ' + (namedOk ? 'да' : 'НЕТ') + ' -> ' + (ok ? 'ПРОЙДЕН' : 'ПРОВАЛЕН'));
  for (const l of r.named) console.log('   ' + l.trim());
  report.push({
    control: c.name, predicted: c.predicted, expected_exit: c.expect, actual_exit: r.code,
    rejected_as_named: ok, named_lines: r.named.map((l) => l.trim()),
  });
});

// I delete all copies in the same turn in which I created them.
fs.rmSync(WORK, { recursive: true, force: true });
const gone = !fs.existsSync(WORK);
console.log('');
console.log('копии удалены полностью: ' + (gone ? 'да' : 'НЕТ — ' + WORK));

// The original files of the attempt must stay the same bytes.
const after = manifest(DATA);
const untouched = after.files === before.files && after.aggregate === before.aggregate;
console.log('исходники попытки не изменены: ' + (untouched ? 'да' : 'НЕТ') +
  ' (файлов ' + after.files + ', сводный отпечаток ' + after.aggregate + ')');
if (!untouched) failed += 1;
if (!gone) failed += 1;

console.log('');
console.log('ИТОГ ОТРИЦАТЕЛЬНЫХ КОНТРОЛЕЙ: пройдено ' + (controls.length + 1 - (failed - (untouched ? 0 : 1) - (gone ? 0 : 1))) +
  ' из ' + (controls.length + 1) + '; провалов ' + failed);

fs.writeFileSync(path.join(path.dirname(CHECKER), 'negative-controls-results.json'),
  JSON.stringify({
    checker: 'rederive-claims.mjs',
    data_root: DATA,
    copies_root: WORK,
    copies_deleted: gone,
    attempt_sources_unchanged: untouched,
    manifest_before: before,
    manifest_after: after,
    failures: failed,
    controls: report,
  }, null, 2) + '\n', { encoding: 'utf8' });

process.exit(failed === 0 ? 0 : 1);
