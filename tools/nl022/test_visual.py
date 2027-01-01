"""Run python tools/nl022/test_visual.py path/to/v018.zip"""
from build import PINS, is_blocked
import hashlib
import json
import sys
from pathlib import Path
from zipfile import ZipFile

bank = Path(sys.argv[1])
if hashlib.sha256(bank.read_bytes()).hexdigest() != PINS['bank']:
    raise ValueError('Unexpected bank')
with ZipFile(bank) as z:
    rows = list(map(json.loads, z.open('integration/nl_dutch_all.jsonl')))
original = {r['problem_id'] for r in rows if r['hold_register_ids_v007']
            or r['publication_eligibility_v007'] != 'ACTIVATION_PENDING_SIGNOFF'}
current = {r['problem_id'] for r in rows if is_blocked(r)}
extra = {825, 1570, 1690, 1955, 2573, 2654, 3234, 3266, 7313, 7766, 7773,
         7787, 7830, 8032, 8065, 8075, 8189, 8398, 8539, 9624, 9789, 10620,
         10660, 10678, 10735, 11310, 11559, 11626, 11633, 11671, 11679,
         11705, 11743, 11817, 11866, 11984, 11993, 12172}
if len(original) != 1660 or current != original | extra or len(current) != 1698:
    raise ValueError('Unexpected hold set')
print('PASS: 6654 problems, 1660 original + 38 visual holds, 4956 pending')
print('Additional IDs:', sorted(current - original))
