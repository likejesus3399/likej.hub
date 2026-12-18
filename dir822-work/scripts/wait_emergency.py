import socket,time,sys
host='192.168.0.1'; port=80
t0=time.time()
last=None
while time.time()-t0<150:
    try:
        s=socket.create_connection((host,port),timeout=1.5)
        s.settimeout(2)
        s.sendall(b'GET / HTTP/1.0\r\nHost: 192.168.0.1\r\nConnection: close\r\n\r\n')
        data=b''
        while len(data)<4096:
            try: c=s.recv(4096)
            except socket.timeout: break
            if not c: break
            data+=c
        s.close()
        if data:
            print('GOT',len(data),repr(data[:200]),'dt=%.1f'%(time.time()-t0),flush=True)
            sys.exit(0)
    except Exception as e:
        last=repr(e)
        print('wait %.1f %s'%(time.time()-t0,last),flush=True)
        time.sleep(2)
print('TIMEOUT',last,flush=True); sys.exit(1)
