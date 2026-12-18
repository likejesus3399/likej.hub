import json,re,pathlib
d=json.loads(pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus-dev\hnap_gets.json').read_text(encoding='utf-8'))
for k in ['GetWanSettings','GetDeviceSettings','GetWLanRadios','GetMACFilters2','GetIPv4FirewallSettings','GetPortForwardingSettings','GetQoSSettings']:
    print('===',k)
    t=d.get(k,'')
    # print all tags in order simplified
    tags=re.findall(r'<(/?)([A-Za-z0-9_]+)(?:[^>]*)>([^<]*)',t)
    for close,name,val in tags:
        if not close and val.strip(): print(name,'=',val.strip()[:120])
    if not tags: print(t[:2000])
print('=== keys', list(d.keys()))
