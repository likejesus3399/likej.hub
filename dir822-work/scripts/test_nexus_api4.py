import sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
for a,t in [('status',None),('ping','192.168.0.1'),('dns','localhost'),('diagnostics',None)]:
    r=c.get('/docs/nexus/api.php?action='+a+(('&target='+t) if t else ''))
    print('===',a,r.status_code,repr(r.text[:1200]))
