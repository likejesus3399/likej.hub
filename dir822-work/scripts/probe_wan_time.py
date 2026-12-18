import pathlib, sys, time, re
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for rel in ['etc/scripts/settime.sh','etc/scripts/ppp-status','etc/scripts/restartap_hostapd.sh','etc/templates/hnap/RenewWanConnection.php','etc/templates/hnap/GetWanSettings.php','etc/templates/hnap/GetWanStatus.php']:
    p=b/rel
    print('====',rel,p.stat().st_size if p.exists() else 'MISSING')
    if p.exists():
        t=p.read_text(encoding='utf-8',errors='replace')
        if rel.endswith('GetWanSettings.php'):
            # show key sections
            for kw in ['WANType','PPPoE','Action','GetWanSettingsResult','WanType','WAN-1']:
                idxs=[m.start() for m in re.finditer(kw,t)]
                print('--',kw,len(idxs))
            print(t[:2500])
        else:
            print(t[:6000])
print('==== services dir')
sd=b/'etc/services'
if sd.exists():
    print(sorted(p.name for p in sd.iterdir())[:120])
for cand in ['etc/services/WAN.php','etc/services/WAN1.php','etc/scripts/time.php','etc/scripts/ntp.php']:
    p=b/cand
    if p.exists(): print('====',cand); print(p.read_text(encoding='utf-8',errors='replace')[:4000])
# search ntpclient / set-time hooks
for p in list((b/'etc/scripts').glob('*')) + list((b/'etc/services').glob('*')):
    try:
        s=p.read_text(encoding='utf-8',errors='replace')
    except Exception: continue
    if 'ntpclient' in s or 'settime' in s or 'time/ntp' in s:
        print('MATCH', p.relative_to(b), 'ntpclient' in s, 'settime' in s, 'time/ntp' in s)
# live HNAP
from router_api import RouterClient
cli=RouterClient(); print('LOGIN', cli.login()[0])
for act in ['GetWanStatus','GetCurrentInternetStatus','GetTimeSettings']:
    try:
        r=cli.call(act, '', key=cli.priv, cookie=cli.uid)
        x=re.sub(r'<(\w+?)Result>([^<]*)</', r'<\1Result>[\2]</', r.text)
        print('---',act,r.status_code,len(r.text))
        for tag in ['Result','Status','CurrentDate','CurrentTime','NTP','NTPServer','TimeZone','DaylightSaving']:
            m=re.search(r'<%s>(.*?)</%s>'%(tag,tag), r.text, re.S)
            if m: print(tag,'=',repr(m.group(1)[:200]))
        if act!='GetTimeSettings': print(r.text[:600])
    except Exception as e: print('ERR',act,type(e).__name__,e)
try:
    r=cli.call('GetWanSettings', '', key=cli.priv, cookie=cli.uid)
    print('---GetWanSettings',r.status_code,len(r.text))
    t=r.text
    for pat in ['Result','WANType','WANTypeV6','DefaultGateway','IPAddress','SubnetMask','WanMode','WANConnection','Enabled','PPPoE','ConnectMode']:
        ms=re.findall(r'<%s>([^<]*)</%s>'%(pat,pat), t)
        if ms: print(pat, ms[:8])
    print(t[:1000].replace('\r',' '))
except Exception as e: print('ERR GetWanSettings',type(e).__name__,e)
