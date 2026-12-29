"""Generate a private PostgreSQL staging script offline. No network or database access."""
import argparse
import hashlib
import json
from pathlib import Path
from zipfile import ZipFile

PINS = {
    'source': '9f2db558613dbb9913908c2639eee532796407146bfcd57b006ab6f6d578599a',
    'bank': '3bf7f09baf42beb7400bc15d11646b55eaf9ee9b9d8d6839f2a89d91e9ac0d1a',
    'catalog': 'f1e2553aafe13783e9a81bdaa5a5af3ac77e47a3ee102e20e543b873c9b50325',
}
COUNTS = dict(Categories=57, EducationalStages=4, LearningTracks=21,
              CurriculumSkills=336, CurriculumDomains=8)


def index(archive, suffix, key, count):
    path, = [name for name in archive.namelist() if name.endswith(suffix)]
    rows = list(map(json.loads, archive.open(path)))
    by_id = {row[key]: row for row in rows}
    if len(rows) != count or len(by_id) != count:
        raise ValueError(f'Unexpected or duplicate IDs in {path}')
    return by_id


def catalog_rows(source, catalog):
    for table, count in COUNTS.items():
        original = index(source, 'public__'+table+'.jsonl', 'Id', count)
        translated = index(catalog, 'integration/'+table+'.nl.jsonl', 'Id', count)
        for key, row in translated.items():
            for field in ('NameAr', 'NameEn', 'DescriptionAr', 'DescriptionEn'):
                if original[key][field] != row[field]:
                    raise ValueError(f'Source mismatch {table}/{key}/{field}')
            yield table, key, False, dict(Name=row['NameNl'], Description=row['DescriptionNl'] or None)


def is_blocked(row):
    return bool(row['hold_register_ids_v007']
                or row['publication_eligibility_v007'] != 'ACTIVATION_PENDING_SIGNOFF'
                or row['problem_id'] == 11671
                or {'ASSET_PLACEHOLDER_BINARY_PENDING', 'TEXT_IN_IMAGE_LOCALIZATION_REQUIRED'}
                .intersection(row['image_localization_flags']))


def problem_rows(source, bank):
    problems = index(source, 'public__Problems.jsonl', 'Id', 6654)
    options = index(source, 'public__QuestionOptions.jsonl', 'Id', 26616)
    translated = index(bank, 'integration/nl_dutch_all.jsonl', 'problem_id', 6654)
    for key, row in translated.items():
        src = problems[key]
        if (row['category_id'], row['stage_id']) != (src['CategoryId'], src['StageId']):
            raise ValueError(f'Mapping mismatch {key}')
        values = {}
        for opt in row['options_nl']:
            oid = opt['option_id']
            original = options.pop(oid)
            if (original['ProblemId'], original['Order'], original['LatexCode'], original['IsCorrect']) != (
                    key, opt['option_order'], opt['latex_code_source'], opt['is_correct']):
                raise ValueError(f'Option mismatch {oid}')
            values[oid] = opt['latex_code_nl']
        if len(values) != 4:
            raise ValueError(f'Option count {key}')
        state = row['publication_eligibility_v007']
        holds = row['hold_register_ids_v007']
        blocked = is_blocked(row)
        yield 'Problems', key, blocked, dict(
            Title=row['title_nl'], Question=row['question_text_nl'],
            Solution=row['detailed_solution_nl'], Options=values,
            Alt=row['visual_assets_nl'], State=state, Holds=holds,
            ImageFlags=row['image_localization_flags'])


def build(source, bank, catalog, output):
    for name, path in [('source',source), ('bank',bank), ('catalog',catalog)]:
        if hashlib.sha256(path.read_bytes()).hexdigest() != PINS[name]:
            raise ValueError(f'Unexpected {name} archive')
    with ZipFile(source) as src, ZipFile(bank) as data, ZipFile(catalog) as labels:
        rows = list(catalog_rows(src, labels)) + list(problem_rows(src, data))
    if sum(row[2] for row in rows) != 1698:
        raise ValueError('Unexpected hold coverage')
    with output.open('x', encoding='utf-8', newline='\n') as out:
        out.write(Path(__file__).with_name('staging.sql').read_text(encoding='utf-8'))
        for kind, key, blocked, payload in rows:
            encoded = json.dumps(payload, ensure_ascii=False).encode().hex()
            out.write(f'{kind}\t{key}\t{blocked}\t{encoded}\n')
        out.write('\\.\n')
        out.write(Path(__file__).with_name('finish.sql').read_text(encoding='utf-8'))


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    for name in (*PINS,'output'):
        p.add_argument(name, type=Path)
    build(**vars(p.parse_args()))
