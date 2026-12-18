import sys,time
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
cli=RouterClient(); print('LOGIN', cli.login()[0])
def block(t): return cli.get('/nexus/api.php?action=block&target='+t).text
for t in ['remove:02:11:22:33:44:55','remove:02:aa:bb:cc:dd:ee']:
    print('PRE', t, repr(block(t)))
print('ADD', repr(block('add:02:11:22:33:44:55:600:192.168.0.250')))
time.sleep(3)
print('LIST', repr(block('list')))
