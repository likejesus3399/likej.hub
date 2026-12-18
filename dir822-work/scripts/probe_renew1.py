import sys,time,re
sys.path.insert(0,r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient(); print('login',c.login()[0])
def cmd(cmdline):
    import subprocess
    return subprocess.run(['py','-3',r'G:\impl\likej.hub\dir822-work\scripts\router_exec.py',cmdline],capture_output=True,text=True,timeout=30).stdout
print('BEFORE', cmd("date '+%H:%M:%S'; cat /var/servd/WAN-1-udhcpc.pid 2>&1; ps | grep udhcpc | grep -v grep"))
for action in ['DHCPRenew']:
    r=c.call('RenewWanConnection','<Action>'+action+'</Action><RenewTimeout>5</RenewTimeout>',key=c.priv,cookie=c.uid)
    print(action, r.status_code, r.text[:500].replace('\n',' '))
    time.sleep(3)
    print('AFTER', cmd("date '+%H:%M:%S'; cat /var/servd/WAN-1-udhcpc.pid 2>&1; ps | grep udhcpc | grep -v grep"))
    ws=c.call('GetWanStatus',key=c.priv,cookie=c.uid)
    print('WANSTATUS', re.findall(r'<(?:GetWanStatusResult|Status)>([^<]*)</', ws.text))
