import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for rel in [r'etc\events\freset.sh', r'etc\scripts\dbload.sh']:
    p=root/rel
    print('###', rel, p.exists())
    if p.exists(): print(p.read_text(encoding='utf-8',errors='replace'))
