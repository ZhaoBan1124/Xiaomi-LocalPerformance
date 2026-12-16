"""Build per-architecture OS contract lists using only pinned PE import descriptors."""
import json, pathlib, hashlib, sys, runpy, re
p=pathlib.Path
runtime=p(sys.argv[1]).resolve(strict=True)
out=p(sys.argv[2]).resolve()
impl=runpy.run_path(str(p(__file__).with_name('Check-Vendor-Links.py')))
catalog=(runtime/'vendor-manifest.json').read_bytes()
if hashlib.sha256(catalog).hexdigest()!=impl['PIN']:raise ValueError('Catalog mismatch')
m=json.loads(catalog.decode('utf-8-sig'))
apis={(e['source'],e['kind'],e['name'].lower()) for e in m['edges'] if e['resolution']=='windows-api-set'}
got=set()
rows={'x86':[],'x64':[]}
for f in m['files']:
    if not any(src==f['destination'] for src,kind,dll in apis):continue
    b=(runtime/f['destination']).read_bytes()
    if hashlib.sha256(b).hexdigest()!=f['sha256'].lower():raise ValueError('Vendor mismatch')
    img=impl['Image'](b)
    for kind,name,entries in img.imports():
        key=(f['destination'],kind,name.lower())
        if key not in apis:continue
        got.add(key)
        if not re.fullmatch(r'api-ms-win-[a-z0-9-]+\.dll',name.lower()):raise ValueError('Unexpected contract')
        for _,label in entries:
            if not re.fullmatch(r'[a-zA-Z0-9_?@$.-]+',label):raise ValueError('Review name or ordinal '+label)
            rows[img.arch].append(name.lower()+'\t'+label)
if got!=apis or len(got)!=440:raise ValueError('Missing contract edge')
out.mkdir(exist_ok=True)
for arch,data in rows.items():
    filename=out/(arch+'.tsv')
    payload=('\n'.join(sorted(data))+'\n').encode('ascii')
    if filename.exists() and filename.read_bytes()!=payload:raise ValueError('Preserve earlier inputs')
    filename.write_bytes(payload)
    print(arch,len(data),len(set(data)),hashlib.sha256(payload).hexdigest())
