import sys,re
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient(); print('login', c.login()[0])
for path in ['/docs/nexus-dev/probes/p30.php','/docs/nexus-dev/probes/p31.php','/docs/nexus-dev/probes/p32.php?x=yes','/docs/nexus-dev/probes/p32.php?x=no','/docs/nexus-dev/probes/p33.php?x=abcdef']:
    r=c.get(path)
    print('===',path,r.status_code,repr(r.text[:500]))
# unauth
import requests
r=requests.get('http://192.168.0.1'+'/docs/nexus-dev/probes/p30.php',timeout=10)
print('=== unauth',r.status_code,repr(r.text[:300]))
