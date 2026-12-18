import sys, pathlib
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
act=sys.argv[1]; inner=sys.argv[2] if len(sys.argv)>2 else ''
c=RouterClient('59203399'); c.login()
r=c.call(act, inner, c.priv, c.uid)
print(r.status_code)
print(r.text[:6000])
