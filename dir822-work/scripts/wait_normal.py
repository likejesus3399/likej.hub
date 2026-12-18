from scapy.all import *
import time, random, sys
dev=None
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name): dev=v; break
print('dev',dev,flush=True)
normal='74:da:da:fc:06:4c'
t0=time.time(); mac_ok=False; seen=set()
while time.time()-t0<240:
    try:
        ans=srp1(Ether(src=dev.mac,dst='ff:ff:ff:ff:ff:ff')/ARP(op=1,psrc='192.168.0.250',pdst='192.168.0.1',hwsrc=dev.mac,hwdst='00:00:00:00:00:00'), iface=dev, timeout=0.4, verbose=False)
        if ans and ans.haslayer(ARP):
            mac=ans[Ether].src.lower()
            if mac not in seen:
                seen.add(mac); print('ARP',mac,'dt=%.1f'%(time.time()-t0),flush=True)
            if mac==normal:
                mac_ok=True
                # test port 23 SYN
                sport=random.randint(40000,60000)
                r=srp1(Ether(src=dev.mac,dst=normal)/IP(src='192.168.0.250',dst='192.168.0.1')/TCP(sport=sport,dport=23,flags='S',seq=1000), iface=dev, timeout=1, verbose=False)
                if r and r.haslayer(TCP) and r[TCP].flags & 0x12 == 0x12:
                    print('PORT23 OPEN dt=%.1f'%(time.time()-t0),flush=True)
                    send(Ether(src=dev.mac,dst=normal)/IP(src='192.168.0.250',dst='192.168.0.1')/TCP(sport=sport,dport=23,flags='R',seq=r[TCP].ack), iface=dev, verbose=False)
                    sys.exit(0)
    except Exception as e:
        pass
    time.sleep(0.8)
print('TIMEOUT mac_ok',mac_ok,'seen',seen,flush=True); sys.exit(1)
