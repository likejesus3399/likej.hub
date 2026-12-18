from scapy.all import *
import time
dev=None
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name): dev=v; break
print('dev',dev, 'mac', dev.mac)
sn=AsyncSniffer(iface=dev, store=True)
sn.start()
time.sleep(0.2)
sendp(Ether(src=dev.mac,dst='ff:ff:ff:ff:ff:ff')/ARP(op=1, psrc='192.168.0.250', pdst='192.168.0.1', hwsrc=dev.mac, hwdst='00:00:00:00:00:00'), iface=dev, verbose=False)
send(IP(src='192.168.0.250',dst='192.168.0.1')/ICMP(), iface=dev, verbose=False)
for i in range(3):
    send(IP(src='192.168.0.250',dst='192.168.0.1')/TCP(sport=55555+i,dport=80,flags='S',seq=12345), iface=dev, verbose=False)
time.sleep(2.5)
pkts=sn.stop()
print('pkts',len(pkts))
for p in pkts:
    print(p.summary())
