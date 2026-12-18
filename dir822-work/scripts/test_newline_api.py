import sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
for path in ['/docs/nexustest/api.php?action=status','/nexus/api.php?action=status']:
    try:
        r=c.get(path)
        print(path, len(r.content), repr(r.content[:260]))
    except Exception as e: print(path, type(e).__name__, e)
