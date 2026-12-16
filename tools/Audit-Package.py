"""Verify release files, embedded payload bytes, source inventory and exclusions."""
from pathlib import Path
from zipfile import ZipFile
import csv
import hashlib
import io
import json
import re
import struct
import sys

from source_files import listed

root = Path(__file__).resolve().parents[1]
version = (root / 'version.txt').read_text(encoding='utf-8-sig').strip()
prefix = 'Xiaomi-LocalPerformance-' + version
bootstrap_sha = 'AA0D34BC63AE42C4F6164C2EE6ECFDF573004A2D073234EF23394A8D8ADA2577'


def require(condition, name):
    if not condition:
        raise ValueError(name)


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def unpack_resource(image, marker, expected):
    # Roslyn embeds these resources as length-prefixed blobs.
    offset = -1
    while True:
        offset = image.find(marker, offset + 1)
        if offset < 0:
            break
        if offset < 4:
            continue
        size = struct.unpack_from('<I', image, offset - 4)[0]
        if len(marker) <= size <= len(image) - offset:
            content = image[offset:offset + size]
            if digest(content) == expected:
                return content
    raise ValueError('Embedded resource does not match ' + expected)


def checked(path):
    data = path.read_bytes()
    sig = path.with_name(path.name + '.sha256').read_text(encoding='utf-8-sig')
    require(sig.split() == [digest(data), path.name], 'Sidecar mismatch: ' + path.name)
    return data


def main(source):
    require(re.fullmatch(r'V2\.\d+\.\d+\.0',version), 'Stable version required')
    require(source.name == prefix + '-Source.zip', 'Wrong archive')
    inputs = listed(root)
    meta = json.loads((root / 'catalog/local-components.json').read_text('utf-8-sig'))
    vendors = {r['sha256'].upper() for r in meta['files']}
    table = list(csv.DictReader((root / 'docs/COMPONENTS.csv').read_text('utf-8-sig').splitlines()))
    require(len(meta['files']) == len(table) == 103, 'Unexpected local file count')
    require(sum(item['signature'] is True for item in meta['files']) == 12, 'Unexpected trust profile')
    for file, row in zip(meta['files'], table):
        require(all(file[k] == row[k] for k in ('area', 'name', 'sha256')) and int(row['bytes']) == file['length'], 'Inventory mismatch')
    with ZipFile(io.BytesIO(checked(source))) as z:
        require(z.namelist() == inputs, 'Source archive inventory mismatch')
        for name in inputs:
            data = z.read(name)
            require(data == (root / name).read_bytes() and digest(data) not in vendors, name)
            require(not data.startswith(b'MZ'), 'Executable in source: ' + name)
    executable = source.with_name(prefix + '-Setup.exe')
    image = checked(executable)
    require(image.startswith(b'MZ'), 'Not a PE installer')
    payload_sha = digest((root / 'artifacts/CandidatePayload.zip').read_bytes())
    payload = unpack_resource(image, b'PK\x03\x04', payload_sha)
    unpack_resource(image, b'MZ', bootstrap_sha)
    expected = {f: root / 'build' / f for f in (
        'LocalPerformance.exe', 'NativeBridge.dll', 'App.ico', 'Microsoft.Web.WebView2.Core.dll',
        'Microsoft.Web.WebView2.Wpf.dll', 'WebView2Loader.dll')}
    allowed = {'version.txt','catalog/local-components.json','catalog/notebooks.json',
               'README.md','README.zh-CN.md','THIRD_PARTY_NOTICES.md','THIRD_PARTY_NOTICES.zh-CN.md',
               'CHANGELOG.md','CHANGELOG.zh-CN.md'}
    for f in inputs:
        if f in allowed or f.startswith(('assets/','licenses/','ui/','docs/')):
            expected[f] = root / f
        if f.startswith('packaging/') and f.endswith('.ps1'):
            expected[Path(f).name] = root / f
    with ZipFile(io.BytesIO(payload)) as z:
        require(sorted(z.namelist()) == sorted(list(expected) + ['SHA256.json']), 'Unexpected payload')
        rows = json.loads(z.read('SHA256.json'))
        require(sorted(r['path'] for r in rows) == sorted(expected), 'Installer manifest mismatch')
        for item in rows:
            name = item['path']
            data = z.read(name)
            require(digest(data) == item['sha256'].upper() and data == expected[name].read_bytes(),name)
            require(digest(data) not in vendors and not name.startswith('runtime/'),name)
    summary = dict(release=version, sourceCount=len(inputs), files=len(rows), sha256=digest(image),
                   sourceSha256=digest(source.read_bytes()), payloadSha256=payload_sha,
                   bootstrapSha256=bootstrap_sha, checkedLocalHashes=len(vendors), includedVendorFiles=0)
    (root / 'artifacts/public-package.json').write_text(json.dumps(summary, indent=2), encoding='utf-8')
    print(json.dumps(summary))


if __name__ == '__main__':
    main(Path(sys.argv[1]).resolve())
