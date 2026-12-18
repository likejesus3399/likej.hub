import sys
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from router_api import RouterClient
act=sys.argv[1] if len(sys.argv)>1 else 'GetPortForwardingSettings'
c=RouterClient('59203399'); c.login()
r=c.call(act,'',c.priv,c.uid)
print(r.status_code)
print(r.text[:4000])
