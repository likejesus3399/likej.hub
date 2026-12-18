import pathlib,re
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
found_def=[]
found_subst=[]
for base in ['etc','htdocs/web']:
    for p in (root/base).rglob('*'):
        if p.is_file() and p.stat().st_size<200000:
            try: t=p.read_text(encoding='latin-1')
            except: continue
            if '#!/bin/sh' in t[:40] or p.suffix=='.sh':
                for i,l in enumerate(t.splitlines(),1):
                    if re.search(r'^\s*[A-Za-z_][A-Za-z0-9_]*\s*\(\)\s*\{', l):
                        found_def.append((str(p.relative_to(root)),i,l.strip()[:120]))
                    if ':-' in l and '${' in l:
                        found_subst.append((str(p.relative_to(root)),i,l.strip()[:120]))
print('defs',len(found_def)); print('\n'.join(map(str,found_def[:30])))
print('subst',len(found_subst)); print('\n'.join(map(str,found_subst[:30])))
