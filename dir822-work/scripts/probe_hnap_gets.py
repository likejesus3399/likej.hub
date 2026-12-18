import sys, pathlib, json
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient(); print('login', c.login()[0])
actions=[
 ('GetDeviceSettings',''),
 ('GetRouterLanSettings',''),
 ('GetNetworkSettings',''),
 ('GetWanSettings',''),
 ('GetCurrentInternetStatus',''),
 ('GetWLanRadios',''),
 ('GetWLanRadioSettings','<RadioID>RADIO_2.4GHz</RadioID>'),
 ('GetWLanRadioSettings','<RadioID>RADIO_5GHz</RadioID>'),
 ('GetWLanRadioSecurity','<RadioID>RADIO_2.4GHz</RadioID>'),
 ('GetWLanRadioSecurity','<RadioID>RADIO_5GHz</RadioID>'),
 ('GetClientInfo',''),
 ('GetPortForwardingSettings',''),
 ('GetFirewallSettings',''),
 ('GetIPv4FirewallSettings',''),
 ('GetQoSSettings',''),
 ('GetWebFilterSettings',''),
 ('GetGuestZoneRouterSettings',''),
 ('GetStaticRouteIPv4Settings',''),
 ('GetAdministrationSettings',''),
 ('GetSysLogSettings',''),
 ('GetFirmwareSettings',''),
 ('GetDynamicDNSSettings',''),
 ('GetScheduleSettings',''),
 ('GetTimeSettings',''),
 ('GetMyDLinkSettings',''),
 ('GetMACFilters2',''),
]
out={}
for a,inner in actions:
    r=c.call(a, inner, c.priv, c.uid)
    txt=r.text
    out[a+('_'+inner if inner else '')]=txt
    print('===',a,inner,'status',r.status_code,'len',len(txt))
    print(txt[:1200].replace('\r',''))
pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus-dev\hnap_gets.json').write_text(json.dumps(out,indent=2),encoding='utf-8')
