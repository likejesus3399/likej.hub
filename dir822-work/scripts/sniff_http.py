from scapy.all import *
import threading,time,socket
dev=None
for k,v in conf.ifaces.items():
    if 'NX USB' in str(v.description) or 'NX USB' in str(v.name): dev=v; break
res={}
def client():
    for i in range(3):
        s=socket.socket(); s.settimeout(1.5)
        t=time.time()
        try:
            s.connect(('192.168.0.1',80)); res[i]='OK %.2f'%(time.time()-t)
            s.sendall(b'GET / HTTP/1.0\r\n\r\n')
            try: res[i]+=' resp '+repr(s.recv(80))
            except Exception as e: res[i]+=' recverr '+repr(e)
        except Exception as e: res[i]='ERR %.2f %r'%(time.time()-t,e)
        s.close(); time.sleep(0.3)

sn=AsyncSniffer(iface=dev, store=False, filter='arp or tcp', prn=lambda p: print(('IN ' if p[Ether].dst.lower().startswith('ff') or p[Ether].src.lower()!='ec:9a:0c:11:fb:7c' else 'OUT '),p.summary()) if IP in p or ARP in p else None)
sn.start(); time.sleep(0.3)
t=threading.Thread(target=client); t.start(); t.join()
time.sleep(0.5); sn.stop()
print(res)
