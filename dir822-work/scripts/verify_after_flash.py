import sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399')
res,uid,priv=c.login()
print('login',res,uid[:8] if uid else None)
for act in ['GetDeviceSettings','GetNetworkSettings','GetAdministrationSettings','GetWanSettings','GetWLanRadioSettings','GetWLanRadioSecurity','GetClientInfo']:
    inner=''
    if act.startswith('GetWLanRadio'):
        inner='<RadioID>RADIO_2.4GHz</RadioID>'
    r=c.call(act,inner,c.priv,c.uid)
    print('=====',act,r.status_code)
    t=r.text
    print(t[:1800].replace('\r',''))
for path in ['/nexus/api.php?action=status','/docs/nexus/api.php?action=status','/nexus/api.php?action=ping&target=192.168.0.1']:
    r=c.get(path)
    print('=====',path,r.status_code,len(r.text),r.text[:400].replace('\n',' | '))
