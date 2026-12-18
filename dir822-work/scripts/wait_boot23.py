import socket,time,sys
deadline=time.time()+90
last=''
while time.time()<deadline:
    try:
        s=socket.create_connection(('192.168.0.1',23),timeout=1)
        s.settimeout(2)
        time.sleep(0.5)
        try: d=s.recv(4096)
        except Exception as e: d=b''
        if b'Login' in d or b'login:' in d:
            print('GOT LOGIN PROMPT at',time.time()-deadline+90, repr(d[:200])); s.close(); break
        if b'# ' in d or b'BusyBox' in d:
            print('GOT ROOT SHELL at',time.time()-deadline+90, repr(d[:300]))
            s.sendall(b'echo BOOTOK; cat /proc/self/status | grep Uid; devdata get -e ALWAYS_TN; devdata get -e mfcmode\n')
            time.sleep(0.5); print('OUT',repr(s.recv(4096)))
            s.close(); break
        last=repr(d[:200]); s.close()
    except Exception as e:
        last=repr(e)
    time.sleep(2)
else:
    print('TIMEOUT, last=',last)
