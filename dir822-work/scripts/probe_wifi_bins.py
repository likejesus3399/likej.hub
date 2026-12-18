import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for rel in ['extracted/rootfs/usr/sbin/updatewifistats','extracted/rootfs/usr/sbin/hostapd']:
    p=b/rel
    print('===', rel, p.exists(), p.stat().st_size if p.exists() else '')
    if p.exists():
        d=p.read_bytes()
        ss=re.findall(rb'[ -~]{4,}', d)
        kw=[s.decode('latin1') for s in ss if re.search(rb'rssi|RSSI|signal|Signal|sta_info|assoc|clients|mib|interval|proc|iwpriv|phyinf', s, re.I)]
        print('matches', len(kw))
        for s in kw[:80]: print(' ', s[:200])
