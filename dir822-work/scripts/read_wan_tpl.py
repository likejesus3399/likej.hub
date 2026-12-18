import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
R=base/'extracted/rootfs'
files=[
 'etc/templates/hnap/RenewWanConnection.php',
 'etc/templates/hnap/GetWanStatus.php',
 'etc/templates/hnap/GetCurrentInternetStatus.php',
 'etc/templates/hnap/GetTimeSettings.php',
 'etc/templates/hnap/SetTimeSettings.php',
 'etc/scripts/settime.sh',
 'etc/services/WAN.php',
]
for f in files:
    p=R/f
    print('\n===== '+f+' ('+(str(p.stat().st_size) if p.exists() else 'MISSING')+') =====')
    if p.exists(): print(p.read_text(encoding='utf-8',errors='replace')[:4200])
print('\n===== services =====')
sd=R/'etc/services'
print(', '.join(sorted(x.name for x in sd.iterdir())))
