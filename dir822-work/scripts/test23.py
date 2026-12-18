import socket,time
for addr in [('192.168.0.1',23),('127.0.0.1',23)]:
    try:
        s=socket.socket(); s.settimeout(4); s.connect(addr)
        print('connected',addr)
        time.sleep(0.5)
        try: print('recv',repr(s.recv(1024)))
        except Exception as e: print('recv err',e)
        s.close()
    except Exception as e: print('connect err',addr,repr(e))
