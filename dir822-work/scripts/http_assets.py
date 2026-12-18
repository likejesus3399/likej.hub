import requests,re
s=requests.Session()
base='http://192.168.0.1'
r=s.get(base+'/info/Login.html',timeout=5)
refs=re.findall(r'(?:src|href)=["\']([^"\']+)', r.text)
for ref in refs:
    if ref.startswith('http') or ref.startswith('+') or ref.startswith('EULA'): continue
    u=base+('/info/'+ref if ref.startswith('../') else ref if ref.startswith('/') else '/info/'+ref)
    u=u.replace('/info/../','/')
    try:
        x=s.get(u,timeout=5)
        print(x.status_code, len(x.content), u)
    except Exception as e:
        print('ERR',u,e)
