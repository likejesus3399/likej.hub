import pathlib,shutil,hashlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nexus=base/'nexus'
root=base/'extracted'/'rootfs'
dest=root/'htdocs'/'web'/'nexus'
files=['login.htm','login.html','index.htm','index.html','styles.css','hmac_md5.js','AES.js','app.js','api.php','api.sh']
# backups v3
for name in ['custom_fixed.seama','r.bin','rootfs_nostock.squashfs']:
    src=base/'extracted'/name
    dst=base/'backup'/(name.replace('.','_v3.',1))
    shutil.copyfile(src,dst)
    print('backup',dst.name)
for f in files:
    shutil.copyfile(nexus/f, dest/f)
print('copied',len(files),'files to rootfs')
print('rootfs login', (dest/'login.htm').stat().st_size)
