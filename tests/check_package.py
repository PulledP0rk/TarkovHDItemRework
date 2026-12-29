"""Check the built mod against the source assets. No third-party dependencies."""

import json
import sys
from filecmp import cmp
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def check(package):
    if not (package / 'TarkovHDRework.dll').is_file():
        raise ValueError('Missing TarkovHDRework.dll')

    for name in ('bundles.json', 'db/items.json', 'db/assetReplacements.json',
                 'Licence.txt', 'license.md', 'disclaimer.pdf'):
        if not (package / name).is_file() or not cmp(ROOT / name, package / name, shallow=False):
            raise ValueError(f'Missing or changed {name}')

    manifest = json.loads((package / 'bundles.json').read_text())['manifest']
    keys = {entry['key'] for entry in manifest}
    items = json.loads((package / 'db/items.json').read_text())
    replacements = json.loads((package / 'db/assetReplacements.json').read_text())
    ids = {items[name] for name in replacements}
    if len(manifest) != 43 or len(keys) != 43 or len(replacements) != 43 or len(ids) != 43:
        raise ValueError('Expected 43 distinct manifest keys, replacement names, and item IDs')
    if set(replacements.values()) != keys:
        raise ValueError('Replacement paths do not match the manifest')

    bundles = package / 'bundles'
    for source in sorted((ROOT / 'bundles').rglob('*.bundle')):
        path = source.relative_to(ROOT / 'bundles')
        if not (bundles / path).is_file() or not cmp(source, bundles / path, shallow=False):
            raise ValueError(f'Missing or changed bundle: {path}')
        if path.as_posix() not in keys:
            print(f'Unlisted upstream bundle (not served): {path.as_posix()}')
    for key in sorted(keys):
        if not (ROOT / 'bundles' / key).is_file():
            raise ValueError(f'Manifest refers to missing source bundle: {key}')

    if any(path.name.startswith(('SPTarkov.', 'SPTushonka.')) for path in package.rglob('*.dll')):
        raise ValueError('Package contains an SPT platform DLL')


if __name__ == '__main__':
    try:
        check(Path(sys.argv[1]))
    except (IndexError, KeyError, ValueError, OSError) as error:
        sys.exit(f'Package check failed: {error}')
    print('Package check passed: 43 mapped bundles, assets and notices unchanged')
