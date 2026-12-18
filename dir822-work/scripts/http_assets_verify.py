import requests, re
base='http://192.168.0.1'
root=requests.get(base+'/',timeout=5).text
print('root body:', root[:300].replace('\n',' '))
html=requests.get(base+'/info/Login.html',timeout=5)
print('login status',html.status_code,'len',len(html.content))
urls=set()
for pat in [r'src=["\']([^"\']+)', r'href=["\']([^"\']+)']:
    for m in re.finditer(pat, html.text): urls.add(m.group(1))
print('assets',len(urls))
bad=[]
for u in sorted(urls):
    if u.startswith('http') or u.startswith('#') or u.startswith('javascript:'): continue
    url=base+(u if u.startswith('/') else '/info/'+u)
    try:
        r=requests.get(url,timeout=5)
        print(r.status_code,len(r.content),u)
        if r.status_code!=200 or len(r.content)==0: bad.append((u,r.status_code,len(r.content)))
    except Exception as e:
        print('ERR',u,e); bad.append((u,'ERR',0))
print('BAD',bad)
