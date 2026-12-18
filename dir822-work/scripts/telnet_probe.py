import socket, time, sys, select

HOST='192.168.0.1'; PORT=23
s=socket.create_connection((HOST,PORT),5); s.setblocking(False)
buf=b''
def tx(b):
    s.sendall(b)
def neg(data):
    out=b''; i=0
    while i < len(data):
        if data[i]==255 and i+2 < len(data):
            cmd,opt=data[i+1],data[i+2]
            if cmd==253: out+=bytes([255,251,opt])  # DO -> WILL
            elif cmd==251: out+=bytes([255,253,opt]) # WILL -> DO
            elif cmd==254: out+=bytes([255,252,opt])
            elif cmd==252: out+=bytes([255,254,opt])
            i+=3
        else:
            i+=1
    if out: tx(out); print('SENT NEG',out.hex())
def drain(t=2.0):
    global buf
    end=time.time()+t; out=b''
    while time.time()<end:
        r,_,_=select.select([s],[],[],0.2)
        if not r: continue
        try: d=s.recv(4096)
        except Exception as e: print('ERR',e); break
        if not d: print('EOF'); break
        print('RECV',repr(d))
        out+=d
    # negotiate all received
    neg(out)
drain(1.5)
print('sending newline')
tx(b'\r\n')
drain(1.5)
# try username? wait to see prompt
s.close()
