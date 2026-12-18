import pathlib,os
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for d in ['bin','sbin','usr/bin','usr/sbin']:
    for n in ['setsid','nohup','start-stop-daemon','chpst','background','nohup']:
        p=root/d/n
        if p.exists() or p.is_symlink():
            print(d,n,'link' if p.is_symlink() else 'file', os.readlink(p) if p.is_symlink() else '')
print('check busybox strings for setsid/nohup')
d=(root/'bin'/'busybox').read_bytes()
for t in [b'setsid',b'nohup',b'start-stop-daemon']:
    print(t,d.find(t))
