import pathlib,re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
print('=== extracted ===')
for p in sorted((base/'extracted').iterdir()):
    if p.is_file(): print(p.name, p.stat().st_size)
print('=== scripts ===')
for p in sorted((base/'scripts').iterdir()):
    if p.is_file(): print(p.name, p.stat().st_size)
print('=== 03 commands ===')
t=(base/'docs'/'03-rootfs-build.md').read_text(encoding='utf-8')
for l in t.splitlines():
    if any(k in l for k in ['gensquashfs','build_mtd1','build_seama','make_plain','SOURCE_DATE_EPOCH','r.bin','0x53d000','rootfs.list']):
        print(l[:300])
print('=== build script heads ===')
for n in ['build_mtd1_image.py','build_seama.py','make_plain.py']:
    p=base/'scripts'/n
    if p.exists():
        print('---',n)
        print('\n'.join(p.read_text(encoding='utf-8').splitlines()[:45]))
print('=== css classes ===')
css=(base/'nexus'/'styles.css').read_text(encoding='utf-8')
for k in ['.badge.red','.badge.amber','.banner.warn','.btn-ghost']:
    print(k, k in css)
print('=== nexus files ===')
for p in sorted((base/'nexus').iterdir()):
    if p.is_file(): print(p.name, p.stat().st_size)
