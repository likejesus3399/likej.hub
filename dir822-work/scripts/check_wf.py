import sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
r=c.call('GetWebFilterSettings','', c.priv, c.uid)
print(r.status_code, r.text[:1600])
