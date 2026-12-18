from scapy.all import *
import time
dev=None
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name): dev=v; break
print('dev',dev)
print('route', conf.route.route('192.168.0.1'))
sn=AsyncSniffer(iface=dev, store=True)
sn.start(); time.sleep(0.2)
send(IP(src='192.168.0.250',dst='192.168.0.1')/TCP(sport=55555,dport=80,flags='S',seq=12345), iface=dev, verbose=False)
time.sleep(1)
pkts=sn.stop()
for p in pkts:
    if p.haslayer(Ether):
        print(p[Ether].src,'->',p[Ether].dst, p.summary())
