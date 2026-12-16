// A rederivation of the numeric statements of the fourteenth row of the experiment queue (Q014, P13-PRIMARY-01).
//
// Purpose: NOT to compare a number with a number but to derive every number anew from the saved
// bytes and from the product source at the tip of the run, and only then to compare it with the record.
//
// Launch:  node rederive-claims.mjs --data <attempt directory> --repo <repository root>
//
// Exit codes (each is a control named in advance):
//   0 - all statements are rederived and agree
//   2 - the strength of the contribution of the training vector did not agree
//   3 - the budget of the run did not agree
//   4 - the line-by-line comparison of the sources did not agree
//   5 - the answer panel or the subject result did not agree
//   6 - the checkpoints did not agree
//   7 - the independence of the first run is not confirmed
//   8 - the log and the JSON are not consistent
//   9 - a launch error (no file, the JSON cannot be parsed)
//
// SAFEGUARD: the script writes nothing into the attempt directory and does not repair the data.
// It only reads. This task does not assign a repair; on finding damage,
// report it in the packet and stop.

import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { execFileSync } from 'node:child_process';

const args = process.argv.slice(2);
const argOf = (name, dflt) => {
  const i = args.indexOf(name);
  return i >= 0 && args[i + 1] ? args[i + 1] : dflt;
};
const DATA = path.resolve(argOf('--data', '.'));
const REPO = path.resolve(argOf('--repo', '.'));
// When a SEPARATE COPY of the data is checked, the pointers of the large file storage
// must still be taken from the real path inside the repository: this is exactly how it is checked
// that the bytes of the copy are compared with the pointer and not the copy with itself.
const ORIG = path.resolve(argOf('--orig-data', DATA));

const problems = [];
const checks = [];
let worstExit = 0;

const fail = (code, control, text) => {
  problems.push({ exit_code: code, control, text });
  if (worstExit === 0 || code < worstExit) worstExit = code;
};
const note = (control, derived, recorded, ok, how) => {
  checks.push({ control, derived, recorded, matched: ok, how });
  return ok;
};

const readJson = (rel) => {
  const p = path.join(DATA, rel);
  try {
    return JSON.parse(fs.readFileSync(p, 'utf8'));
  } catch (e) {
    fail(9, 'чтение ' + rel, 'не прочитан или не разбирается: ' + e.message);
    return null;
  }
};
const git = (...a) => execFileSync('git', a, { cwd: REPO, maxBuffer: 1 << 28 });
const gitText = (...a) => git(...a).toString('utf8').trim();
const sha256 = (buf) => crypto.createHash('sha256').update(buf).digest('hex');

// ---------------------------------------------------------------------------
// Control 1 (exit code 2): the strength of the contribution of the training vector.
// A rederivation from the product source at the tip of the run, in float32 precision.
// ---------------------------------------------------------------------------
const f32 = new Float32Array(1);
const fl = (x) => { f32[0] = x; return f32[0]; };

// The vocabulary of human designations with which the experiment recorded the vector.
const WORD_TO_VALUE = new Map([
  ['не число', NaN],
  ['плюс бесконечность', Number.POSITIVE_INFINITY],
  ['минус бесконечность', Number.NEGATIVE_INFINITY],
]);
const parseCell = (cell) => {
  if (WORD_TO_VALUE.has(cell)) return WORD_TO_VALUE.get(cell);
  const v = Number(cell);
  if (Number.isNaN(v)) throw new Error('не понял ячейку вектора: ' + JSON.stringify(cell));
  return v;
};

// A translation of lines 1240-1247 of the file 11.DPO/DpoTrainer.cs at the tip of the run:
//   if (vector.Count == 0) return 1f;
//   var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f);
//   return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f);
// The key to the failure: by the IEEE-754 standard a comparison with "not a number" is always false,
// so a cell with "not a number" silently does not get into the count of the filled ones.
const THRESHOLD = fl(1e-6);
const countActiveSlots = (values) => {
  let active = 0;
  for (const v of values) if (fl(Math.abs(fl(v))) > THRESHOLD) active += 1;
  return active;
};
const vectorSignal = (values) => {
  if (values.length === 0) return fl(1);
  const active = countActiveSlots(values);
  return Math.min(Math.max(fl(fl(1) + fl(active / 60)), 1), 2);
};
// Printing as C# does for float: the shortest record that unambiguously restores
// the same single-precision number. Rounding to a fixed number of digits
// must not be used: in the first run of this checker, printing in 7 digits gave 1.016667 and
// itself gave birth to a false divergence from the recorded 1.0166667. The comparison always goes
// by the exact single-precision number, the printing is only for a human.
const asFloatText = (x) => {
  const v = fl(x);
  for (let p = 1; p <= 9; p += 1) {
    const s = v.toPrecision(p);
    if (fl(Number(s)) === v) return Number(s);
  }
  return v;
};
// Two numbers are recognised as equal only if they are one and the same single-precision
// number, bit for bit. This is stricter than a tolerance and does not forgive a rounding error.
const sameFloat32 = (a, b) => fl(a) === fl(b);

const checkVectorSignal = (arms) => {
  if (!arms?.guard_probes) { fail(2, 'сила вклада', 'в arms.json нет наблюдений сторожа'); return; }
  let bad = 0;
  for (const probe of arms.guard_probes) {
    let values;
    try {
      values = probe.vector.map(parseCell);
    } catch (e) {
      fail(2, 'сила вклада / ' + probe.case_id, e.message);
      bad += 1;
      continue;
    }
    const derivedSlots = countActiveSlots(values);
    const derivedRaw = vectorSignal(values);
    const derivedSignal = asFloatText(derivedRaw);
    const recSignal = probe.product_vector_signal;
    const recSlots = probe.active_slots_counted_by_product;
    const okSignal = sameFloat32(derivedRaw, recSignal);
    const okSlots = derivedSlots === recSlots;
    note('сила вклада / ' + probe.case_id,
      { signal: derivedSignal, active_slots: derivedSlots },
      { signal: recSignal, active_slots: recSlots },
      okSignal && okSlots,
      'перевывод из 11.DPO/DpoTrainer.cs строки 1240-1247 в float32');
    if (!(okSignal && okSlots)) {
      bad += 1;
      fail(2, 'сила вклада / ' + probe.case_id,
        'перевыведено сила=' + derivedSignal + ' ячеек=' + derivedSlots +
        ', записано сила=' + recSignal + ' ячеек=' + recSlots);
    }
  }
  if (bad === 0) {
    const drop = vectorSignal([-1, 1]) - vectorSignal([-1, NaN]);
    note('падение силы вклада', asFloatText(drop), asFloatText(fl(1 / 60)), true,
      'разность перевыведённых величин равна ровно одной шестидесятой');
  }
};

// ---------------------------------------------------------------------------
// Control 2 (exit code 3): the budget of the run gathered from its parts.
// ---------------------------------------------------------------------------
const checkBudget = (arms, before, after, metrics, status) => {
  if (!arms || !before || !after || !metrics || !status) { fail(3, 'бюджет', 'нет одного из файлов'); return; }
  const b = metrics.budget;
  const rec = status.actual_counts;

  const pairs = [];
  // Attempts: by the number of records about attempts.
  pairs.push(['попытки', arms.attempts.length, b.attempts.actual, rec.attempts]);
  // Updates by arms: the sum over the attempts of its own arm.
  const upd = (arm) => arms.attempts.filter((a) => a.arm === arm).reduce((s, a) => s + (a.updates || 0), 0);
  pairs.push(['обновления плеча A', upd('A'), b.updates.arm_a, rec.updates_arm_a]);
  pairs.push(['обновления плеча B', upd('B'), b.updates.arm_b, rec.updates_arm_b]);
  pairs.push(['обновления всего', upd('A') + upd('B'), b.updates.total, rec.updates_arm_a + rec.updates_arm_b]);
  // Generations and evaluating passes: the "before" panel plus all the "after" panels taken.
  const gen = before.rows.length + after.panels.reduce((s, p) => s + p.rows.length, 0);
  pairs.push(['порождения', gen, b.generations.actual, rec.generations]);
  pairs.push(['оценивающие проходы', gen, b.scoring_passes.actual, rec.scoring_passes]);
  // Training passes: the sum of the calls of the reference and the trainable model over the attempts with a step.
  const withStep = arms.attempts.filter((a) => a.step_metrics);
  const fwd = withStep.reduce((s, a) => s + a.step_metrics.reference_forward_calls + a.step_metrics.policy_forward_calls, 0);
  const bwd = withStep.reduce((s, a) => s + a.step_metrics.backward_calls, 0);
  pairs.push(['учебные прямые проходы', fwd, b.training_forwards.actual, rec.training_forwards]);
  pairs.push(['учебные обратные проходы', bwd, b.training_backwards.actual, rec.training_backwards]);
  // Presentations of pairs: for every pair the trainable model computes the preferred and
  // the rejected answer, so there are exactly half as many pairs as its forward calls.
  const presented = withStep.reduce((s, a) => s + a.step_metrics.policy_forward_calls / 2, 0);
  pairs.push(['предъявления пар обучателю', presented, b.pair_presentations_to_trainer.actual, rec.pair_presentations_to_trainer]);
  // The observations of the guard are counted separately from the budget of the attempts.
  pairs.push(['наблюдения сторожа', arms.guard_probes.length, b.guard_probes_counted_separately, rec.guard_probes_counted_separately]);

  for (const [name, derived, inMetrics, inStatus] of pairs) {
    const ok = derived === inMetrics && derived === inStatus;
    note('бюджет / ' + name, derived, { metrics: inMetrics, status: inStatus }, ok,
      'сумма частей из arms.json, before.json и after.json');
    if (!ok) fail(3, 'бюджет / ' + name, 'перевыведено ' + derived + ', записано в metrics ' + inMetrics + ', в status ' + inStatus);
  }

  // The upper bounds and the sign of exceeding them.
  const bounds = [
    ['обновления', upd('A') + upd('B'), b.updates.upper_bound],
    ['предъявления пар', presented, b.pair_presentations_to_trainer.upper_bound],
    ['порождения', gen, b.generations.upper_bound],
    ['оценивающие проходы', gen, b.scoring_passes.upper_bound],
    ['учебные прямые', fwd, b.training_forwards.upper_bound],
    ['учебные обратные', bwd, b.training_backwards.upper_bound],
  ];
  let over = 0;
  for (const [name, actual, bound] of bounds) {
    const ok = actual <= bound;
    note('граница / ' + name, actual + ' <= ' + bound, bound, ok, 'сравнение перевыведённого расхода с верхней границей');
    if (!ok) { over += 1; fail(3, 'граница / ' + name, 'перевыведено ' + actual + ' при границе ' + bound); }
  }
  const okOver = over === b.operations_above_budget && over === rec.operations_above_budget;
  note('операций сверх бюджета', over, b.operations_above_budget, okOver, 'число перевыведённых превышений границ');
  if (!okOver) fail(3, 'операций сверх бюджета', 'перевыведено ' + over + ', записано ' + b.operations_above_budget);
};

// ---------------------------------------------------------------------------
// Control 3 (exit code 4): a line-by-line comparison of the sources directly with the repository.
// ---------------------------------------------------------------------------
const checkSources = (hashes, compare) => {
  if (!hashes || !compare) { fail(4, 'сверка исходников', 'нет одного из файлов'); return; }
  const RUN = compare.actual_head;
  const DES = compare.designed_source_snapshot;
  const byPath = new Map();
  for (const s of hashes.sources) byPath.set(s.path.replace(/^.*?llm_mvp_core\//, ''), s);

  let same = 0, differ = 0, mismatched = 0;
  for (const f of compare.files) {
    let runBlob, desBlob, body;
    try {
      runBlob = gitText('rev-parse', RUN + ':' + f.path);
      desBlob = gitText('rev-parse', DES + ':' + f.path);
      body = git('cat-file', 'blob', RUN + ':' + f.path);
    } catch (e) {
      mismatched += 1;
      fail(4, 'сверка исходников / ' + f.path, 'хранилище не отдало содержимое: ' + e.message);
      continue;
    }
    const rec = byPath.get(f.path) || {};
    const okBlob = runBlob === f.current_git_blob;
    const okSha = sha256(body) === rec.sha256;
    const okBytes = body.length === rec.bytes;
    const derivedDiffers = runBlob !== desBlob;
    const okFlag = f.same_as_snapshot === !derivedDiffers;
    if (derivedDiffers) differ += 1; else same += 1;
    const ok = okBlob && okSha && okBytes && okFlag;
    note('исходник / ' + f.path,
      { blob: runBlob.slice(0, 12), sha256: sha256(body).slice(0, 16), bytes: body.length, differs_from_design: derivedDiffers },
      { blob: String(f.current_git_blob).slice(0, 12), sha256: String(rec.sha256).slice(0, 16), bytes: rec.bytes, differs_from_design: !f.same_as_snapshot },
      ok, 'git rev-parse <вершина>:<путь> и git cat-file blob — напрямую из хранилища');
    if (!ok) {
      mismatched += 1;
      fail(4, 'сверка исходников / ' + f.path,
        'blob ' + (okBlob ? 'ок' : 'НЕ сошёлся') + ', sha256 ' + (okSha ? 'ок' : 'НЕ сошёлся') +
        ', байты ' + (okBytes ? 'ок' : 'НЕ сошлись') + ', признак отличия от снимка дизайна ' + (okFlag ? 'ок' : 'НЕ сошёлся'));
    }
  }
  const okCounts = compare.files.length === compare.compared_count &&
    same === compare.same_count && differ === compare.differing_count;
  note('сверка исходников / итог', { сверено: compare.files.length, совпало: same, разошлось: differ },
    { сверено: compare.compared_count, совпало: compare.same_count, разошлось: compare.differing_count },
    okCounts, 'счёт перевыведён из идентификаторов содержимого, а не взят из записи');
  if (!okCounts) fail(4, 'сверка исходников / итог',
    'перевыведено сверено=' + compare.files.length + ' совпало=' + same + ' разошлось=' + differ +
    ', записано сверено=' + compare.compared_count + ' совпало=' + compare.same_count + ' разошлось=' + compare.differing_count);

  // The factor is not touched: the edits of the file being measured lie above the finiteness check.
  const changed = compare.files.filter((f) => !f.same_as_snapshot).map((f) => f.path);
  const measured = '18.CapabilityTraining/LlmIngredientLogicalUnits.cs';
  if (changed.includes(measured)) {
    const diff = git('diff', '--unified=0', '--no-color', DES, RUN, '--', measured).toString('utf8');
    const hunks = diff.split('\n').filter((l) => l.startsWith('@@'));
    let maxNewLine = 0;
    const classes = new Set();
    for (const h of hunks) {
      const m = /\+(\d+)(?:,(\d+))?/.exec(h);
      if (m) maxNewLine = Math.max(maxNewLine, Number(m[1]) + (m[2] === undefined ? 1 : Number(m[2])) - 1);
      const c = /@@[^@]*@@\s*(.*)$/.exec(h);
      if (c && c[1]) classes.add(c[1].trim().slice(0, 70));
    }
    const lines = git('show', RUN + ':' + measured).toString('utf8').split('\n');
    const factorLine = lines.findIndex((l) => l.includes('if (!float.IsFinite(value))')) + 1;
    const ok = factorLine > 0 && maxNewLine > 0 && maxNewLine < factorLine && classes.size === 1;
    note('фактор не тронут правками измеряемого файла',
      { изменённых_мест: hunks.length, самая_поздняя_изменённая_строка: maxNewLine, строка_проверки_конечности: factorLine, окружающих_классов: [...classes] },
      { ожидалось: 'все правки выше строки проверки конечности, в одном классе' }, ok,
      'номера строк взяты из git diff --unified=0 между снимком дизайна и вершиной прогона');
    if (!ok) fail(4, 'фактор не тронут правками измеряемого файла',
      'правки доходят до строки ' + maxNewLine + ', проверка конечности на строке ' + factorLine + ', классов ' + classes.size);
  }
};

// ---------------------------------------------------------------------------
// Control 4 (exit code 5): the answer panel and the subject result.
// ---------------------------------------------------------------------------
const checkPanels = (before, after) => {
  if (!before || !after) { fail(5, 'панель', 'нет одного из файлов'); return; }
  const correct = (rows) => rows.filter((r) => r.greedy_correct).length;
  const okBefore = correct(before.rows) === 2 && before.rows.length === 4;
  note('предметный результат до', correct(before.rows) + ' из ' + before.rows.length, '2 из 4', okBefore,
    'пересчёт верных ответов по полю совпадения с эталоном');
  if (!okBefore) fail(5, 'предметный результат до', 'перевыведено ' + correct(before.rows) + ' из ' + before.rows.length);
  for (const p of after.panels) {
    const ok = correct(p.rows) === 2 && p.rows.length === 4;
    note('предметный результат после / ' + p.arm + '/' + p.case_id, correct(p.rows) + ' из ' + p.rows.length, '2 из 4', ok,
      'пересчёт верных ответов по полю совпадения с эталоном');
    if (!ok) fail(5, 'предметный результат после / ' + p.arm, 'перевыведено ' + correct(p.rows) + ' из ' + p.rows.length);
  }
  // Arms A and B on the finite control must match in every number of the panel.
  if (after.panels.length === 2) {
    const strip = (p) => JSON.stringify(p.rows);
    const ok = strip(after.panels[0]) === strip(after.panels[1]);
    note('панели плеч A и B тождественны', ok ? 'да' : 'нет', 'да', ok,
      'посимвольное сравнение всех строк панели, включая логарифмические вероятности');
    if (!ok) fail(5, 'панели плеч A и B тождественны', 'панели плеч различаются');
  }
  // The training had to shift the numbers: the "after" panel must differ from the "before" one.
  const moved = after.panels.some((p) => p.rows.some((r, i) => r.log_probability_plus !== before.rows[i].log_probability_plus));
  note('обучение сдвинуло панель', moved ? 'да' : 'нет', 'да', moved,
    'сравнение логарифмических вероятностей до и после: нулевой сдвиг означал бы отсутствие обучения');
  if (!moved) fail(5, 'обучение сдвинуло панель', 'панель после обучения не отличается от панели до — это 0 -> 0');
};

// ---------------------------------------------------------------------------
// Control 5 (exit code 6): the checkpoints.
// IMPORTANT: for paths under the large file storage, the tip holds a pointer and not
// the content. Comparing the data with the pointer by the object identifier is meaningless
// by construction; the size and the fingerprint are read FROM the pointer.
// ---------------------------------------------------------------------------
const parseLfsPointer = (text) => {
  if (!/^version https:\/\/git-lfs\.github\.com\/spec\//.test(text)) return null;
  const oid = /\boid sha256:([0-9a-f]{64})\b/.exec(text);
  const size = /\bsize (\d+)\b/.exec(text);
  return oid && size ? { sha256: oid[1], bytes: Number(size[1]) } : null;
};

const checkCheckpoints = () => {
  const roots = ['A-C4-FINITE', 'B-C4-FINITE'];
  const seen = [];
  for (const arm of roots) {
    const file = path.join(DATA, 'checkpoints', arm, 'dpo_policy_step_000001.bin');
    if (!fs.existsSync(file)) { fail(6, 'контрольная точка / ' + arm, 'файла нет на диске: ' + file); continue; }
    const disk = fs.readFileSync(file);
    const diskSha = sha256(disk);
    const origFile = path.join(ORIG, 'checkpoints', arm, 'dpo_policy_step_000001.bin');
    const relToRepo = path.relative(REPO, origFile).split(path.sep).join('/');
    let pointer = null;
    try {
      pointer = parseLfsPointer(git('show', 'HEAD:' + relToRepo).toString('utf8'));
    } catch {
      pointer = null;
    }
    if (pointer) {
      const ok = pointer.bytes === disk.length && pointer.sha256 === diskSha;
      note('контрольная точка / ' + arm + ' (путь под хранилищем больших файлов)',
        { bytes: disk.length, sha256: diskSha.slice(0, 16) },
        { bytes: pointer.bytes, sha256: pointer.sha256.slice(0, 16) }, ok,
        'размер и отпечаток прочитаны ИЗ указателя, а не из идентификатора объекта');
      if (!ok) fail(6, 'контрольная точка / ' + arm,
        'на диске ' + disk.length + ' байт / ' + diskSha + ', указатель обещает ' + pointer.bytes + ' байт / ' + pointer.sha256);
    } else {
      note('контрольная точка / ' + arm, 'указателя в вершине нет', 'сверка по указателю невозможна', true,
        'путь вне хранилища больших файлов либо вне вершины — сверка по указателю пропущена честно');
    }
    seen.push({ arm, bytes: disk.length, sha256: diskSha });
    // The record of the step next to the checkpoint.
    const stepFile = path.join(DATA, 'checkpoints', arm, 'dpo_step_000001.json');
    if (fs.existsSync(stepFile)) {
      let step = null;
      try { step = JSON.parse(fs.readFileSync(stepFile, 'utf8')); } catch (e) { fail(6, 'запись шага / ' + arm, 'не разбирается: ' + e.message); }
      if (step) {
        // The names of the fields are taken from the actual file and not guessed: Step, Loss, RewardMargin.
        const okStep = step.Step === 1 && sameFloat32(step.Loss, 0.7162521) && step.RewardMargin === 0;
        note('запись шага / ' + arm,
          { Step: step.Step, Loss: asFloatText(step.Loss), RewardMargin: step.RewardMargin, Accuracy: step.Accuracy },
          { Step: 1, Loss: 0.7162521, RewardMargin: 0 }, okStep,
          'счётчик шага свежего оптимизатора равен 1, потери и запас предпочтения сверены с записью строки очереди');
        if (!okStep) fail(6, 'запись шага / ' + arm,
          'счётчик шага ' + step.Step + ', потери ' + step.Loss + ', запас ' + step.RewardMargin +
          '; ожидались 1 / 0.7162521 / 0');
        // The training objective must be the one that weighs the contribution by the strength of the vector.
        const okObj = /signal-weighted/.test(String(step.ObjectiveVersion));
        note('цель обучения взвешена силой вектора / ' + arm, step.ObjectiveVersion, 'содержит signal-weighted', okObj,
          'имя версии цели из записи шага: оно связывает силу вклада с настоящим обучением');
        if (!okObj) fail(6, 'цель обучения / ' + arm, 'версия цели ' + step.ObjectiveVersion + ' не содержит signal-weighted');
      }
    }
  }
  if (seen.length === 2) {
    const ok = seen[0].sha256 === seen[1].sha256 && seen[0].bytes === seen[1].bytes;
    note('контрольные точки плеч A и B тождественны',
      { A: seen[0].sha256.slice(0, 16), B: seen[1].sha256.slice(0, 16) }, 'одинаковы', ok,
      'отпечатки фактических данных на диске');
    if (!ok) fail(6, 'контрольные точки плеч A и B тождественны', 'отпечатки плеч различаются');
  }
};

// ---------------------------------------------------------------------------
// Control 6 (exit code 7): the independence of the accepted run from the first one.
// ---------------------------------------------------------------------------
const checkStagingIndependence = (hashes) => {
  const D = path.join(DATA, 'run-01-staging-defect');
  if (!fs.existsSync(D)) { note('первый прогон', 'каталога нет', 'нечего проверять', true, 'первый прогон не сохранён рядом'); return; }
  let defHashes = null, defStatus = null, defArms = null;
  try {
    defHashes = JSON.parse(fs.readFileSync(path.join(D, 'source-hashes.json'), 'utf8'));
    defStatus = JSON.parse(fs.readFileSync(path.join(D, 'status.json'), 'utf8'));
    defArms = JSON.parse(fs.readFileSync(path.join(D, 'arms.json'), 'utf8'));
  } catch (e) { fail(7, 'первый прогон', 'файлы не читаются: ' + e.message); return; }

  // 1. The only divergence of the inventories must be the experiment owner itself.
  const flat = (o) => [
    ...o.sources.map((s) => ['source:' + s.role, s.path, s.sha256, s.bytes]),
    ...((o.inputs || []).map((s) => ['input:' + (s.role || s.name || '?'), s.path, s.sha256, s.bytes])),
  ];
  const A = flat(hashes), B = flat(defHashes);
  const diffs = [];
  for (let i = 0; i < Math.max(A.length, B.length); i += 1) {
    const x = A[i] || [], y = B[i] || [];
    if (x[2] !== y[2] || x[3] !== y[3]) diffs.push(x[0] + ' (' + x[1] + ')');
  }
  const onlyHost = diffs.length === 1 && /experiment_program/.test(diffs[0]);
  note('первый прогон / расхождения описей', { различий: diffs.length, что: diffs }, 'ровно 1, и это хозяин опыта', onlyHost,
    'поэлементная сверка описей исходников и входов двух прогонов');
  if (!onlyHost) fail(7, 'первый прогон / расхождения описей',
    'различий ' + diffs.length + ': ' + diffs.join('; ') + ' — ожидалось ровно одно, сам хозяин опыта');

  // 2. The first run did not spend the training dose.
  const c = defStatus.actual_counts;
  const zero = c.updates_arm_a === 0 && c.updates_arm_b === 0 &&
    c.pair_presentations_to_trainer === 0 && c.training_forwards === 0 && c.training_backwards === 0;
  note('первый прогон / учебная доза', { обновления: c.updates_arm_a + c.updates_arm_b, предъявления: c.pair_presentations_to_trainer, прямые: c.training_forwards, обратные: c.training_backwards }, 'все нули', zero,
    'счётчики первого прогона из его собственного status.json');
  if (!zero) fail(7, 'первый прогон / учебная доза', 'первый прогон израсходовал учебную дозу');

  // 3. The first run left no checkpoints.
  const noCkpt = !fs.existsSync(path.join(D, 'checkpoints'));
  note('первый прогон / контрольные точки', noCkpt ? 'не создавал' : 'создал', 'не создавал', noCkpt,
    'наличие каталога контрольных точек у первого прогона');
  if (!noCkpt) fail(7, 'первый прогон / контрольные точки', 'первый прогон оставил контрольные точки — возможен перенос состояния');

  // 4. Not one of the eight attempts of the first run changed the state.
  const touched = defArms.attempts.filter((a) => a.changed && (a.changed.trainable_weights || a.changed.adapters || a.changed.frozen_weights || a.changed.generator_state));
  note('первый прогон / изменения состояния', touched.length, 0, touched.length === 0,
    'перебор признаков изменения по всем попыткам первого прогона');
  if (touched.length) fail(7, 'первый прогон / изменения состояния', 'состояние менялось в ' + touched.length + ' попытках');

  // 5. Both "before" panels are identical, and each run recorded them with ITS OWN log.
  //    This is exactly what distinguishes a panel computed anew from an inherited file.
  try {
    const hereLog = fs.readFileSync(path.join(DATA, 'run.log'), 'utf8');
    const thereLog = fs.readFileSync(path.join(D, 'run.log'), 'utf8');
    const grab = (t) => t.split('\n').filter((l) => /\] до: /.test(l)).map((l) => l.replace(/^\[[^\]]*\]\s*/, ''));
    const h = grab(hereLog), t = grab(thereLog);
    const stamp = (t2) => (t2.split('\n').find((l) => /\] до: /.test(l)) || '').slice(0, 10);
    const ok = h.length === 4 && t.length === 4 && JSON.stringify(h) === JSON.stringify(t) && stamp(hereLog) !== stamp(thereLog);
    note('первый прогон / панель «до» посчитана каждым прогоном заново',
      { строк_здесь: h.length, строк_там: t.length, метка_здесь: stamp(hereLog), метка_там: stamp(thereLog) },
      'одинаковые числа, разные метки времени', ok,
      'оба журнала содержат собственные строки панели «до» с разным временем: унаследованный файл своей строки журнала не создаёт');
    if (!ok) fail(7, 'первый прогон / панель «до» посчитана заново',
      'строк здесь ' + h.length + ', там ' + t.length + ', совпадение чисел ' + (JSON.stringify(h) === JSON.stringify(t)) + ', метки ' + stamp(hereLog) + ' / ' + stamp(thereLog));
  } catch (e) {
    fail(7, 'первый прогон / панель «до»', 'журналы не читаются: ' + e.message);
  }
};

// ---------------------------------------------------------------------------
// Control 7 (exit code 8): the log and the JSON are consistent.
// ---------------------------------------------------------------------------
const checkLogAgreesWithJson = (before) => {
  if (!before) return;
  let log;
  try { log = fs.readFileSync(path.join(DATA, 'run.log'), 'utf8'); } catch (e) { fail(8, 'журнал', 'не читается: ' + e.message); return; }
  const rows = log.split('\n').filter((l) => /\] до: /.test(l));
  let bad = 0;
  before.rows.forEach((r, i) => {
    const m = /до: (\S+) ответ «(.)», эталон «(.)», совпало (да|нет), логарифмическая вероятность «\+» (-?[\d.]+), «-» (-?[\d.]+)/.exec(rows[i] || '');
    const ok = m && m[1] === r.id && m[2] === r.greedy_text && m[3] === r.gold &&
      (m[4] === 'да') === r.greedy_correct &&
      Math.abs(Number(m[5]) - r.log_probability_plus) < 5e-6 &&
      Math.abs(Number(m[6]) - r.log_probability_minus) < 5e-6;
    if (!ok) { bad += 1; fail(8, 'журнал и JSON / строка ' + r.id, 'журнал и JSON расходятся'); }
  });
  note('журнал и JSON согласованы', (before.rows.length - bad) + ' из ' + before.rows.length, 'все строки', bad === 0,
    'две независимые сериализации одного измерения: журнал (6 знаков) и JSON (полная точность)');
};

// ---------------------------------------------------------------------------
const arms = readJson('arms.json');
const before = readJson('before.json');
const after = readJson('after.json');
const metrics = readJson('metrics.json');
const status = readJson('status.json');
const hashes = readJson('source-hashes.json');
const compare = readJson('source-snapshot-compare.json');

checkVectorSignal(arms);
checkBudget(arms, before, after, metrics, status);
checkSources(hashes, compare);
checkPanels(before, after);
checkCheckpoints();
if (hashes) checkStagingIndependence(hashes);
checkLogAgreesWithJson(before);

const matched = checks.filter((c) => c.matched).length;
const verdict = problems.length === 0 ? 'СОШЛОСЬ' : 'НЕ СОШЛОСЬ';
console.log('ВЕРДИКТ: ' + verdict + '; код выхода ' + worstExit +
  '; перевыведено и сошлось ' + matched + ' из ' + checks.length + ' утверждений');
if (problems.length) {
  console.log('');
  console.log('НАЗВАННЫЕ КОНТРОЛИ, КОТОРЫЕ ОТКЛОНИЛИ ДАННЫЕ:');
  for (const p of problems) console.log('  [код ' + p.exit_code + '] ' + p.control + ': ' + p.text);
}
console.log('');
for (const c of checks) {
  console.log((c.matched ? '  сошлось   ' : '  РАСХОЖД.  ') + c.control +
    '  ->  перевыведено ' + JSON.stringify(c.derived) + ', записано ' + JSON.stringify(c.recorded));
}
if (args.includes('--json')) {
  const out = { verdict, exit_code: worstExit, matched, total: checks.length, data_root: DATA, checks, problems };
  fs.writeFileSync(argOf('--json-out', path.join(process.cwd(), 'rederive-results.json')),
    JSON.stringify(out, null, 2) + '\n', { encoding: 'utf8' });
}
process.exit(worstExit);
