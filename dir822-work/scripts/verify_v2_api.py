import sys, time, hmac, hashlib, requests
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
print('uid',c.uid[:12],'priv',c.priv[:12])
def api(path):
    ts=int(time.time())%2000000000
    auth=hmac.new(c.priv.encode(), (str(ts)+c.uid).encode(), hashlib.md5).hexdigest().upper()+' '+str(ts)
    r=requests.get('http://192.168.0.1'+path, cookies={'uid':c.uid}, headers={'HNAP_AUTH':auth}, timeout=15)
    print(path, r.status_code, len(r.content), repr(r.text[:220]))
api('/docs/nexus/api.php?action=status')
api('/nexus/api.php?action=status')
api('/docs/nexus/api.php?action=ping&target=192.168.0.1')
# unauthorized check
r=requests.get('http://192.168.0.1/docs/nexus/api.php?action=status', timeout=10)
print('unauth',r.status_code,repr(r.text[:100]))
# getcfg backup
ts=int(time.time())%2000000000
auth=hmac.new(c.priv.encode(), (str(ts)+c.uid).encode(), hashlib.md5).hexdigest().upper()+' '+str(ts)
body='SERVICES=DEVICE.ACCOUNT,WIFI.PHYINF,RUNTIME.DEVICE,RUNTIME.CLIENTS,INET.WAN-1,DHCPS4.LAN-1,PFWD.NAT-1,FIREWALL,QOS,WEBFILTER,URLCTRL,ADVANCED.NETWORK,ROUTER.LAN-1,FIRMWARE'
r=requests.post('http://192.168.0.1/getcfg.php', data=body, cookies={'uid':c.uid}, headers={'HNAP_AUTH':auth,'Content-Type':'application/x-www-form-urlencoded'}, timeout=20)
print('getcfg',r.status_code,len(r.content),repr(r.text[:120]))
