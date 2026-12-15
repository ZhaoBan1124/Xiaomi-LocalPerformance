import hashlib, json, zipfile, sys, io, struct, collections, re, os
from pathlib import Path
root=Path(sys.argv[1]); src=root/'source'; out=root/'deliverables'
def sha(b):return hashlib.sha256(b).hexdigest()
def load(f):return json.loads(f.read_text(encoding='utf-8-sig'))
def readzip(b):
    offset=b.index(b'PK\x03\x04')
    size=struct.unpack_from('<I',b,offset-4)[0]
    assert 0<size<=len(b)-offset
    return zipfile.ZipFile(io.BytesIO(b[offset:offset+size]))
v=load(out/'Vendor-Manifest.json')
bad=[]
def check(ok,err):
    if not ok:bad.append(err)
sums=(out/'SHA256SUMS.txt').read_text(encoding='utf-8-sig').splitlines()
for line in sums:
    h,n=line.split('  ',1)
    check(sha((out/n).read_bytes())==h.lower(),n)
for n in ['Vendor-Manifest.json','Deployment-Plan.json']:
    check((out/n).read_bytes()==(src/'runtime'/n.lower()).read_bytes(),n)
exe=next(out.glob('*Setup.exe')).read_bytes();pe=int.from_bytes(exe[60:64],'little')
check(exe[pe:pe+6]==b'PE\0\0d\x86' and exe[pe+92:pe+94]==b'\x02\x00','PE')
z=readzip(exe); zn={p.replace('\\','/'):p for p in z.namelist() if not p.endswith(('/','\\'))}
payload=json.loads(z.read(zn['SHA256.json']).decode('utf-8-sig'))
check(payload==load(out/'Payload-SHA256.json'),'payload catalog copy')
check({x['path'] for x in payload}|{'SHA256.json'}==set(zn) and len(zn)==len(payload)+1,'payload names')
for x in payload:check(sha(z.read(zn[x['path']]))==x['sha256'].lower(),x['path'])
lookup={p.casefold():zname for p,zname in zn.items()}
check(len(lookup)==len(zn),'case collision')
for f in v['files']:
    n=f['destination']; p=Path(v['sourceRoots'][f['sourceRoot']])/f['sourceRelativePath']
    check(p.exists() and sha(p.read_bytes())==sha((src/'runtime'/n).read_bytes())==sha(z.read(lookup['runtime/'+n.casefold()]))==f['sha256'].lower(),'vendor '+n)
zs=zipfile.ZipFile(next(out.glob('*Source.zip')))
count=0
for n in zs.namelist():
    if n.endswith('/'):continue
    fn=n if (src/n).is_file() else n.split('/',1)[-1]
    path=src/fn; a=zs.read(n); b=path.read_bytes() if path.is_file() else None
    check(b!=None and (a==b or (path.suffix.lower() not in ('.ico','.png','.dll','.exe') and a.replace(b'\r',b'')==b.replace(b'\r',b''))),'source '+n)
    count+=1
result=dict(version=v['candidate'],setupSha256=sha(exe),setupBytes=len(exe),sumEntries=len(sums),payloadFiles=len(payload),sourceFiles=count,vendorFiles=len(v['files']),levels=dict(collections.Counter(f['evidenceStatus'] for f in v['files'])),uniqueVendorPaths=len({f['destination'].casefold() for f in v['files']}),textLineEndingNote='CR bytes ignored only in source texts',failures=bad,passed=not bad)
print(json.dumps(result))
if bad:sys.exit(1)
