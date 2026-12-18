from scapy.all import *
import time, threading
# use NPF device name via conf.ifaces
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name):
        dev=v; break
print('using',dev)
pkts=[]
def cb(p):
    pkts.append(p)
    if ARP in p or IP in p:
        print(p.summary())
sn=AsyncSniffer(iface=dev, prn=cb, store=False, filter='arp or icmp or tcp')
sn.start()
time.sleep(0.5)
for i in range(3):
    sendp(Ether(dst='ff:ff:ff:ff:ff:ff')/ARP(op=1,psrc='192.168.0.250',pdst='192.168.0.1'),iface=dev,verbose=False)
    sendp(Ether(dst='ff:ff:ff:ff:ff:ff')/IP(src='192.168.0.250',dst='192.168.0.1')/ICMP(),iface=dev,verbose=False)
    time.sleep(1)
time.sleep(2)
sn.stop()
print('total',len(pkts))
