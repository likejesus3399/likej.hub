import sys,re,pathlib
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
t=(b/'extracted/rootfs/etc/templates/hnap/GetClientInfo.php').read_text(encoding='utf-8',errors='replace')
print('GETCLIENT LEN', len(t))
for i,l in enumerate(t.splitlines(),1):
    if re.search(r'Rssi|rssi|Signal|signal|Entry|entry|ClientInfo|phyinf|mydlink', l): print(i, l[:240])
print('--- tail ---')
print('\n'.join(t.splitlines()[-90:])[:5000])
app=(b/'nexus/app.js').read_text(encoding='utf-8')
for kw in ['GetClientInfo','function parseClient','clientSignal','Rssi','rssi']:
    print('=== app', kw)
    for i,l in enumerate(app.splitlines(),1):
        if kw in l: print(i, l[:260])
print('--- helpers ---')
for p in (b/'extracted/rootfs/etc/scripts').glob('upwifistatshlper*'):
    print(p.name, repr(p.read_text(encoding='utf-8',errors='replace')))
print('--- hnap_get.py ---')
print((b/'scripts/hnap_get.py').read_text(encoding='utf-8',errors='replace')[:2000] if (b/'scripts/hnap_get.py').exists() else 'missing')
