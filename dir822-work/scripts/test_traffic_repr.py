import sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
r=c.get('/docs/nexustest/api.php?action=traffic')
print(repr(r.content[:350]))
print('newlines', r.content.count(b'\n'), 'CR', r.content.count(b'\r'), 'src', r.content.count(b'src='))
