#!/usr/bin/env python
# Brings text evidence to a fit form: one line feed
# character, without a byte order mark, without trailing spaces.
#
# Why not a shell one-liner: the writing tool in this environment puts
# a carriage return, and external line-by-line edits themselves returned it back
# when writing in text mode. Here the write is binary, so the result
# is deterministic.
#
# We do not touch the attempt receipts and the binary outputs: a carriage return in a receipt
# is normal behaviour of the product.
import pathlib, sys

root = pathlib.Path(sys.argv[1])
exts = {'.md', '.json', '.txt', '.sh', '.log', '.cs', '.csproj', '.ps1', '.py'}
changed = 0
for p in sorted(root.rglob('*')):
    if not p.is_file() or p.suffix not in exts:
        continue
    raw = p.read_bytes()
    fixed = raw
    if fixed.startswith(b'\xef\xbb\xbf'):
        fixed = fixed[3:]
    fixed = fixed.replace(b'\r\n', b'\n').replace(b'\r', b'\n')
    fixed = b'\n'.join(line.rstrip(b' \t') for line in fixed.split(b'\n'))
    if fixed and not fixed.endswith(b'\n'):
        fixed += b'\n'
    if fixed != raw:
        p.write_bytes(fixed)
        changed += 1
print('нормализовано файлов: %d' % changed)
