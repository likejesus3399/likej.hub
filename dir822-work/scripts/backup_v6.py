import shutil, pathlib, hashlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
bk=base/'backup'
pairs=[('extracted/custom_fixed.seama','custom_fixed_v6.seama'),('extracted/r.bin','r_v6.bin'),('extracted/rootfs_nostock.squashfs','rootfs_nostock_v6.squashfs'),('extracted/rootfs.list','rootfs.list.v6'),('extracted/up.bin','up_v6.bin'),('firmware/DIR822C1_FW315WWb02_custom_plain.bin','DIR822C1_FW315WWb02_custom_plain_v6.bin')]
for src,dst in pairs:
    s=base/src; d=bk/dst
    if s.exists() and not d.exists():
        shutil.copyfile(s,d); print('backup',dst,s.stat().st_size)
    else: print('skip',dst,'exists' if d.exists() else 'missing')
