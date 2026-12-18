import socket,requests,time
for p in [80,23,49152]:
    s=socket.socket(); s.settimeout(2)
    try:
        s.connect(('192.168.0.1',p)); print('port',p,'open')
    except Exception as e: print('port',p,'closed',type(e).__name__)
    s.close()
try:
    r=requests.get('http://192.168.0.1/',timeout=4)
    print('http',r.status_code,len(r.content),r.text[:80])
except Exception as e: print('http err',type(e).__name__,e)
