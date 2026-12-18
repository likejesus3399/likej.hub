import pathlib, re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
kws=['危險','原廠','回復','factory','Factory','Reset','reset','restore','Restore','reboot']
for root in [base/'nexus', base/'docs']:
    for p in root.rglob('*'):
        if not p.is_file(): continue
        try: t=p.read_text(encoding='utf-8',errors='replace')
        except Exception: continue
        hits=[]
        for i,l in enumerate(t.splitlines(),1):
            if any(k in l for k in kws):
                hits.append((i,l.strip()[:260]))
        if hits:
            print('###', p.relative_to(base), len(hits))
            for i,l in hits[:35]: print(i,l)
