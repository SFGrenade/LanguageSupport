#!/usr/bin/env python3
"""Check that a migrated bundle changes only its TMP MonoScript namespace."""
import argparse
import hashlib
from pathlib import Path
import UnityPy


def inventory(path):
    env = UnityPy.load(str(path))
    result = {}
    for obj in env.objects:
        key = (obj.assets_file.name, obj.path_id, obj.type.name)
        if obj.type.name == 'MonoScript':
            result[key] = obj.read_typetree()
        else:
            result[key] = hashlib.sha256(obj.get_raw_data()).hexdigest()
    return result


def verify(source, migrated):
    before, after = inventory(source), inventory(migrated)
    if before.keys() != after.keys():
        raise ValueError('Object inventory changed')
    changed = 0
    for key, value in before.items():
        if key[2] == 'MonoScript':
            expected = dict(value)
            if expected['m_Namespace'] != 'TMPro':
                raise ValueError('Unexpected source namespace')
            expected['m_Namespace'] = 'TMProOld'
            if after[key] != expected:
                raise ValueError('Unexpected script metadata change')
            changed += 1
        elif after[key] != value:
            raise ValueError(f'Asset payload changed: {key}')
    if changed != 1:
        raise ValueError(f'Expected one migrated script, found {changed}')
    print(f'PASS: {len(before)} objects; only the TMP script namespace changed')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('migrated', type=Path)
    args = parser.parse_args()
    verify(args.source, args.migrated)
