from scapy.all import *
import random,time
dev=None
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name): dev=v; break
print('dev',dev)
for i in range(5):
    sport=random.randint(40000,60000)
    p=IP(src='192.168.0.250',dst='192.168.0.1')/TCP(sport=sport,dport=80,flags='S',seq=1000)
    r=sr1(p,iface=dev,timeout=1,verbose=False)
    print(i,'->',r.summary() if r else None)
    if r and r.haslayer(TCP):
        # send RST to clean
        send(IP(src='192.168.0.250',dst='192.168.0.1')/TCP(sport=sport,dport=80,flags='R',seq=r[TCP].ack),iface=dev,verbose=False)
    time.sleep(0.2)
