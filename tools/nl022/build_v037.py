"""Build the v037 staging input for the existing mathsuper_nl contract, offline."""
import argparse
import csv
import hashlib
import io
import json
import struct
from pathlib import Path
from zipfile import ZipFile

from build import PINS, catalog_rows, index, is_blocked

FINAL_PIN = '839917012454aa250540ba32d7b4250b320243f9f0c74fa4d7a6c3933f15c6bc'
ASSETS_PIN = '1c22770a9238ed8f8b77ab4012e79455f680a5c40fa16462870511ac4e38f4c7'
ROOT = Path(__file__).parent


def require(condition, message):
    if not condition:
        raise ValueError(message)


def csv_rows(archive, path):
    with archive.open(path) as stream:
        return list(csv.DictReader(io.TextIOWrapper(stream, encoding='utf-8-sig')))


def sha(data):
    return hashlib.sha256(data).hexdigest()


def md5(value):
    return hashlib.md5((value or '').encode('utf-8')).hexdigest()


def source_fingerprint(problem, options):
    fields = ['TitleAr', 'TitleEn', 'QuestionTextAr', 'QuestionTextEn',
              'DetailedSolutionAr', 'DetailedSolutionEn']
    option_part = ','.join(f"{o['Order']}:{md5(o['LatexCode'])}:{int(o['IsCorrect'])}"
                           for o in sorted(options, key=lambda o: (o['Order'], o['Id'])))
    return md5(':'.join([*(md5(problem[f]) for f in fields), option_part]))


def localized_fingerprint(row):
    obj = {k: row[k] for k in ('problem_id', 'title_nl', 'question_text_nl', 'detailed_solution_nl')}
    obj['options_nl'] = [{k: o[k] for k in ('option_id', 'option_order', 'is_correct', 'latex_code_nl')}
                         for o in row['options_nl']]
    obj['alt_texts_nl'] = [{k: a[k] for k in ('scope', 'locale_ref', 'alt_text_nl')}
                           for a in row['visual_assets_nl']]
    return sha(json.dumps(obj, sort_keys=True, separators=(',', ':'), ensure_ascii=False).encode())


def png(data, width, height, digest):
    require(33 <= len(data) <= 128000 and 1 <= width <= 2048 and 1 <= height <= 2048
            and data[:8] == b'\x89PNG\r\n\x1a\n' and data[12:16] == b'IHDR'
            and struct.unpack('>II', data[16:24]) == (width, height) and sha(data) == digest,
            'Invalid or oversized visual')


def visual_rows(source, final, assets):
    import base64

    path, = [name for name in source.namelist() if name.endswith('public__ProblemVisualAssets.jsonl')]
    originals = list(map(json.loads, source.open(path)))
    by_key = {(a['ProblemId'], a['Scope'], a['Locale']): a for a in originals}
    require(len(originals) == len(by_key) == 11044, 'Source visual inventory mismatch')
    exported = {}
    files = {name.replace('\\', '/'): name for name in assets.namelist()}
    for a in csv_rows(assets, 'ASSET_MANIFEST.csv'):
        key = (int(a['problem_id']), a['scope'], a['locale_ref'])
        src = by_key[key]
        require(key not in exported and
                (src['Sha256'], src['ContentFingerprint'], src['Width'], src['Height']) ==
                (a['sha256'], a['content_fingerprint'], int(a['width']), int(a['height'])),
                f'Source visual mismatch {key}')
        png(assets.read(files[a['path']]), src['Width'], src['Height'], src['Sha256'])
        exported[key] = src
    require(len(exported) == 836, 'Unexpected source export coverage')
    result = {}
    for localized, path in [(True, 'DUTCH_IMAGE_MANIFEST.csv'), (False, 'REUSABLE_IMAGE_REGISTER.csv')]:
        rows = csv_rows(final, path)
        require(len(rows) == (217 if localized else 201), 'Unexpected visual inventory')
        for r in rows:
            pid, scope = int(r['problem_id']), r['scope']
            key = (pid, scope)
            ar, en = (exported[pid, scope, lang] for lang in ('ar', 'en'))
            width, height = int(r['width']), int(r['height'])
            require(key not in result and scope in ('question', 'solution')
                    and ar['ContentFingerprint'] == en['ContentFingerprint'], f'Visual conflict {key}')
            if localized:
                require(r['locale_ref'] == 'nl' and r['localization_status'] == 'LOCALIZED_NL_PRODUCED'
                        and r['png_decode_verified'] == 'True', f'Unverified visual {key}')
                data = final.read(r['file_path'])
                png(data, width, height, r['sha256'])
                require(len(data) == int(r['size_bytes']), f'PNG size mismatch {key}')
                encoded = base64.b64encode(data).decode('ascii')
            else:
                require(r['nl_suitability_verified'] == 'True' and r['ar_en_identical_sha256'] == 'True'
                        and (ar['Sha256'], ar['Width'], ar['Height']) ==
                            (en['Sha256'], en['Width'], en['Height']) ==
                            (r['sha256'], width, height), f'Non-neutral visual {key}')
                encoded = None
            result[key] = dict(SourceArSha256=ar['Sha256'], SourceEnSha256=en['Sha256'],
                               Sha256=r['sha256'], Width=width, Height=height, PngBase64=encoded)
    require(set(exported) == {(pid, scope, lang) for pid, scope in result for lang in ('ar', 'en')},
            'Visual reference coverage mismatch')
    return result, by_key


def final_rows(source, original, final, assets):
    problems = index(source, 'public__Problems.jsonl', 'Id', 6654)
    options = index(source, 'public__QuestionOptions.jsonl', 'Id', 26616)
    prior = index(original, 'integration/nl_dutch_all.jsonl', 'problem_id', 6654)
    current = index(final, 'content/nl_dutch_final_v037.jsonl', 'problem_id', 6654)
    require(problems.keys() == prior.keys() == current.keys(), 'Problem ID mismatch')
    statuses = {int(r['problem_id']): r for r in csv_rows(final, 'FINAL_PROBLEM_STATUS_REGISTER.csv')}
    require(statuses.keys() == current.keys(), 'Status coverage mismatch')
    visual, source_alt = visual_rows(source, final, assets)
    for pid, row in current.items():
        old, src, status = prior[pid], problems[pid], statuses[pid]
        for field in ('stage_id', 'category_id', 'hold_register_ids_v007', 'publication_eligibility_v007',
                      'translation_eligible_v007', 'image_localization_flags'):
            require(row[field] == old[field], f'Immutable field mismatch {pid}/{field}')
        require((row['stage_id'], row['category_id']) == (src['StageId'], src['CategoryId']),
                f'Problem mapping mismatch {pid}')
        require(len(row['options_nl']) == 4 and len(old['options_nl']) == 4, f'Option count {pid}')
        values, source_options = {}, []
        for o, before in zip(row['options_nl'], old['options_nl']):
            oid = o['option_id']
            orig = options.pop(oid)
            require(all(o[k] == before[k] for k in ('option_id', 'option_order', 'is_correct', 'latex_code_source'))
                    and (orig['ProblemId'], orig['Order'], orig['IsCorrect'], orig['LatexCode']) ==
                    (pid, o['option_order'], o['is_correct'], o['latex_code_source']),
                    f'Option identity mismatch {oid}')
            values[oid] = o['latex_code_nl']
            source_options.append(orig)
        require(len(values) == 4 and sum(o['IsCorrect'] for o in source_options) == 1, f'Option key mismatch {pid}')
        fingerprint = source_fingerprint(src, source_options)
        require(localized_fingerprint(row) == row['content_fingerprint_nl_v037'] ==
                status['content_fingerprint_nl_v037'], f'Localization fingerprint mismatch {pid}')
        alternates = row['visual_assets_nl']
        require(len(alternates) == len(old['visual_assets_nl']), f'Alt count mismatch {pid}')
        for a, before in zip(alternates, old['visual_assets_nl']):
            key = (pid, a['scope'], a['locale_ref'])
            source_a = source_alt.pop(key)
            require(all(a[k] == before[k] for k in ('scope', 'locale_ref', 'alt_text_source'))
                    and source_a['AltText'] == a['alt_text_source']
                    and source_a['ContentFingerprint'] == fingerprint
                    and 0 < len(a['alt_text_nl'].strip()) <= 500, f'Alt mismatch {key}')
        visuals = {scope: visual.pop((pid, scope)) for scope in ('question', 'solution')
                   if (pid, scope) in visual}
        blocked = is_blocked(old) or status['source_review_required'] == 'True'
        yield 'Problems', pid, blocked, dict(
            Title=row['title_nl'], Question=row['question_text_nl'], Solution=row['detailed_solution_nl'],
            Options=values, Alt=alternates, State=row['publication_eligibility_v007'],
            Holds=row['hold_register_ids_v007'], ImageFlags=row['image_localization_flags'],
            StageId=row['stage_id'], CategoryId=row['category_id'],
            SourceFingerprint=fingerprint, LocalizedFingerprint=row['content_fingerprint_nl_v037'],
            Visuals=visuals)
    require(not options and not source_alt and not visual, 'Unmatched source references')


def build(source, bank, catalog, final, assets, output):
    for path, digest in [(source, PINS['source']), (bank, PINS['bank']), (catalog, PINS['catalog']),
                         (final, FINAL_PIN), (assets, ASSETS_PIN)]:
        require(sha(path.read_bytes()) == digest, f'Unexpected archive: {path.name}')
    with ZipFile(source) as s, ZipFile(bank) as b, ZipFile(catalog) as c, ZipFile(final) as f, ZipFile(assets) as a:
        rows = list(catalog_rows(s, c)) + list(final_rows(s, b, f, a))
    require(len(rows) == 7080 and sum(row[2] for row in rows) == 1707, 'Unexpected staging totals')
    with output.open('x', encoding='utf-8', newline='\n') as out:
        out.write((ROOT / 'staging.sql').read_text(encoding='utf-8').rstrip() + '\n')
        for kind, key, blocked, payload in rows:
            encoded = json.dumps(payload, ensure_ascii=False).encode().hex()
            out.write(f'{kind}\t{key}\t{blocked}\t{encoded}\n')
        out.write('\\.\n')
        out.write((ROOT / 'finish_v037.sql').read_text(encoding='utf-8'))
    print('PASS: 7080 rows; 6654 problems; 26616 options; 11044 alts; 418 visual scopes; 1707 blocked')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('source', 'bank', 'catalog', 'final', 'assets', 'output'):
        parser.add_argument(name, type=Path)
    build(**vars(parser.parse_args()))
