import pathlib,os
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
print('tools:', sorted(os.listdir(base/'tools')))
for p in (base/'scripts').glob('*.py'):
    try: t=p.read_text(errors='replace')
    except: continue
    if 'mksquashfs' in t or 'rootfs_new' in t or 'rootfs_custom' in t or 'hostfs' in t or 'sqfs' in t.lower():
        print('=====',p.name)
        for line in t.splitlines():
            if any(k in line.lower() for k in ['mksquashfs','rootfs_new','rootfs_custom','rebuilt','make_pack','subprocess','os.system']):
                print(' ',line[:220])
