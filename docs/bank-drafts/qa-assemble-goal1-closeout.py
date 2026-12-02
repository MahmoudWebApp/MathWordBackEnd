#!/usr/bin/env python3
"""Materialize the pinned Goal 1 checkpoints into local-only rehearsal inputs."""
import hashlib
import json
import sys
from pathlib import Path

QUEUE = 'docs/bank-drafts/BANK_GOAL1_CLOSEOUT_QUEUE_20261201.json'
LAST = 'docs/bank-drafts/BANK_GOAL1_CLOSEOUT_P6_02_CHECKPOINT_20261202.json'
LAST_BLOB = '02d07a8f96dce5d7072c7a7926f84e91720f77bd'


def read(root, path, expected):
    raw = (root / path).read_bytes()
    blob = hashlib.sha1(b'blob ' + str(len(raw)).encode() + b'\0' + raw).hexdigest()
    if blob != expected:
        raise ValueError(f'Source drift: {path}')
    return json.loads(raw)


def assemble(root):
    queue = read(root, QUEUE, 'd35545654ab97959b37b30ab9934110847d3e5e2')
    path, blob = LAST, LAST_BLOB
    chain = []
    for batch in reversed(queue['batches']):
        checkpoint = read(root, path, blob)
        if checkpoint['batch'] != batch['id'] or checkpoint['sourceQueueBlob'] != 'd35545654ab97959b37b30ab9934110847d3e5e2':
            raise ValueError(f'Checkpoint mismatch: {path}')
        req = checkpoint.get('candidateRequest', checkpoint.get('offlineReviewPayload'))
        if req['Confirm'] is not False or [r['ContentKey'] for r in req['Items']] != batch['keys']:
            raise ValueError(f'Unexpected request: {path}')
        chain.append((checkpoint, req))
        prev = checkpoint.get('previousCheckpoint')
        if prev:
            path, blob = prev['path'], prev['blob']
    requests, items, omissions, scenes, holds, notation = {}, {}, {}, [], [], []
    for cp, request in reversed(chain):
        requests[cp['batch']] = request
        for item in request['Items']:
            key = item['ContentKey']
            if key in items or len(item['Content']['Options']) != 4:
                raise ValueError(f'Invalid item: {key}')
            items[key] = item
        omissions.update({r['key']: r['omittedFields'] for r in cp.get('proposedOmissionReviews', [])})
        scenes.extend(cp.get('questionFixtures', []))
        holds.extend(cp.get('solutionHolds', cp.get('solutionOnlyHolds', [])))
        notation.extend(cp.get('notationCandidateReplacements', []))
    for edit in notation:
        for change in edit['changes']:
            field = change['field'].split('.')
            parent = items[edit['key']]
            for part in field[:-1]:
                parent = parent[part]
            if parent[field[-1]] not in (change['before'], change['after']):
                raise ValueError(f'Notation conflict: {edit["key"]}')
            parent[field[-1]] = change['after']
    if (len(items), len(omissions), len(notation)) != (254, 156, 2):
        raise ValueError('Incomplete closeout payloads')
    if len({r['draftKey'] for r in scenes}) != len(scenes) or len(scenes) != 61:
        raise ValueError('Incomplete question fixtures')
    if len({r['draftKey'] for r in holds}) != 38 or any('scene' in r for r in holds):
        raise ValueError('Solution pointer integrity')
    if any(r['visibility'] != 'QUESTION_GIVENS_CANDIDATE' or not r['fixtureOnly'] for r in scenes):
        raise ValueError('Invalid question scene visibility')
    fixtures = [{'Key': k, 'Content': r['Content'], 'ExpectedOmissions': omissions.get(k, [])}
                for k, r in items.items()]
    return requests, fixtures, {'approved': [], 'questionFixtures': scenes, 'solutionHolds': holds}


def main():
    root, output = map(Path, sys.argv[1:])
    requests, fixtures, visuals = assemble(root)
    output.mkdir(exist_ok=False)
    for name, value in {**requests, 'fixtures': fixtures, 'visuals': visuals}.items():
        (output / (name + '.json')).write_text(json.dumps(value, ensure_ascii=False), encoding='utf-8')
    print(f'{len(requests)} requests, {len(fixtures)} fixtures, 61 question scenes, 38 detached solution references')


if __name__ == '__main__':
    main()
