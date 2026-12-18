import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for f in ['extracted/rootfs/usr/sbin/fwupdater','extracted/rootfs/usr/sbin/seama','extracted/rootfs/usr/sbin/flash']:
    p=b/f
    print('=====',f,p.exists(), p.stat().st_size if p.exists() else '')
