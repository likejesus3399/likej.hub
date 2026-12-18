import sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
import re
c=RouterClient(); print('login', c.login()[0])
actions=[
 ('GetDeviceSettings',''),
 ('GetCurrentInternetStatus',''),
 ('GetWanSettings','<WAN><WANConnection>WAN-1</WANConnection></WAN>'),
 ('GetWLanRadioSettings','<WLanRadio><RadioID>RADIO_2.4GHz</RadioID></WLanRadio>'),
 ('GetWLanRadioSettings','<WLanRadio><RadioID>RADIO_5GHz</RadioID></WLanRadio>'),
 ('GetWLanRadioSecurity','<WLanRadio><RadioID>RADIO_2.4GHz</RadioID></WLanRadio>'),
 ('GetNetworkSettings',''),
 ('GetRouterLanSettings',''),
 ('GetClientInfo',''),
 ('GetPortForwardingSettings',''),
 ('GetFirewallSettings',''),
 ('GetIPv4FirewallSettings',''),
 ('GetQoSSettings',''),
 ('GetSysLogSettings',''),
]
for act,inner in actions:
    r=c.call(act,inner,key=c.priv,cookie=c.uid)
    t=r.text
    t=re.sub(r'\s+',' ',t)
    print('===',act, r.status_code, len(r.text))
    print(t[:1200])
