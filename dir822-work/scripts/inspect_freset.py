import pathlib, re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for p in root.rglob('*'):
    if not p.is_file() or p.stat().st_size>500000: continue
    try: b=p.read_bytes()
    except Exception: continue
    if b'FRESET' in b or b'freset' in b.lower():
        print('###', p.relative_to(root), p.stat().st_size)
        t=b.decode('utf-8','ignore')
        for m in re.finditer(r'.{0,160}(?:FRESET|freset).{0,260}', t, re.I|re.S):
            print('  ', m.group(0).replace('\n',' ')[:420])
