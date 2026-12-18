import sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
r=c.get('/docs/nexus/api.php?action=status')
print(repr(r.text))
for line in r.text.splitlines(): print('LINE:',repr(line))
r=c.get('/docs/nexus/api.php?action=ping&target=192.168.0.1')
print('ping',repr(r.text))
