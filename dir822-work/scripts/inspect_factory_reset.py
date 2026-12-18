import pathlib, re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
L=(base/'nexus/app.js').read_text(encoding='utf-8').splitlines()
print('--- app factory code ---')
for i in range(2450,2605):
    if i<=len(L): print(f'{i}: {L[i-1][:320]}')
print('--- grep rootfs for factory default ---')
root=base/'extracted/rootfs'
for p in root.rglob('*'):
    if not p.is_file() or p.stat().st_size>2_000_000: continue
    try: b=p.read_bytes()
    except Exception: continue
    if b'SetFactoryDefault' in b or b'factorydefault' in b.lower() or b'FactoryDefault' in b:
        print(p.relative_to(root), p.stat().st_size)
        try:
            t=b.decode('utf-8','ignore')
            for m in re.finditer(r'.{0,120}(?:SetFactoryDefault|factorydefault|FactoryDefault).{0,200}', t, re.I):
                print('   ', m.group(0).replace('\n',' ')[:300])
        except Exception: pass
