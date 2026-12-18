import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for p in base.rglob('*'):
    if not p.is_file(): continue
    if p.suffix.lower() not in ('.py','.md','.txt','.sh','.json','.ps1','.log'): continue
    try: t=p.read_text(errors='replace')
    except: continue
    if any(k in t for k in ['1571907488','1571907554','SOURCE_DATE_EPOCH','--defaults','mtime=','gensquashfs']):
        print('FILE',p)
        for line in t.splitlines():
            if any(k in line for k in ['1571907488','1571907554','SOURCE_DATE_EPOCH','--defaults','mtime=','gensquashfs']):
                print(' ',line[:300])
