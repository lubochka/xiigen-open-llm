#!/usr/bin/env python3
"""N61 / LC-REF-CACHE pair summary.

Reporting code only: it reads the saved preparation receipt and the two arm receipts, compares the
states and the post-training evaluations, and writes pair-summary.json. It never calls the model,
never re-runs an arm and never touches the raw files it reads.
"""
import json
from pathlib import Path

root = Path(__file__).resolve().parent / 'results'
out = root / 'pair-summary.json'
if out.exists():
    raise SystemExit('Append-only: pair-summary.json already exists and is preserved.')

preparation = json.loads((root / 'common' / 'preparation.json').read_text(encoding='utf-8'))
arms = {}
for name in ('A', 'B'):
    path = root / name / 'arm-result.json'
    if not path.exists():
        raise SystemExit(f'Arm {name} receipt is missing; the pair summary needs both measured arms.')
    arms[name] = json.loads(path.read_text(encoding='utf-8'))


def scores(arm, phase):
    """Teacher-forced readout of both pinned rows for one phase of one arm."""
    return [
        {
            'id': row['id'],
            'chosenNll': row['score']['ChosenNll'],
            'margin': row['score']['Margin'],
            'correctTokens': row['score']['ChosenCorrectTokens'],
            'denominator': row['score']['ChosenTargetDenominator'],
            'wholeResponseExact': row['score']['TeacherForcedResponseExact'],
            'meanGoldRank': row['score']['ChosenMeanGoldRank'],
        }
        for row in arm['readouts'][phase]
    ]


summary = {
    'experimentId': 'N61-REF-CACHE',
    'status': 'MEASURED_PAIR_SUMMARY',
    'producedBy': 'external reporting script; no model call, no arm re-run',
    'sharedLearnedStart': {
        'learning_qualified': preparation['learning_qualified'],
        'completed_updates': preparation['completed_updates'],
        'acquired_ids': preparation['acquired_ids'],
        'exact_by_id_W0': preparation['exact_by_id_W0'],
        'exact_by_id_S0': preparation['exact_by_id_S0'],
        'failure_reason': preparation['failure_reason'],
        'checkpointReadbackIdentical': preparation['checkpointReadbackIdentical'],
        'preparationCosts': preparation['costs'],
    },
    'arms': {},
}

for name, arm in arms.items():
    summary['arms'][name] = {
        'compiledVariant': arm['compiledVariant'],
        'referenceScoreReuse': arm['referenceScoreReuse'],
        'referenceCache': arm['referenceCache'],
        'budget': arm['budget'],
        'before': scores(arm, 'before'),
        'after': scores(arm, 'after'),
        'evaluateBefore': arm['metrics']['evaluateBefore'],
        'evaluateAfter': arm['metrics']['evaluateAfter'],
        'step1': arm['metrics']['step1'],
        'step2': arm['metrics']['step2'],
        'costs': arm['costs'],
    }

a, b = summary['arms']['A'], summary['arms']['B']


def delta(path, cast=float):
    """One B minus A difference over the same named measurement."""
    node_a, node_b = a, b
    for key in path:
        node_a, node_b = node_a[key], node_b[key]
    return {'a': node_a, 'b': node_b, 'bMinusA': cast(node_b) - cast(node_a)}


summary['differences'] = {
    'referenceForwardCompletedCalls': delta(['costs', 'referenceForwardCompletedCalls'], int),
    'referenceForwardMs': delta(['costs', 'referenceForwardMs']),
    'policyForwardMs': delta(['costs', 'policyForwardMs']),
    'backwardMs': delta(['costs', 'backwardMs']),
    'optimizerMs': delta(['costs', 'optimizerMs']),
    'trainWallMs': delta(['costs', 'trainWallMs']),
    'trainAllocatedBytes': delta(['costs', 'trainAllocatedBytes'], int),
    'peakWorkingSetBytes': delta(['costs', 'peakWorkingSetBytes'], int),
    'optimizerStep': delta(['budget', 'actualOptimizerStep'], int),
}

# Equivalence of the learned result: same pinned rows, same reference, one factor apart.
summary['equivalence'] = {
    'afterTrainingReadouts': [
        {
            'id': rowA['id'],
            'aChosenNll': rowA['chosenNll'],
            'bChosenNll': rowB['chosenNll'],
            'nllDifference': rowB['chosenNll'] - rowA['chosenNll'],
            'aMargin': rowA['margin'],
            'bMargin': rowB['margin'],
            'marginDifference': rowB['margin'] - rowA['margin'],
            'aWholeResponseExact': rowA['wholeResponseExact'],
            'bWholeResponseExact': rowB['wholeResponseExact'],
            'aCorrectTokens': rowA['correctTokens'],
            'bCorrectTokens': rowB['correctTokens'],
        }
        for rowA, rowB in zip(a['after'], b['after'])
    ],
    'evaluateAfterLossDifference': b['evaluateAfter']['Loss'] - a['evaluateAfter']['Loss'],
    'evaluateAfterMarginDifference': b['evaluateAfter']['RewardMargin'] - a['evaluateAfter']['RewardMargin'],
    'note': ('Reuse may only save the repeated reference forward. A difference in the learned result '
             'is a correctness finding, not a resource win, and must not be hidden by a time saving.'),
}

summary['limitation'] = (
    'One A/B pair, one fresh process per arm, no warmup, no repetition, no order swap. The evaluation '
    'runs on the same training pairs, so it is not held-out accuracy. Generate 0, no external teacher. '
    'A stable speedup is not established from a single pair of short runs.'
)

out.write_text(json.dumps(summary, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(out)
