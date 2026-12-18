import pathlib
b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
for d in ['bin','sbin','usr/bin','usr/sbin']:
    p=b/d
    if p.exists():
        items=sorted(x.name for x in p.iterdir())
        print('===',d,len(items))
        print(' '.join(items))
