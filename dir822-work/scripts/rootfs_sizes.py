import pathlib,shlex,collections
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')
root=base/'rootfs'
lines=(base/'rootfs.list').read_text(encoding='utf-8').splitlines()
d=collections.Counter(); files=[]
for l in lines:
    toks=shlex.split(l)
    if toks[0]!='file': continue
    p=root/toks[-1]
    sz=p.stat().st_size if p.exists() else 0
    files.append((sz,toks[1]))
    parts=toks[1].strip('/').split('/')
    pref='/'.join(parts[:3]) if len(parts)>=3 else parts[0]
    d[pref]+=sz
print('REGULAR TOTAL',sum(x[0] for x in files))
print('--- dirs ---')
for k,v in d.most_common(35): print(v,k)
print('--- top files ---')
for sz,p in sorted(files,reverse=True)[:35]: print(sz,p)
