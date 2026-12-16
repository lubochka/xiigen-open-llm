#!/usr/bin/env python3
"""N60-E1 pair summary from the two saved arm receipts.

Reporting code only: it reads A/arm-result.json and B/arm-result.json, joins the pre-set gold that is
already stored in each receipt, and writes pair-summary.json. No arm is re-run, no model is created,
no training happens here. This script replaces the host's built-in summary step, which failed after
both arms had been saved because it looked up camelCase JSON names while the host records serialise
their properties in PascalCase (KeyNotFoundException in Program.WritePairSummary).
"""
import json
from pathlib import Path

root = Path(__file__).resolve().parent
out = root / 'pair-summary.json'
if out.exists():
    raise SystemExit('Append-only: pair-summary.json already exists and is preserved.')

arms = {name: json.loads((root / name / 'arm-result.json').read_text(encoding='utf-8')) for name in ('A', 'B')}


def panel(arm, phase):
    rows = [r for r in arm['verifyRecords'] if r['Phase'] == phase]
    return {
        'rows': len(rows),
        'correct': sum(1 for r in rows if r['CorrectVerdict']),
        'falseReject': sum(1 for r in rows if r['FalseReject']),
        'falseAccept': sum(1 for r in rows if r['FalseAccept']),
        'verdicts': [
            {'id': r['Id'], 'gold': r['GoldPass'], 'pass': r['Pass'], 'score': r['Score'], 'issues': r['Issues']}
            for r in rows
        ],
    }


def interval(arm, name):
    row = next(i for i in arm['intervals'] if i['Name'] == name)
    return {
        'wallMs': row['WallMs'],
        'cpuMs': row['CpuMs'],
        'allocatedBytes': row['AllocatedBytes'],
        'gen0': row['Gen0Collections'],
        'gen1': row['Gen1Collections'],
        'gen2': row['Gen2Collections'],
        'managedLiveBytesAfter': row['ManagedLiveBytesAfter'],
    }


names = ('prepare_parse_and_machine', 'export_state_before', 'verify_panel_before', 'build_batch',
         'train_structured_batch', 'export_state_after', 'verify_panel_after', 'save_files')

summary = {
    'experimentId': 'N60-E1-VERIFIER-ADMISSION',
    'status': 'MEASURED_PAIR_SUMMARY',
    'producedBy': 'external reporting script after the host summary step failed; both arm receipts are untouched',
    'arms': {},
}

for name, arm in arms.items():
    summary['arms'][name] = {
        'before': panel(arm, 'before'),
        'after': panel(arm, 'after'),
        'projectedRowIds': [r['ExampleId'] for r in arm['projectedRows']],
        'missingRows': arm['missingRows'],
        'unitLessons': arm['counterTotals'],
        'perUnit': arm['counters'],
        'nativeTrainResult': arm['nativeTrainResult'],
        'stateBytesBefore': arm['stateBytesBefore'],
        'stateBytesAfter': arm['stateBytesAfter'],
        'learnedStateChanged': arm['learnedStateChanged'],
        'readMutationDetected': arm['readMutationDetected'],
        'intervals': {n: interval(arm, n) for n in names},
        'wholeProcessPeakWorkingSetBytes': arm['wholeProcessPeakWorkingSetBytes'],
    }

a, b = summary['arms']['A'], summary['arms']['B']
summary['differences'] = {
    'correctAfter': b['after']['correct'] - a['after']['correct'],
    'falseRejectAfter': b['after']['falseReject'] - a['after']['falseReject'],
    'falseAcceptAfter': b['after']['falseAccept'] - a['after']['falseAccept'],
    'unitLessonsAttempted': b['unitLessons']['attempted'] - a['unitLessons']['attempted'],
    'verifierLessons': b['unitLessons']['verifierAttempted'] - a['unitLessons']['verifierAttempted'],
    'stateBytesAfter': b['stateBytesAfter'] - a['stateBytesAfter'],
    'trainWallMs': b['intervals']['train_structured_batch']['wallMs'] - a['intervals']['train_structured_batch']['wallMs'],
    'trainCpuMs': b['intervals']['train_structured_batch']['cpuMs'] - a['intervals']['train_structured_batch']['cpuMs'],
    'trainAllocatedBytes': b['intervals']['train_structured_batch']['allocatedBytes'] - a['intervals']['train_structured_batch']['allocatedBytes'],
    'buildBatchWallMs': b['intervals']['build_batch']['wallMs'] - a['intervals']['build_batch']['wallMs'],
    'buildBatchAllocatedBytes': b['intervals']['build_batch']['allocatedBytes'] - a['intervals']['build_batch']['allocatedBytes'],
    'peakWorkingSetBytes': b['wholeProcessPeakWorkingSetBytes'] - a['wholeProcessPeakWorkingSetBytes'],
}
summary['nativeFieldMeaning'] = {
    'CpuMs': 'native LearningBatchResult.CpuMs is an elapsed TickCount difference, not processor time',
    'PeakRamMb': 'native LearningBatchResult.PeakRamMb is an integer managed-heap snapshot, not a process peak',
    'AccuracyAfter': 'native AccuracyAfter is coverage of the three required unit ids, not answer quality',
    'PromotedUnitIds': 'native PromotedUnitIds lists touched unit ids; nothing is published',
}
summary['limitation'] = ('One A/B, one fresh process per arm, no warmup, no repetition, no order swap. '
                         'A stable speedup is not established and full translation is not evaluated.')

out.write_text(json.dumps(summary, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(out)
