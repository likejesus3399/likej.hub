import sys, requests
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c = RouterClient('59203399')
print('login', c.login())
r = c.get('/docs/nexus/api.php?action=status')
print('status', r.status_code, repr(r.text[:1600]))
for p in ['/docs/nexus/login.htm','/docs/nexus/index.htm','/docs/nexus/app.js']:
    x=requests.get('http://192.168.0.1'+p,timeout=10)
    print(p,x.status_code,len(x.content),x.headers.get('content-type'))
r2 = c.get('/docs/nexus/api.php?action=ping&target=192.168.0.1')
print('ping', r2.status_code, repr(r2.text[:1000]))
r3 = c.get('/docs/nexus/api.php?action=dns&target=localhost')
print('dns', r3.status_code, repr(r3.text[:1000]))
