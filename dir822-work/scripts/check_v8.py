import sys, socket, re, time, requests
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
zh='神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生'
en='For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.'
cross=b'M24 12.5v21M17.5 19.5h13'
base='http://192.168.0.1'
def get(path):
    try:
        return requests.get(base+path, timeout=6)
    except Exception as e:
        return e
ok=True
def chk(name, cond, extra=''):
    global ok
    if not cond: ok=False
    print(('PASS' if cond else 'FAIL'), name, extra)
for p in ['/', '/info/Login.html', '/info/MobileLogin.html']:
    r=get(p)
    chk('redirect '+p, not isinstance(r,Exception) and r.status_code==200 and len(r.content)==610 and b'/nexus/login.htm' in r.content, '' if isinstance(r,Exception) else str((r.status_code,len(r.content))))
for p in ['/nexus/login.htm','/docs/nexus/login.htm']:
    r=get(p)
    if isinstance(r,Exception): chk('login '+p, False, str(r)); continue
    c=r.content
    chk('login '+p, r.status_code==200 and len(c)==11285 and zh.encode('utf-8') in c and en.encode('utf-8') in c and cross in c and b'login-verse hero-verse' in c and b'NEXUS' not in c, str((r.status_code,len(c))))
r=get('/nexus/index.htm')
chk('index size+cross+noNEXUS', not isinstance(r,Exception) and r.status_code==200 and len(r.content)==3785 and cross in r.content and b'NEXUS' not in r.content, '' if isinstance(r,Exception) else str((r.status_code,len(r.content))))
r=get('/nexus/styles.css')
chk('styles login+traffic', not isinstance(r,Exception) and r.status_code==200 and len(r.content)==39148 and b'.login-hero .login-verse' in r.content and b'.traffic-card' in r.content, '' if isinstance(r,Exception) else str((r.status_code,len(r.content))))
r=get('/nexus/app.js')
chk('app.js v9 block+traffic', not isinstance(r,Exception) and r.status_code==200 and len(r.content)==160520 and b'parseConntrack' in r.content and b'traffic-card' in r.content and b'reset-traffic' in r.content and b"apiCall('block'" in r.content and b'block-client' in r.content and b'unblock-client' in r.content, '' if isinstance(r,Exception) else str((r.status_code,len(r.content))))
for fn in ['blockctl.sh','blockd.sh']:
    r=get('/nexus/'+fn)
    chk('served '+fn, not isinstance(r,Exception) and r.status_code==200 and (len(r.content) in (2721,6513) or len(r.content)>1000), '' if isinstance(r,Exception) else str(r.status_code)+' '+str(len(r.content)))
for act in ['traffic','block&target=list']:
    r=get('/nexus/api.php?action='+act)
    chk('unauth '+act, not isinstance(r,Exception) and r.status_code==200 and 'error=unauthorized' in r.text, '' if isinstance(r,Exception) else r.text[:80])
for p in ['/WiFi.html','/Admin.html','/css/style.css','/js/libajax.js','/image/']:
    r=get(p)
    chk('old 404 '+p, not isinstance(r,Exception) and r.status_code==404, '' if isinstance(r,Exception) else str(r.status_code))
cli=RouterClient()
res,uid,priv=cli.login()
chk('HNAP login', 'OK' in str(res).upper() or str(res).lower()=='success', str(res))
ds=cli.call('GetDeviceSettings', key=priv, cookie=uid)
chk('HNAP GetDeviceSettings', 'DIR-822' in ds.text and '3.15' in ds.text and 'C1' in ds.text, str(len(ds.text)))
status=cli.get('/nexus/api.php?action=status')
chk('api status auth', status.status_code==200 and 'uptime=' in status.text and 'error=' not in status.text, str(status.status_code)+' '+status.text[:50].replace('\n',' '))
tr=cli.get('/nexus/api.php?action=traffic')
norm=tr.text.replace('\r','\n')
n=len(re.findall(r'(?:^|\n)(?:tcp|udp|icmp|unknown|ipv4|ipv6)\b', norm))
chk('api traffic auth', tr.status_code==200 and 'bytes=' in tr.text and 'error=' not in tr.text, 'len='+str(len(tr.text))+' records~'+str(max(1,n)))
def block(target):
    return cli.get('/nexus/api.php?action=block&target='+target)
block('remove:02:11:22:33:44:55')
block('remove:02:aa:bb:cc:dd:ee')
time.sleep(2)
r=block('list')
chk('block list empty', r.status_code==200 and 'DONE' in r.text and 'block=' not in r.text, repr(r.text[:100]))
r=block('add:02:11:22:33:44:55:600:192.168.0.250')
chk('block add', r.status_code==200 and 'ok=1' in r.text, repr(r.text[:100]))
time.sleep(2)
r=block('list')
chk('block list active', r.status_code==200 and 'block=02:11:22:33:44:55|' in r.text and 'DONE' in r.text, repr(r.text[:140]))
r=block('remove:02:11:22:33:44:55')
chk('block remove', r.status_code==200 and 'ok=1' in r.text, repr(r.text[:100]))
time.sleep(3)
r=block('list')
chk('block list cleared', r.status_code==200 and 'DONE' in r.text and 'block=' not in r.text, repr(r.text[:100]))
r=block('add:02:aa:bb:cc:dd:ee:4:192.168.0.251')
chk('block add short', r.status_code==200 and 'ok=1' in r.text, repr(r.text[:100]))
time.sleep(2)
r=block('list')
chk('block list short mid', r.status_code==200 and 'block=02:aa:bb:cc:dd:ee|' in r.text, repr(r.text[:140]))
time.sleep(7)
r=block('list')
chk('block expiry auto', r.status_code==200 and 'DONE' in r.text and 'block=' not in r.text, repr(r.text[:100]))
r=block('add:zz:11:22:33:44:55:60:1.2.3.4')
chk('block bad mac rejected', r.status_code==200 and 'error=invalid_mac' in r.text, repr(r.text[:80]))
r=block('add:02:11:22:33:44:55:0:1.2.3.4')
chk('block bad min rejected', r.status_code==200 and 'error=invalid_minutes' in r.text, repr(r.text[:80]))
for port in [23,49152]:
    sk=socket.socket(); sk.settimeout(2)
    try:
        sk.connect(('192.168.0.1',port)); chk('port '+str(port), True, 'open')
    except Exception as e:
        chk('port '+str(port), False, type(e).__name__)
    finally: sk.close()
print('OVERALL', 'PASS' if ok else 'FAIL')
