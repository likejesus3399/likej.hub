import requests, socket, time
for path in ['/', '/info/Login.html', '/nexus/login.htm', '/docs/nexus/login.htm']:
    try:
        r=requests.get('http://192.168.0.1'+path, timeout=5)
        print(path, r.status_code, len(r.content), repr(r.text[:220]))
    except Exception as e:
        print(path, type(e).__name__, str(e)[:100])
for port in [23,49152]:
    s=socket.socket(); s.settimeout(2)
    try: s.connect(('192.168.0.1',port)); print('port',port,'open')
    except Exception as e: print('port',port,'closed',type(e).__name__)
    finally: s.close()
