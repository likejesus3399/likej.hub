import sys,pathlib
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
r=c.get('/docs/nexustest/api.php?action=traffic')
pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\sample_traffic.txt').write_bytes(r.content)
print('saved',len(r.content))
