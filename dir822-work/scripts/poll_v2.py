import requests, socket, time
for i in range(18):
    time.sleep(5)
    try:
        r=requests.get('http://192.168.0.1/', timeout=3)
        print(i, 'HTTP', r.status_code, len(r.content), repr(r.text[:160]), flush=True)
        if r.status_code==200:
            break
    except Exception as e:
        print(i, 'http', type(e).__name__, flush=True)
    for port in (23,49152):
        s=socket.socket(); s.settimeout(1)
        try:
            s.connect(('192.168.0.1',port)); print(i,'port',port,'open',flush=True)
        except Exception:
            print(i,'port',port,'closed',flush=True)
        finally:
            s.close()
