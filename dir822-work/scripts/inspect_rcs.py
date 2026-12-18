import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for f in ['etc/init.d/rcS','etc/init.d/S19init.sh','etc/init0.d/S21layout.sh','etc/init0.d/rcS']:
    p=root/f
    print('=====',f,p.exists())
    if p.exists(): print(p.read_text(errors='replace')[:3000])
print('init.d listing:', sorted(x.name for x in (root/'etc/init.d').iterdir()))
