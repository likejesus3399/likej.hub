import requests, hashlib
paths=['/','/info/Login.html','/info/MobileLogin.html','/index.html','/nexus/login.htm','/nexus/index.htm','/docs/nexus/login.htm','/WiFi.html','/Admin.html','/css/style.css','/js/libajax.js','/version.txt']
for path in paths:
    try:
        r=requests.get('http://192.168.0.1'+path, timeout=5, allow_redirects=False)
        txt=r.text[:110].replace('\n',' ')
        print(path, r.status_code, len(r.content), repr(txt))
    except Exception as e:
        print(path, 'ERR', type(e).__name__, str(e)[:80])
