"""A source ZIP can be rebuilt without an adjacent .git directory."""
from pathlib import Path, PurePosixPath
import re, subprocess
def listed(root):
    root=Path(root).resolve(strict=True)
    file=root/'catalog/source-files.txt'
    paths=file.read_text('utf-8-sig').splitlines()
    if not paths or paths!=sorted(paths) or len(paths)!=len(set(n.casefold() for n in paths)):raise ValueError('Source list order or duplicate')
    if 'catalog/source-files.txt' not in paths:raise ValueError('No source list')
    for name in paths:
        rel=PurePosixPath(name)
        if not name.isascii() or name!=rel.as_posix() or rel.is_absolute() or any(c in name for c in ['\\',':']) or '..' in rel.parts or not re.fullmatch(r'[A-Za-z0-9._/-]+',name):
            raise ValueError('Unsafe source name '+name)
        target=root/name
        if not target.is_file() or target.is_symlink() or not target.resolve().is_relative_to(root):raise ValueError('Missing or redirected '+name)
    if (root/'.git').exists():
        found={p.decode() for p in subprocess.check_output(['git','ls-files','-z'],cwd=root).split(b'\0') if p}
        if found!=set(paths):raise ValueError('Git and source allowlist differ. Review new files.')
    else:
        children={'src','tests','tools','catalog','docs','packaging','licenses','assets','ui','.github'}
        for p in root.rglob('*'):
            rel=p.relative_to(root)
            if len(rel.parts)>1 and rel.parts[0] not in children:continue
            if '__pycache__' in rel.parts or not p.is_file():continue
            if rel.as_posix() not in paths:raise ValueError('Unreviewed source '+rel.as_posix())
    return paths
