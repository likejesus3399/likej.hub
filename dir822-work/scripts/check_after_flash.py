import requests
for u in ['http://192.168.0.1/nexus/login.htm','http://192.168.0.1/nexus/index.htm','http://192.168.0.1/docs/nexus/login.htm','http://192.168.0.1/docs/nexus/api.php?action=status','http://192.168.0.1/']:
    try:
        r=requests.get(u,timeout=5,allow_redirects=False)
        print(u,r.status_code,len(r.content),repr(r.text[:80]))
    except Exception as e:
        print(u,'ERR',type(e).__name__,e)
