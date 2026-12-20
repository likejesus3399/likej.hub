import pathlib, shutil, os, shlex, hashlib, sys
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nex=base/'nexus'; root=base/'extracted'/'rootfs'; dest=root/'htdocs'/'web'/'likej'
overlay=base/'rootfs-overlay'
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
old_init_line='file /etc/init0.d/S99likej_mode_status.sh 0775 0 0 etc/init0.d/S99likej_mode_status.sh'
old_init_file=root/'etc'/'init0.d'/'S99likej_mode_status.sh'
if old_init_file.exists(): old_init_file.unlink()
if old_init_line in txt:
    txt='\n'.join(l for l in txt.splitlines() if l.strip()!=old_init_line)+'\n'
    lst.write_text(txt,encoding='utf-8')
mode_line='file /etc/scripts/likej_mode.sh 0775 0 0 etc/scripts/likej_mode.sh'
daemon_line='file /etc/scripts/likej_mode_daemon.sh 0775 0 0 etc/scripts/likej_mode_daemon.sh'
init_line='file /etc/init0.d/S94likej_mode_status.sh 0775 0 0 etc/init0.d/S94likej_mode_status.sh'
for extra in [mode_line, daemon_line, init_line]:
    if extra not in txt:
        if not txt.endswith('\n'): txt += '\n'
        txt += extra + '\n'
        lst.write_text(txt,encoding='utf-8')
# deploy rootfs overlay files (config/templates/scripts)
overlay_files=sorted(p for p in overlay.rglob('*') if p.is_file())
for src in overlay_files:
    rel=src.relative_to(overlay)
    dst=root/rel
    if dst.exists() and dst.read_bytes()==src.read_bytes() and (('scripts' in rel.parts and os.access(dst,os.X_OK)) or ('scripts' not in rel.parts)):
        pass
    dst.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(src,dst)
    os.chmod(dst,0o775 if src.suffix=='.sh' else 0o664)
    assert dst.read_bytes()==src.read_bytes(), rel
    if rel.as_posix() != 'htdocs/webinc/config.php':
        assert b'\r\n' not in dst.read_bytes(), rel
missing=[]
for line in txt.splitlines():
    if not line.strip(): continue
    toks=shlex.split(line)
    if toks[0]=='nod': continue
    if not os.path.lexists(root/toks[1].lstrip('/')): missing.append(toks[1])
assert not missing, missing[:5]
for name in ['S20likej.sh','S81likej_bridge_vlan.sh','S94likej_block.sh','S94likej_mode_status.sh','S94likej_qos.sh']:
    p=root/'etc'/'init0.d'/name
    assert p.exists() and b'\r\n' not in p.read_bytes(), name
assert mode_line in txt
assert daemon_line in txt
assert init_line in txt
assert old_init_line not in txt
assert 'file /etc/init0.d/S81likej_bridge_vlan.sh 0775 0 0 etc/init0.d/S81likej_bridge_vlan.sh' in txt
assert "echo 'add 9 0x11f 0' > /proc/rtl865x/vlan" in (root/'etc'/'init0.d'/'S81likej_bridge_vlan.sh').read_text()
cfg=(root/'htdocs'/'webinc'/'config.php').read_text()
assert '$BR1   = "BRIDGE-1";' in cfg
for rel in ['etc/templates/hnap/GetNetworkSettings.php','etc/templates/hnap/GetRouterLanSettings.php','etc/templates/hnap/SetNetworkSettings.php','etc/templates/hnap/SetRouterLanSettings.php','etc/templates/hnap/GetWanStatus.php','etc/templates/hnap/SetOperationMode.php']:
    assert (root/rel).exists(), rel
    assert b'\r\n' not in (root/rel).read_bytes(), rel
assert 'ERROR_BRIDGE_MODE' in (root/'etc/templates/hnap/SetNetworkSettings.php').read_text()
assert 'ERROR_BRIDGE_MODE' in (root/'etc/templates/hnap/SetRouterLanSettings.php').read_text()
assert 'ERROR_USE_LIKEJ_MODE_SWITCH' in (root/'etc/templates/hnap/SetOperationMode.php').read_text()
ms=(root/'etc/scripts/likej_mode.sh').read_text()
assert 'BRIDGE-1' in ms and 'dbsave.sh' in ms and '/sbin/reboot' in ms
assert os.access(root/'etc/scripts/likej_mode.sh', os.X_OK)
assert (root/'etc/scripts/likej_mode_daemon.sh').exists() and os.access(root/'etc/scripts/likej_mode_daemon.sh', os.X_OK)
assert 'likej_mode_req' in (root/'etc/scripts/likej_mode_daemon.sh').read_text()
assert 'likej_mode_status' in (root/'etc/init0.d/S94likej_mode_status.sh').read_text()
for f in files:
    assert (nex/f).read_bytes()==(dest/f).read_bytes(), f
    if f.endswith('.sh'):
        assert b'\r\n' not in (dest/f).read_bytes(), f
app=(dest/'app.js').read_text(encoding='utf-8')
for marker in ['function loadMode','function renderMode','mode_set','instanceof']:
    pass
for marker in ['function loadMode','function renderMode','mode_set']:
    assert marker in app, marker
assert 'ERROR_BRIDGE_MODE' in (dest/'api.php').read_text() or 'mode_set' in (dest/'api.php').read_text()
print('prepare v15 OK', {'nexus':len(files), 'overlay':len(overlay_files), 'mode_script':(root/'etc/scripts/likej_mode.sh').stat().st_size})
