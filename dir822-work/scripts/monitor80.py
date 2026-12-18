from scapy.all import *
import time, random
dev=None
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name): dev=v; break
print('dev',dev)
t0=time.time()
def onpkt(p):
    if IP in p or ARP in p:
        if p[Ether].src.lower()!='ec:9a:0c:11:fb:7c':
            print('%.2f'%(time.time()-t0), p.summary(), flush=True)
sn=AsyncSniffer(iface=dev, prn=onpkt, store=False, filter='arp or icmp or tcp')
sn.start()
for i in range(12):
    sport=random.randint(40000,60000)
    p=IP(src='192.168.0.250',dst='192.168.0.1')/TCP(sport=sport,dport=80,flags='S',seq=1000+i)
    ans=sr1(p,iface=dev,timeout=0.8,verbose=False)
    print('%.2f'%(time.time()-t0),'SYN',sport,'->',ans.summary() if ans else None,flush=True)
    if ans and ans.haslayer(TCP):
        send(IP(src='192.168.0.250',dst='192.168.0.1')/TCP(sport=sport,dport=80,flags='R',seq=ans[TCP].ack),iface=dev,verbose=False)
    time.sleep(1.5)
sn.stop()
