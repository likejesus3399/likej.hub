import sys
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); print(c.login())
for act in ['GetRouterSettings','GetNetworkSettings','GetAdministrationSettings','GetWanSettings']:
    r=c.call(act,'',c.priv,c.uid)
    print('=====',act,r.status_code)
    print(r.text[:1800])
