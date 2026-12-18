from scapy.all import *
import threading,time,socket
dev=None
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name): dev=v; break
def client():
    s=socket.socket(); s.settimeout(1)
    try: s.connect(('192.168.0.1',80)); print('connect ok')
    except Exception as e: print('connect err',e)
    s.close()
sn=AsyncSniffer(iface=dev, store=False, filter='arp or tcp', prn=lambda p: print(p[Ether].src,'->',p[Ether].dst,p.summary()) if IP in p or ARP in p else None)
sn.start(); time.sleep(0.2)
t=threading.Thread(target=client); t.start(); t.join(); time.sleep(0.3); sn.stop()
