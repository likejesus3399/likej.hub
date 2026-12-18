import sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient(); print(c.login()[0])
for p in ['/docs/probes/p20.php?a=xyz','/docs/nexus-dev/probes/p34.php','/docs/nexus-dev/probes/p35.php','/docs/nexus-dev/probes/p31.php']:
    r=c.get(p); print(p,r.status_code,repr(r.text[:300]))
