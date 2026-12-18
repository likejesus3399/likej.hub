import pathlib, shutil, hashlib, sys
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nex=base/'nexus'
root=base/'extracted'/'rootfs'
dest=root/'htdocs'/'web'/'nexus'
dest.mkdir(parents=True, exist_ok=True)

# backup v9 artifacts (only if missing to preserve original v9 backups)
bak=base/'backup'
pairs=[
 ('extracted/rootfs_nostock.squashfs','backup/rootfs_nostock_v9.squashfs'),
 ('extracted/r.bin','backup/r_v9.bin'),
 ('extracted/custom_fixed.seama','backup/custom_fixed_v9.seama'),
 ('extracted/up.bin','backup/up_v9.bin'),
 ('firmware/DIR822C1_FW315WWb02_custom_plain.bin','backup/DIR822C1_FW315WWb02_custom_plain_v9.bin'),
 ('extracted/rootfs.list','backup/rootfs.list.v9'),
]
for src,dst in pairs:
    sp,dp=base/src,base/dst
    if not dp.exists():
        shutil.copyfile(sp,dp)
        print('backup created',dst,dp.stat().st_size)
    else:
        print('backup exists',dst,dp.stat().st_size)

files=['login.htm','login.html','index.htm','index.html','styles.css','hmac_md5.js','AES.js','app.js','api.php','api.sh','blockctl.sh','blockd.sh','schedctl.sh']
for f in files:
    shutil.copyfile(nex/f,dest/f)
    print('synced',f,(dest/f).stat().st_size)

# ensure schedctl entry in rootfs.list before S94? place with nexus scripts
lst=base/'extracted'/'rootfs.list'
lines=lst.read_text(encoding='utf-8').splitlines()
entry='file /htdocs/web/nexus/schedctl.sh 0775 0 0 htdocs/web/nexus/schedctl.sh'
if entry not in lines:
    # insert after blockd.sh entry
    idx=None
    for i,l in enumerate(lines):
        if l.strip().endswith('htdocs/web/nexus/blockd.sh'):
            idx=i
    assert idx is not None, 'blockd entry not found'
    lines.insert(idx+1,entry)
    lst.write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
    print('rootfs.list entry added at',idx+2,'total',len(lines))
else:
    print('rootfs.list already has schedctl')

# quick sanity: all listed production files exist and sizes
for f in files:
    p=dest/f
    assert p.exists() and p.stat().st_size>0, f
print('prod sizes', {f:(dest/f).stat().st_size for f in files})
# verify lexists for all non-nod list lines
import shlex, os
missing=[]
for line in lst.read_text(encoding='utf-8').splitlines():
    if not line.strip(): continue
    toks=shlex.split(line)
    if toks[0]=='nod': continue
    p=root/toks[1].lstrip('/')
    if not os.path.lexists(p): missing.append(toks[1])
print('missing list targets',missing[:10],len(missing))
assert not missing
