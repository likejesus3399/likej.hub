import pathlib,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\firmware')
for p in sorted(b.rglob('*')):
    if p.is_file():
        d=p.read_bytes()
        print(str(p.relative_to(b)), len(d), hashlib.sha256(d).hexdigest()[:16], d[:32].hex())
