import pathlib, re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
b=base/'nexus'/'blockd.sh'
t=b.read_text(encoding='utf-8')
t2=t.replace('grep -c "mac-source $mac"', 'grep -ci "mac-source $mac"')
if t2!=t:
    b.write_text(t2,encoding='utf-8',newline='\n')
    print('patched blockd grep -ci')
else:
    print('blockd grep already or pattern missing')
for i,l in enumerate(t2.splitlines(),1):
    if 'grep' in l or 'havechain' in l or 'if !' in l:
        print('blockd',i,l[:180])
print('=== S99nexus_block.sh ===')
print((base/'scripts'/'S99nexus_block.sh').read_text(encoding='utf-8'))
print('=== api.php ===')
print((base/'nexus'/'api.php').read_text(encoding='utf-8'))
print('=== index.htm script/css refs ===')
for fn in ['index.htm','login.htm']:
    txt=(base/'nexus'/fn).read_text(encoding='utf-8')
    for m in re.finditer(r'(?:src|href)="([^"]+)"', txt):
        if any(k in m.group(1) for k in ['app.js','styles.css','hmac','AES']): print(fn, m.group(1))
print('=== rootfs.list tail/nexus/init0 ===')
rl=(base/'extracted'/'rootfs.list').read_text(encoding='utf-8').splitlines()
for i,l in enumerate(rl,1):
    if 'S20nexus' in l or 'S99nexus' in l or 'htdocs/web/nexus' in l:
        print(i,l)
print('lines',len(rl))
print('=== backups ===')
for p in sorted((base/'backup').iterdir()): print(p.name, p.stat().st_size)
