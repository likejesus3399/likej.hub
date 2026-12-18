import sys,time,re,requests
sys.path.insert(0,r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient(); print('login',c.login()[0])
def sh(cmdline):
    import subprocess
    return subprocess.run(['py','-3',r'G:\impl\likej.hub\dir822-work\scripts\router_exec.py',cmdline],capture_output=True,text=True,timeout=30).stdout
print('BEFORE', sh("date '+%H:%M:%S'; cat /var/servd/WAN-1-udhcpc.pid 2>&1; ps | grep -E 'udhcpc|httpd|blockd' | grep -v grep"))
t0=time.time()
try:
    r=c.call('RenewWanConnection','<Action>ReStart</Action><RenewTimeout>5</RenewTimeout>',key=c.priv,cookie=c.uid)
    print('ReStart took %.1fs'%(time.time()-t0), r.status_code, r.text[:400].replace('\n',' '))
except Exception as e:
    print('ReStart EXC %.1fs'%(time.time()-t0), type(e).__name__, str(e)[:200])
for i in range(6):
    time.sleep(2)
    try:
        rr=requests.get('http://192.168.0.1/nexus/api.php?action=status', headers=c.legacy_headers(), timeout=3)
        print('t+%d http %s len %d uptime_line %s'%(i*2+2, rr.status_code, len(rr.text), [l for l in rr.text.splitlines() if l.startswith('uptime=')][:1]))
    except Exception as e:
        print('t+%d http ERR %s'%(i*2+2, type(e).__name__))
print('AFTER', sh("date '+%H:%M:%S'; cat /var/servd/WAN-1-udhcpc.pid 2>&1; ps | grep -E 'udhcpc|httpd|blockd' | grep -v grep"))
ws=c.call('GetWanStatus',key=c.priv,cookie=c.uid); print('WANSTATUS', re.findall(r'<(?:GetWanStatusResult|Status)>([^<]*)</', ws.text))
