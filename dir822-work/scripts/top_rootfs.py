import pathlib,os,collections
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
files=[]
for p in root.rglob('*'):
    if p.is_file(): files.append((p.stat().st_size,str(p.relative_to(root)).replace('\\','/')))
files.sort(reverse=True)
print('TOTAL',sum(x[0] for x in files),'FILES',len(files))
for sz,p in files[:40]: print(sz,p)
print('--- dir totals ---')
d=collections.Counter()
for sz,p in files:
    parts=p.split('/')
    pref='/'.join(parts[:3]) if len(parts)>=3 else parts[0]
    d[pref]+=sz
for k,v in d.most_common(20): print(v,k)
