import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for rel in [r'etc\templates\hnap\SetFactoryDefault.php', r'etc\init0.d\S41factorydefault.sh', r'etc\scripts\factorydefault.php']:
    p=root/rel
    print('###', rel, p.exists())
    if p.exists():
        print(p.read_text(encoding='utf-8',errors='replace')[:4000])
# search factorydefault references in etc scripts / templates
for p in root.rglob('*'):
    if not p.is_file() or p.stat().st_size>300000: continue
    try: b=p.read_bytes()
    except Exception: continue
    if b'SetFactoryDefault' in b or b'factorydefault' in b.lower() or b'RestoreFactoryDefaults' in b:
        print('REF', p.relative_to(root), p.stat().st_size)
