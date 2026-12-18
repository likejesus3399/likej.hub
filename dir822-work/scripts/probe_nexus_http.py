import requests
for p in ['/docs/nexus/login.html','/docs/nexus/index.html']:
    r=requests.get('http://192.168.0.1'+p, timeout=10)
    print('===',p,r.status_code,len(r.content))
    print(r.text[:1200])
