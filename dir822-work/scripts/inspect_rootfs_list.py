import pathlib
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs.list')
lines=p.read_text(encoding='utf-8',errors='replace').splitlines()
print('lines',len(lines),'head:')
print('\n'.join(lines[:20]))
for i,l in enumerate(lines):
    if any(k in l for k in ['nexus','S20nexus','api.sh','init0.d']):
        print(i+1,repr(l))
