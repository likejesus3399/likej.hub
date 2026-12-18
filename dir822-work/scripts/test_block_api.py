import sys, time, requests
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
r=requests.get('http://192.168.0.1/nexus/api.php?action=block&target=list', timeout=8)
print('UNAUTH', r.status_code, repr(r.text[:80]))
cli=RouterClient(); res,uid,priv=cli.login(); print('LOGIN', res)
def api(t):
    x=cli.get('/nexus/api.php?action=block&target='+t); return x.status_code, x.text
print('LIST0', api('list'))
print('ADD', api('add:02:11:22:33:44:55:600:192.168.0.250'))
print('LIST1', api('list'))
time.sleep(3)
print('REMOVE', api('remove:02:11:22:33:44:55'))
time.sleep(3)
print('LIST2', api('list'))
print('ADD5', api('add:02:aa:bb:cc:dd:ee:5:192.168.0.251'))
print('LIST3', api('list'))
time.sleep(8)
print('LIST4', api('list'))
print('BADMAC', api('add:zz:11:22:33:44:55:60:1.2.3.4'))
print('BADMIN', api('add:02:11:22:33:44:55:0:1.2.3.4'))
print('BIGMIN', api('add:02:11:22:33:44:55:999999:1.2.3.4'))
