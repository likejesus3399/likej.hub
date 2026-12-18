import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for f in ['etc/init0.d/S80mfcd.sh','etc/init0.d/S80telnetd.sh','etc/events/checktelnetd.sh','etc/init0.d/S19init.sh','etc/init0.d/rcS']:
    p=root/f
    print('=====',f,p.exists())
    if p.exists(): print(p.read_text(errors='replace')[:1500])
print('has nexus in rootfs:', (root/'htdocs/web/nexus').exists())
print('S scripts:', sorted(x.name for x in (root/'etc/init0.d').iterdir()))
