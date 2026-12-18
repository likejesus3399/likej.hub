import requests, socket
zh='神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生'
en='For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.'
def get(path):
    try:
        r=requests.get('http://192.168.0.1'+path, timeout=4)
        return r
    except Exception as e:
        return e
for path in ['/', '/info/Login.html', '/info/MobileLogin.html', '/nexus/login.htm', '/docs/nexus/login.htm', '/nexus/index.htm', '/nexus/styles.css']:
    r=get(path)
    if isinstance(r, Exception):
        print(path, 'ERR', type(r).__name__, str(r)[:80])
    else:
        print(path, r.status_code, len(r.content))
        if path in ('/nexus/login.htm','/docs/nexus/login.htm'):
            print('  zh', zh.encode('utf-8') in r.content, 'en', en.encode('utf-8') in r.content, 'cross', b'M24 12.5v21M17.5 19.5h13' in r.content, 'hero-verse', b'login-verse hero-verse' in r.content, 'NEXUS', b'NEXUS' in r.content)
        if path == '/nexus/index.htm':
            print('  cross', b'M24 12.5v21M17.5 19.5h13' in r.content, 'NEXUS', b'NEXUS' in r.content)
        if path == '/nexus/styles.css':
            print('  hero-rule', b'.login-hero .login-verse' in r.content)
for path in ['/WiFi.html','/Admin.html','/css/style.css','/js/libajax.js']:
    r=get(path)
    print('old', path, 'ERR' if isinstance(r,Exception) else r.status_code)
for port in [23,49152]:
    sk=socket.socket(); sk.settimeout(2)
    try: sk.connect(('192.168.0.1',port)); print('port',port,'open')
    except Exception as e: print('port',port,'closed')
    finally: sk.close()
