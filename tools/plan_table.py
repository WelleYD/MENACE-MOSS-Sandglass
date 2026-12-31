"""Convert the material slot table between its editable C# and TSV forms.
Copyright (C) 2026 GaoHuan93
SPDX-License-Identifier: GPL-3.0-only
"""
import argparse
import json
from pathlib import Path

PLAN = Path(__file__).resolve().parents[1] / 'src/Host/Source/Plan.cs'
HEADER = 'namespace PCM { internal static class Plan { internal static readonly string[] Lines={'
FOOTER = '}; } }'


def check(rows):
    seen = set()
    if not rows:
        raise ValueError('Empty material plan')
    for number, row in enumerate(rows, 1):
        t = row.split('\t')
        if len(t) != 8 or not all(t) or any(ord(c) < 32 and c != '\t' for c in row):
            raise ValueError(f'Invalid record at row {number}')
        key = (t[0], t[1], int(t[2]))
        if key[2] < 0 or key in seen:
            raise ValueError(f'Invalid or repeated material slot at row {number}')
        seen.add(key)
        if int(t[3]) < 0:
            if t[7] not in ('wreck', 'zero_indices') or t[5:7] != ['KEEP_NATIVE'] * 2:
                raise ValueError(f'Invalid native slot at row {number}')
        elif t[7] not in ('detail', 'shell', 'hull', 'empty'):
            raise ValueError(f'Invalid scope at row {number}')


def encode(rows):
    return HEADER + '\n' + ',\n'.join(json.dumps(row, ensure_ascii=False) for row in rows) + '\n' + FOOTER + '\n'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=('export', 'generate'))
    parser.add_argument('tsv', type=Path)
    parser.add_argument('--output', type=Path, help='New C# file for generate')
    args = parser.parse_args()
    if args.action == 'export':
        if args.output:
            parser.error('Export writes directly to the TSV path')
        text = PLAN.read_bytes().decode('utf-8')
        rows = [json.loads(line.removesuffix(',')) for line in text.splitlines()[1:-1]]
        if encode(rows) != text:
            raise ValueError('Unexpected C# layout, refusing a lossy conversion')
        output = args.tsv
        data = '\r\n'.join(rows)
    else:
        if not args.output:
            parser.error('Generate requires --output')
        rows = args.tsv.read_text(encoding='utf-8-sig').splitlines()
        output = args.output
        data = encode(rows)
    check(rows)
    with output.open('xb') as stream:
        stream.write(data.encode('utf-8'))
    print(f'{len(rows)} slots written to {output}')


if __name__ == '__main__':
    main()
