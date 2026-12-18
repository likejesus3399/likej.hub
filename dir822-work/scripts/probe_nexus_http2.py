import requests
for p in ['/docs/nexus/login.php','/docs/nexus/login.htm']:
    r=requests.get('http://192.168.0.1'+p, timeout=10)
    print('===',p,r.status_code,len(r.content),r.headers.get('content-type'))
    print(r.text[:400])
