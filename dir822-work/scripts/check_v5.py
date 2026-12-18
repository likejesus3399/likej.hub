import requests, socket
base='http://192.168.0.1'
for p in ['/', '/info/Login.html', '/info/MobileLogin.html', '/nexus/login.htm', '/docs/nexus/login.htm', '/nexus/index.htm', '/nexus/styles.css', '/WiFi.html', '/Admin.html', '/css/style.css']:
    try:
        r=requests.get(base+p,timeout=6)
        print(p, r.status_code, len(r.content), r.text[:60].replace('\n',' '))
    except Exception as e:
        print(p, type(e).__name__, str(e)[:80])
try:
    r=requests.get(base+'/nexus/login.htm',timeout=6).content
    zh='神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生'.encode('utf-8') in r
    en=b'For God so loved the world' in r
    cross=b'M24 12.5v21' in r
    nexus=b'NEXUS' in r
    hero=(b'login-verse hero-verse' in r)
    print('LOGIN bytes',len(r),'zh',zh,'en',en,'cross',cross,'hero',hero,'NEXUS',nexus)
    idx=requests.get(base+'/nexus/index.htm',timeout=6).content
    print('INDEX bytes',len(idx),'cross',b'M24 12.5v21' in idx,'NEXUS',b'NEXUS' in idx)
    css=requests.get(base+'/nexus/styles.css',timeout=6).content
    print('CSS bytes',len(css),'heroRule',b'.login-hero .login-verse' in css)
except Exception as e:
    print('content ERR',type(e).__name__,str(e)[:120])
for port in [23,49152]:
    s=socket.socket(); s.settimeout(2)
    try: s.connect(('192.168.0.1',port)); print('port',port,'open')
    except Exception as e: print('port',port,'closed',type(e).__name__)
    finally: s.close()
