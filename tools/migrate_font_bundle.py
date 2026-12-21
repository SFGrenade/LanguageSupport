#!/usr/bin/env python3
"""Retarget the bundled legacy TMP font to Hollow Knight 1.5.12620.

Only MonoScript namespace metadata changes. The original resource is untouched.
"""
import argparse
from pathlib import Path
import UnityPy


def migrate(source: Path, output: Path):
    if source.resolve() == output.resolve():
        raise ValueError('Source and output must be different files')
    env = UnityPy.load(str(source))
    scripts = [obj for obj in env.objects if obj.type.name == 'MonoScript']
    if len(scripts) != 1:
        raise ValueError(f'Expected one font script, found {len(scripts)}')
    script = scripts[0].read()
    if (script.m_ClassName, script.m_Namespace, script.m_AssemblyName) != (
        'TMP_FontAsset', 'TMPro', 'Assembly-CSharp.dll'
    ):
        raise ValueError('Unexpected font script metadata')
    script.m_Namespace = 'TMProOld'
    script.save()
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_bytes(env.file.save(packer='lz4'))
    print(f'Migrated font namespace: {output}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    migrate(args.source, args.output)
