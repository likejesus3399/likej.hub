import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for rel in ['usr/sbin/mfcd','etc/init0.d/S80mfcd.sh','etc/init0.d/S40gpioevent.sh','etc/init0.d/S40ttyevent.sh','etc/init0.d/S40event.sh','etc/scripts/decrypt_config.sh']:
    p=root/rel
    print('='*20, rel)
    d=p.read_bytes()
    if rel.endswith('.sh'):
        print(d.decode('latin1'))
    else:
        for s in re.findall(rb'[ -~]{3,}',d): print(s.decode('latin1'))
