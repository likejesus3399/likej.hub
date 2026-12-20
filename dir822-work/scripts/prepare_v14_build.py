import pathlib, shutil, os, shlex, hashlib, sys
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nex=base/'nexus'; root=base/'extracted'/'rootfs'; dest=root/'htdocs'/'web'/'likej'
files=['login.htm','login.html','index.htm','index.html','styles.css','hmac_md5.js','AES.js','qrcode.js','app.js','api.php','api.sh','blockctl.sh','blockd.sh','schedctl.sh','qosctl.sh','qosapply.sh','qosd.sh']
# sync html alias from updated htm
for h in ['login','index']:
    shutil.copyfile(nex/(h+'.htm'),nex/(h+'.html'))
dest.mkdir(parents=True,exist_ok=True)
for f in files:
    shutil.copyfile(nex/f,dest/f)
    os.chmod(dest/f,0o775 if f.endswith('.sh') else 0o644)
lst=base/'extracted'/'rootfs.list'
txt=lst.read_text(encoding='utf-8')
assert 'nexus' not in txt.lower()
missing=[]
for line in txt.splitlines():
    if not line.strip(): continue
    toks=shlex.split(line)
    if toks[0]=='nod': continue
    if not os.path.lexists(root/toks[1].lstrip('/')): missing.append(toks[1])
assert not missing, missing[:5]
for name in ['S20likej.sh','S81likej_bridge_vlan.sh','S94likej_block.sh','S94likej_qos.sh']:
    p=root/'etc'/'init0.d'/name
    assert p.exists() and b'\r\n' not in p.read_bytes(), name
assert 'file /etc/init0.d/S81likej_bridge_vlan.sh 0775 0 0 etc/init0.d/S81likej_bridge_vlan.sh' in txt
assert 'echo \'add 9 0x11f 0\' > /proc/rtl865x/vlan' in (root/'etc'/'init0.d'/'S81likej_bridge_vlan.sh').read_text()
for f in files:
    assert (nex/f).read_bytes()==(dest/f).read_bytes(), f
    if f.endswith('.sh'):
        assert b'\r\n' not in (dest/f).read_bytes(), f
print('prepare v14 OK', {f:(dest/f).stat().st_size for f in files})
