import pathlib,shutil,struct,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
# backup v2 artifacts
bk=b/'backup'
for src,dst in [('extracted/custom_fixed.seama','custom_fixed_v2.seama'),('extracted/r.bin','r_v2.bin'),('extracted/rootfs_nostock.squashfs','rootfs_nostock_v2.squashfs')]:
    p=b/src
    if p.exists(): shutil.copyfile(p,bk/dst)
# copy nexus updated files into rootfs
for f in ['login.htm','login.html','styles.css']:
    shutil.copyfile(b/'nexus'/f, b/'extracted'/'rootfs'/'htdocs'/'web'/'nexus'/f)
print('copied nexus files')
