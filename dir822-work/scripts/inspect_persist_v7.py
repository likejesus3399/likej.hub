import pathlib
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
for f in ['etc/init0.d/S80mfcd.sh','etc/init0.d/S80vlan.sh','etc/init0.d/S19init.sh','etc/init.d/S20init.sh','etc/scripts/dbsave.sh','etc/scripts/dbload.sh','etc/scripts/decrypt_config.sh','etc/init0.d/S43checkfw.sh','etc/init0.d/rcS','etc/init.d/rcS','etc/scripts/iptables_insmod.sh']:
    p=root/f
    print('\n===== '+f+' =====')
    if p.exists():
        b=p.read_bytes()
        print(b[:5000].decode('utf-8','replace'))
    else: print('MISSING')
