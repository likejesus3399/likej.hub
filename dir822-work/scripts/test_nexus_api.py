import sys, requests
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c = RouterClient('59203399')
print('login', c.login())
for p in ['/docs/nexus/login.html','/docs/nexus/index.html','/docs/nexus/styles.css','/docs/nexus/app.js','/docs/nexus/hmac_md5.js','/docs/nexus/AES.js']:
    r = requests.get('http://192.168.0.1'+p, timeout=10)
    print(p, r.status_code, len(r.content))
r = c.get('/docs/nexus/api.php?action=status')
print('status', r.status_code, repr(r.text[:1200]))
r = c.get('/docs/nexus/api.php?action=diagnostics')
print('diag', r.status_code, repr(r.text[:500]))
r = c.get('/docs/nexus/api.php?action=unknown')
print('unknown', r.status_code, repr(r.text[:200]))
