import pathlib
r=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for rel in ['etc/scripts/upwifistatshlper.sh','etc/scripts/upwifistatshlper_A_band.sh','etc/scripts/upwifistatshlper_G_band.sh','etc/services/WIFI/updatewifistats.php','etc/scripts/restartap_hostapd.sh']:
    p=r/rel
    print('===',rel, p.stat().st_size if p.exists() else 'MISSING')
    if p.exists(): print(p.read_text(encoding='utf-8',errors='replace')[:3500])
print('=== router_api.py')
print(pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts\router_api.py').read_text(encoding='utf-8'))
