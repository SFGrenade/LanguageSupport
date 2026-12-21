# Compatibility test notes

Tested on 21 December 2026 against upstream `a37a712e7a4b7476bab3e4152ecf3ffc0c65e2eb`.

## Builds

- Hollow Knight 1.5.12620 Windows references with Modding API v78, SFCore 1.5.16.2 and WavLib: Release build passed.
- Legacy Linux references and Modding API v77: Release build passed using the original font bundle. This was a compilation check, not a legacy runtime test.
- `verify_font_bundle.py`: all 129 serialized objects retained. The only changed payload is the MonoScript namespace (`TMPro` → `TMProOld`). The resource committed under `Resources/` is unchanged.

The existing unused `_atlas` field produces the same compiler warning in both builds.

## Isolated runtime test

Windows game build 1.5.12620 (Steam build 22529139, Unity 6000.0.61f1), Wine 11 / WineD3D on Linux with a private Xorg dummy display. The regular Steam installation and user profiles were hidden from the test process; only the private test directory was writable.

- Restored the saved custom language before the test performed any language switches.
- Switched between built-in EN/FR and custom NL/NO packs, with successful text lookups in each. NL was a temporary compatibility fixture, not a published translation.
- Loaded the bundled font as `TMProOld.TMP_FontAsset`, including all 42 font assets in the fallback graph.
- Checked Latin diacritics, Turkish and Czech characters, Greek, Cyrillic, Chinese and Japanese sample glyphs. Visually inspected their rendering in a temporary TextMeshPro sample.
- Called the actual `ChangeFontByLanguage.SetFont()` hook and verified that it applied the migrated font.
- Saved the NL fixture language on exit and restarted to check restoration before any test-induced language switch.

No translated text, language-specific menu override, generated font bundle, game assembly or test-game copy is included in this change. Native Linux/macOS runtime rendering was not tested.

## Legacy language-name compatibility

The parser checks cover creation of the missing `LANG_CURRENT` alias, preservation of the legacy key and other values, repeated loading, existing names (including an explicitly empty name), missing language-specific names, invalid XML and prohibited DTDs. The shim is used only for custom `MainMenu` sheets on Unity 6 and never writes language files.

Validation of the compatibility shim: 13 parser checks passed. The isolated game loaded an NL fixture containing only `LANG_NL` and resolved `LANG_CURRENT` to the legacy name. An SV fixture containing both entries retained its explicit `LANG_CURRENT`. Both files remained byte-for-byte unchanged. The complete Norwegian pack still matched all 4,092 runtime lookups. Added aliases are placed on their own line for the game's language reader.

The final Unity 6 runtime check also confirmed the Norwegian settings heading and language name visually. The font hook explicitly assigns the migrated font material on Unity 6 so existing text objects cannot retain a material preset for an old atlas. All 4,092 Norwegian lookups and both legacy-name fixtures passed with this build.
