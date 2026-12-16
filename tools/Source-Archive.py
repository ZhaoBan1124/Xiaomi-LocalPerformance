"""Create a local source ZIP using exact checked-out bytes and an explicit path allowlist."""
from pathlib import Path
import subprocess, zipfile, sys, re
root=Path(__file__).resolve().parents[1]
output=Path(sys.argv[1]).resolve()
from source_files import listed
files=listed(root)
allowed={'.gitattributes','.gitignore','.github/workflows/build.yml'}
extensions={'.md','.ps1','.cmd','.cs','.cpp','.html','.js','.css','.ico','.png','.svg','.json','.csv','.txt','.py'}
top={'src','ui','assets','docs','tests','tools','licenses','catalog','packaging'}
for name in files:
    p=root/name
    if not name.isascii() or not p.is_file() or p.is_symlink():raise ValueError(name)
    if name not in allowed and (p.suffix.lower() not in extensions or ('/' in name and name.split('/')[0] not in top)):
        raise ValueError('Review source file '+name)
    if re.search(r'(?i)(\.private\.|startup-backup|[/\\]cache\.json|hotkeys\.json|appearance\.json|usermemory\.bin)',name):raise ValueError(name)
with zipfile.ZipFile(output,'x',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
    for name in files:
        entry=zipfile.ZipInfo(name,(2026,12,16,0,0,0))
        entry.compress_type=zipfile.ZIP_DEFLATED
        entry.create_system=0
        z.writestr(entry,(root/name).read_bytes())
print('Source files:',len(files))
