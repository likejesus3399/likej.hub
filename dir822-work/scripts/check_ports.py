import socket
for port in (80,23,49152):
    s=socket.socket(); s.settimeout(2)
    try:
        s.connect(('192.168.0.1',port)); print(port,'open')
    except Exception as e: print(port,'err',e)
    s.close()
