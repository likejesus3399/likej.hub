from scapy.all import *
import time, pathlib, requests, hashlib, sys
dev=None
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name): dev=v; break
if not dev: print('no dev'); sys.exit(1)
print('dev',dev,flush=True)
host='192.168.0.1'
emerg='56:aa:a5:5a:7d:e8'
t0=time.time(); found=False
while time.time()-t0<150:
    try:
        ans=srp1(Ether(src=dev.mac,dst='ff:ff:ff:ff:ff:ff')/ARP(op=1,psrc='192.168.0.250',pdst=host,hwsrc=dev.mac,hwdst='00:00:00:00:00:00'), iface=dev, timeout=0.4, verbose=False)
        if ans and ans.haslayer(ARP):
            mac=ans[Ether].src
            print('ARP',mac,'dt=%.1f'%(time.time()-t0),flush=True)
            if mac.lower()==emerg:
                found=True; break
    except Exception as e:
        pass
    time.sleep(0.6)
if not found:
    print('NO EMERGENCY ARP',flush=True); sys.exit(2)
print('waiting 2s for http...',flush=True); time.sleep(2)
f=pathlib.Path(r'G:\impl\likej.hub\dir822-work\firmware\DIR822C1_FW315WWb02_custom.bin')
d=f.read_bytes()
print('uploading',len(d),hashlib.sha256(d).hexdigest(),flush=True)
t1=time.time()
try:
    with requests.Session() as s:
        r=s.post('http://192.168.0.1/', files={'userfile':('DIR822C1_FW315WWb02_custom.bin', d, 'application/octet-stream')}, timeout=(10,180), headers={'Connection':'close'})
        print('RESP',r.status_code,'dt=%.1f'%(time.time()-t1),'len',len(r.content),repr(r.content[:1000]),flush=True)
except Exception as e:
    print('UPLOAD EXC dt=%.1f'%(time.time()-t1),repr(e),flush=True)
