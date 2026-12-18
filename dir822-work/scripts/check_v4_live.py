import requests
for f in ['login.htm','styles.css']:
    r=requests.get('http://192.168.0.1/docs/versetest/'+f,timeout=8)
    print(f,r.status_code,len(r.content))
    if f=='login.htm':
        print('zh', '神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生'.encode('utf-8') in r.content, 'en', b'For God so loved the world' in r.content, 'hero-verse', b'login-verse hero-verse' in r.content, 'NEXUS', b'NEXUS' in r.content)
    else:
        print('css hero-verse', b'.login-hero .login-verse' in r.content, 'font-size', b'clamp(22px' in r.content)
