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
    chk('redirect '+p, not isinstance(r,Exception) and r.status_code==200 and len(r.content)==610 and b'/likej/login.htm' in r.content, '' if isinstance(r,Exception) else str((r.status_code,len(r.content))))
for p in ['/likej/login.htm','/docs/likej/login.htm']:
    r=get(p)
    if isinstance(r,Exception): chk('login '+p, False, str(r)); continue
    c=r.content
    chk('login '+p, r.status_code==200 and len(c)==11286 and zh.encode('utf-8') in c and en.encode('utf-8') in c and cross in c and b'login-verse hero-verse' in c and b'LikeJ' in c and b'NEXUS' not in c and b'nexus' not in c.lower(), str((r.status_code,len(c))))
r=get('/likej/index.htm')
chk('index size+cross+LikeJ', not isinstance(r,Exception) and r.status_code==200 and len(r.content)==3813 and cross in r.content and b'LikeJ' in r.content and b'qrcode.js' in r.content and b'NEXUS' not in r.content and b'nexus' not in r.content.lower(), '' if isinstance(r,Exception) else str((r.status_code,len(r.content))))
r=get('/likej/styles.css')
chk('styles login+traffic+daygrid', not isinstance(r,Exception) and r.status_code==200 and len(r.content)==40487 and b'.login-hero .login-verse' in r.content and b'.traffic-card' in r.content and b'.day-grid' in r.content and b'.wifi-qr-grid' in r.content, '' if isinstance(r,Exception) else str((r.status_code,len(r.content))))
r=get('/likej/app.js')
chk('app.js v12 block+schedule+wan+wps+qr', not isinstance(r,Exception) and r.status_code==200 and len(r.content)==197640 and b'parseConntrack' in r.content and b'traffic-card' in r.content and b'reset-traffic' in r.content and b"apiCall('block'" in r.content and b'block-client' in r.content and b'unblock-client' in r.content and b'schedule-client' in r.content and b'change-wan-ip' in r.content and b'sync-router-time' in r.content and b'confirm-sync-time' in r.content and b'wanCmdDefinitiveError' in r.content and b'wps-pair' in r.content and b'confirm-wps' in r.content and b'SetTriggerWPS' in r.content and b'GetWPSStatus' in r.content and b'wifiQrPayload' in r.content and b'renderWifiQrCard' in r.content and 'Wi-Fi 掃碼連線'.encode('utf-8') in r.content and b'LikeJ' in r.content, '' if isinstance(r,Exception) else str((r.status_code,len(r.content))))
for fn,sz in [('blockctl.sh',2531),('blockd.sh',9722),('schedctl.sh',3842),('api.sh',5342),('qrcode.js',56694)]:
    r=get('/likej/'+fn)
    chk('served '+fn+((' likej' if fn=='blockd.sh' else '')), not isinstance(r,Exception) and r.status_code==200 and len(r.content)==sz and (b'LIKEJ_BLOCK' in r.content and b'NEXUS' not in r.content if fn=='blockd.sh' else (b'QR Code Generator' in r.content if fn=='qrcode.js' else True)), '' if isinstance(r,Exception) else str(r.status_code)+' '+str(len(r.content)))
for act in ['traffic','block&target=list','schedule&target=list','time&target=1']:
    r=get('/likej/api.php?action='+act)
    chk('unauth '+act, not isinstance(r,Exception) and r.status_code==200 and 'error=unauthorized' in r.text, '' if isinstance(r,Exception) else r.text[:80])
for p in ['/nexus/login.htm','/nexus/index.htm','/nexus/app.js','/nexus/api.php','/WiFi.html','/Admin.html','/css/style.css','/js/libajax.js','/image/']:
    r=get(p)
    chk('old 404 '+p, not isinstance(r,Exception) and r.status_code==404, '' if isinstance(r,Exception) else str(r.status_code))
cli=RouterClient()
res,uid,priv=cli.login()
chk('HNAP login', 'OK' in str(res).upper() or str(res).lower()=='success', str(res))
ds=cli.call('GetDeviceSettings', key=priv, cookie=uid)
chk('HNAP GetDeviceSettings', 'DIR-822' in ds.text and '3.15' in ds.text and 'C1' in ds.text, str(len(ds.text)))
status=cli.get('/likej/api.php?action=status')
chk('api status auth', status.status_code==200 and 'uptime=' in status.text and 'error=' not in status.text, str(status.status_code)+' '+status.text[:50].replace('\n',' '))
tr=cli.get('/likej/api.php?action=traffic')
norm=tr.text.replace('\r','\n')
n=len(re.findall(r'(?:^|\n)(?:tcp|udp|icmp|unknown|ipv4|ipv6)\b', norm))
chk('api traffic auth', tr.status_code==200 and 'bytes=' in tr.text and 'error=' not in tr.text, 'len='+str(len(tr.text))+' records~'+str(max(1,n)))
def block(target):
    return cli.get('/likej/api.php?action=block&target='+target)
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
def sched(target):
    return cli.get('/likej/api.php?action=schedule&target='+target)
sch=sched('list')
chk('schedule list responds', sch.status_code==200 and 'DONE' in sch.text, repr(sch.text[:120]))
# clean any lingering test schedules
for ln in sch.text.replace('\r','').splitlines():
    if ln.startswith('schedule='):
        sid=ln[9:].split('|')[0]
        if sid.isdigit(): sched('remove:'+sid)
r=sched('add:zz:11:22:33:44:55:1:0:60:1')
chk('schedule bad mac rejected', r.status_code==200 and 'error=invalid_mac' in r.text, repr(r.text[:80]))
r=sched('add:02:11:22:33:44:55:11:0:60:1')
chk('schedule bad days rejected', r.status_code==200 and 'error=invalid_days' in r.text, repr(r.text[:80]))
r=sched('add:02:11:22:33:44:55:1:60:60:1')
chk('schedule same time rejected', r.status_code==200 and 'error=invalid_time' in r.text, repr(r.text[:80]))
r=sched('add:02:11:22:33:44:55:1:0:60:1')
chk('schedule add ok', r.status_code==200 and 'ok=1' in r.text, repr(r.text[:100]))
time.sleep(1)
r=sched('list')
m=re.search(r'schedule=(\d+)\|02:11:22:33:44:55\|1\|0\|60\|1', r.text)
chk('schedule listed', bool(m), repr(r.text[:160]))
if m:
    sid=m.group(1)
    r=sched('toggle:'+sid)
    chk('schedule toggle ok', r.status_code==200 and 'ok=1' in r.text, repr(r.text[:100]))
    time.sleep(1)
    r=sched('list')
    chk('schedule disabled listed', ('schedule='+sid+'|02:11:22:33:44:55|1|0|60|0') in r.text, repr(r.text[:160]))
    r=sched('remove:'+sid)
    chk('schedule remove ok', r.status_code==200 and 'ok=1' in r.text, repr(r.text[:100]))
    time.sleep(2)
    r=sched('list')
    chk('schedule cleanup empty', 'schedule=' not in r.text and 'DONE' in r.text, repr(r.text[:120]))
r=cli.get('/likej/api.php?action=time&target=1')
chk('time action', r.status_code==200 and 'time=' in r.text and 'epoch=' in r.text, repr(r.text[:100]))
r=sched('list')
for ln in r.text.replace('\r','').splitlines():
    if ln.startswith('schedule='):
        sid=ln[9:].split('|')[0]
        if sid.isdigit():
            sched('remove:'+sid); time.sleep(1)
time.sleep(2)
r=sched('list')
chk('schedule all cleanup empty', 'schedule=' not in r.text and 'DONE' in r.text, repr(r.text[:120]))
for port in [23,49152]:
    sk=socket.socket(); sk.settimeout(2)
    try:
        sk.connect(('192.168.0.1',port)); chk('port '+str(port), True, 'open')
    except Exception as e:
        chk('port '+str(port), False, type(e).__name__)
    finally: sk.close()
print('OVERALL', 'PASS' if ok else 'FAIL')
