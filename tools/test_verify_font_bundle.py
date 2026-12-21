#!/usr/bin/env python3
"""Exercise font verification without writing or loading a full font bundle."""
import unittest
from types import SimpleNamespace
from unittest.mock import patch

from UnityPy.streams import EndianBinaryReader
from verify_font_bundle import verify


def bundle(namespace, resources):
    script = SimpleNamespace(
        assets_file=SimpleNamespace(name='fonts'),
        path_id=1,
        type=SimpleNamespace(name='MonoScript'),
        read_typetree=lambda: {
            'm_ClassName': 'TMP_FontAsset',
            'm_Namespace': namespace,
            'm_AssemblyName': 'Assembly-CSharp.dll'
        }
    )
    return SimpleNamespace(
        objects=[script],
        file=SimpleNamespace(files={
            name: EndianBinaryReader(data) for name, data in resources.items()
        })
    )


class FontBundleVerificationTests(unittest.TestCase):
    def check_resources(self, original, migrated):
        with patch('verify_font_bundle.UnityPy.load', side_effect=[
            bundle('TMPro', original), bundle('TMProOld', migrated)
        ]):
            verify('original', 'migrated')

    def test_preserved_streamed_texture_passes(self):
        resources = {'fonts.resS': b'atlas pixels'}
        self.check_resources(resources, resources)

    def test_changed_streamed_texture_is_rejected(self):
        with self.assertRaisesRegex(ValueError, 'Streamed resource'):
            self.check_resources({'fonts.resS': b'atlas pixels'},
                                 {'fonts.resS': b'Atlas pixels'})

    def test_removed_streamed_texture_is_rejected(self):
        with self.assertRaisesRegex(ValueError, 'Streamed resource'):
            self.check_resources({'fonts.resS': b'atlas pixels'}, {})

    def test_added_streamed_texture_is_rejected(self):
        with self.assertRaisesRegex(ValueError, 'Streamed resource'):
            self.check_resources({}, {'fonts.resS': b'atlas pixels'})


if __name__ == '__main__':
    unittest.main()
