import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for name in ['fwupdater','seama','mtd','nandwrite','mtd_debug','rgbin']:
    hits=list(root.rglob('*'+name+'*'))
    print(name,[str(p.relative_to(root)) for p in hits[:20]])
