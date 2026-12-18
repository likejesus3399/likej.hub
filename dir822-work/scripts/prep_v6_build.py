import pathlib,shutil
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nexus=base/'nexus'
# backup v5 artifacts before overwriting outputs
pairs=[('extracted/rootfs_nostock.squashfs','backup/rootfs_nostock_v5.squashfs'),
       ('extracted/r.bin','backup/r_v5.bin'),
       ('extracted/custom_fixed.seama','backup/custom_fixed_v5.seama')]
for src,dst in pairs:
    sp,dp=base/src,base/dst
    shutil.copyfile(sp,dp)
    print('backup',dp.name,dp.stat().st_size)
files=['login.htm','login.html','index.htm','index.html','styles.css','hmac_md5.js','AES.js','app.js','api.php','api.sh']
dest=base/'extracted'/'rootfs'/'htdocs'/'web'/'nexus'
dest.mkdir(parents=True,exist_ok=True)
for f in files:
    shutil.copyfile(nexus/f,dest/f)
    print('synced',f,(dest/f).stat().st_size)
# remove local stale test stage
st=base/'extracted'/'nexustest_stage'
if st.exists():
    shutil.rmtree(st)
    print('removed local stage')
