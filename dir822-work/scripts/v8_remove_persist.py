import sys,time
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
cli=RouterClient(); print('LOGIN', cli.login()[0])
def block(t): return cli.get('/nexus/api.php?action=block&target='+t).text
print('LIST_PERSIST', repr(block('list')))
print('REMOVE', repr(block('remove:02:11:22:33:44:55')))
time.sleep(5)
print('LIST_CLEAN', repr(block('list')))
