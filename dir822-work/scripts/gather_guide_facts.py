import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for rel in ['extracted/flash_body_v2.sh','scripts/build_mtd1_image.py','scripts/build_seama.py','scripts/make_plain.py','scripts/pad_v5.py','scripts/router_api.py','scripts/router_exec.py']:
    p=b/rel
    print('=====',rel)
    print(p.read_text(encoding='utf-8',errors='replace')[:2200])
print('===== nexus files')
for p in sorted((b/'nexus').iterdir()):
    if p.is_file(): print(p.name,p.stat().st_size)
print('===== rootfs init scripts')
for name in ['S20nexus.sh','S80mfcd.sh','S24sealpac.sh']:
    hits=list((b/'extracted'/'rootfs').rglob(name))
    print(name,hits)
    for h in hits:
        print(h.read_text(encoding='utf-8',errors='replace')[:1000])
print('===== rootfs.list first/last')
lines=(b/'extracted'/'rootfs.list').read_text(encoding='utf-8',errors='replace').splitlines()
print(len(lines), lines[:5], lines[-5:])
print('===== backup list')
for p in sorted((b/'backup').iterdir()): print(p.name,p.stat().st_size)
