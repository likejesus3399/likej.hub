import pathlib
base=pathlib.Path(r'G:\impl\likej.hub')
for p in base.rglob('*'):
    if not p.is_file(): continue
    if p.suffix.lower() not in ('.py','.md','.txt','.sh','.json','.ps1','.log'): continue
    if 'tools' in p.parts and 'sqfsng' in p.parts: continue
    try: t=p.read_text(errors='replace')
    except: continue
    if 'gensquashfs' in t or 'rootfs.list' in t or 'rdsquashfs' in t:
        print('FILE',p)
        for line in t.splitlines():
            if any(k in line for k in ['gensquashfs','rootfs.list','rdsquashfs','--pack-file','-c ']):
                print(' ',line[:300])
