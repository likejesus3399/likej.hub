import pathlib,os
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for p in root.rglob('*'):
    try:
        if p.is_symlink():
            t=os.readlink(p)
            if 'rgbin' in t or 'usrcrypt' in str(p) or 'tpyrcrsu' in str(p) or 'wburfe' in t:
                print(p.relative_to(root),'->',t)
    except: pass
for name in ['tpyrcrsu','usrcrypt','rgbin']:
    for d in [root/'usr/sbin',root/'bin',root/'sbin',root/'usr/bin']:
        p=d/name
        if p.exists(): print('EXISTS',p.relative_to(root),'link',p.is_symlink())
