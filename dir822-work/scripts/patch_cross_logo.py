import pathlib, shutil, struct, hashlib, json, subprocess, os
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nexus=base/'nexus'
files=['login.htm','login.html','index.htm','index.html','styles.css','hmac_md5.js','AES.js','app.js','api.php','api.sh']
# add cross to brand-mark SVGs (replace center circle)
for name in ['login.htm','login.html','index.htm','index.html']:
    p=nexus/name
    t=p.read_text(encoding='utf-8')
    gid='lg1' if name.startswith('login') else 'bg1'
    old='<circle cx="24" cy="23" r="3" fill="#22d3ee"/>'
    new='<path d="M24 12.5v21M17.5 19.5h13" stroke="url(#%s)" stroke-width="5" stroke-opacity=".22" stroke-linecap="round"/><path d="M24 12.5v21M17.5 19.5h13" stroke="url(#%s)" stroke-width="2.6" stroke-linecap="round"/>' % (gid,gid)
    if new not in t:
        if old not in t:
            raise SystemExit('circle not found in '+name)
        t=t.replace(old,new,1)
        p.write_text(t,encoding='utf-8',newline='\n')
    print(name, len(t.encode('utf-8')), 'cross', new in t, 'NEXUS_count', t.count('NEXUS'))
# backup v4 binary artifacts
for src,dst in [('extracted/rootfs_nostock.squashfs','backup/rootfs_nostock_v4.squashfs'),('extracted/r.bin','backup/r_v4.bin'),('extracted/custom_fixed.seama','backup/custom_fixed_v4.seama')]:
    shutil.copyfile(base/src, base/dst)
# copy production files to rootfs
dest=base/'extracted'/'rootfs'/'htdocs'/'web'/'nexus'
dest.mkdir(parents=True, exist_ok=True)
for f in files:
    shutil.copyfile(nexus/f, dest/f)
print('copied', len(files))
