import socket,time
for port in [23,80,443]:
    s=socket.socket(); s.settimeout(3)
    t=time.time()
    try:
        s.connect(('192.168.0.1',port)); print(port,'open',time.time()-t)
    except Exception as e: print(port,'err',repr(e))
    finally: s.close()
