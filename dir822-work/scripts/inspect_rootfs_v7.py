import pathlib, os
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
for sub in ['etc','etc/config','etc/init0.d','etc/init.d','etc/scripts','usr/sbin','usr/bin','sbin','var']:
    p=root/sub
    print('===',sub,'exists',p.exists())
    if p.exists() and p.is_dir():
        items=sorted(x.name for x in p.iterdir())
        print(len(items), items[:120])
