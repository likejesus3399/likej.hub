import pathlib, re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for rel in ['nexus/blockctl.sh','nexus/blockd.sh','nexus/api.sh','nexus/api.php']:
    t=(b/rel).read_text(encoding='utf-8')
    print('\n===== '+rel+' ('+str(len(t.encode('utf-8')))+' bytes) =====')
    for i,l in enumerate(t.splitlines(),1): print(f'{i}: {l}')
root=b/'extracted/rootfs'
print('\n===== templates matching wan/ppp/time/ntp =====')
for p in sorted((root/'etc/templates/hnap').glob('*')):
    if re.search(r'wan|ppp|time|ntp|inet|reboot|status', p.name, re.I):
        print(p.name, p.stat().st_size)
print('\n===== scripts matching ntp/time/wan/ppp/inet/dial =====')
for p in sorted((root/'etc/scripts').glob('*')):
    if re.search(r'ntp|time|wan|ppp|inet|dial|clock', p.name, re.I):
        print(p.name, p.stat().st_size)
print('\n===== rootfs bin tools matching ntp/ppp/date/hwclock =====')
for d in ['usr/sbin','usr/bin','sbin','bin']:
    base=root/d
    if base.exists():
        names=[p.name for p in base.iterdir() if re.search(r'ntp|sntp|ppp|date|hwclock|clock|rdate|dial|udhcpc', p.name, re.I)]
        print(d, sorted(names))
