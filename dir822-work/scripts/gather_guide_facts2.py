import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for rel in ['scripts/flash_layout.py','scripts/check_v5_quick.py','scripts/build_dlink_enc.py','scripts/hash_mtd0.py','scripts/hash_mtd1.py','scripts/check_mtimes.py']:
    p=b/rel
    print('=====',rel); print(p.read_text(encoding='utf-8',errors='replace')[:1500])
print('===== firmware'); 
for p in sorted((b/'firmware').iterdir()): print(p.name,p.stat().st_size)
print('===== extracted files')
for p in sorted((b/'extracted').iterdir()):
    if p.is_file(): print(p.name,p.stat().st_size)
print('===== web rootfs root')
web=b/'extracted'/'rootfs'/'htdocs'/'web'
for p in sorted(web.iterdir()):
    print(p.name,'DIR' if p.is_dir() else p.stat().st_size)
print('===== rootfs/etc/config');
for p in sorted((b/'extracted'/'rootfs'/'etc'/'config').iterdir()):
    print(p.name,p.stat().st_size)
