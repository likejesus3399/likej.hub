import sys, re
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c = RouterClient('59203399')
print('login', c.login()[0])
r = c.get('/docs/nexustest/api.php?action=traffic')
print('traffic status', r.status_code, 'len', len(r.text))
lines = [x for x in r.text.replace('\r','').split('\n') if x.strip()]
print('conntrack lines', len(lines), 'has src=', 'src=' in r.text, 'bytes=', 'bytes=' in r.text, 'error=', 'error=' in r.text)
for ln in lines[:3]: print('  ', ln[:180])
r2 = c.get('/docs/nexustest/api.php?action=status')
print('status', r2.status_code, 'uptime=', 'uptime=' in r2.text, 'traffic error=', 'error=unknown' in r2.text)
# unauthorized check
import requests
r3 = requests.get('http://192.168.0.1/docs/nexustest/api.php?action=traffic', timeout=8)
print('unauth', r3.status_code, r3.text.strip()[:80])
# static
for f in ['login.htm','app.js','styles.css','api.sh']:
    rr = requests.get('http://192.168.0.1/docs/nexustest/'+f, timeout=8)
    print(f, rr.status_code, len(rr.content), ('traffic-card' in rr.text if f=='app.js' else ('traffic-spark' in rr.text if f=='styles.css' else '')))
