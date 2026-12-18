import sys,json,re,pathlib
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient(); c.login()
for a in ['GetConnectedDevices','GetNetworkStats','GetForwardedPorts','GetWLanSettings24','GetWLanSecurity','GetRouterSettings','GetDeviceSettings2','GetClientStats','GetWanStatus','GetFirmwareState','GetIPv6Settings','GetDLNA','GetMACFilters']:
    r=c.call(a,'',c.priv,c.uid)
    print('===',a,r.status_code,len(r.text))
    print(r.text[:2000].replace('\r',''))
