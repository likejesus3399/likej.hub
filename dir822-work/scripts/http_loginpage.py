import requests,re
s=requests.Session()
r=s.get('http://192.168.0.1/info/Login.html', timeout=5)
t=r.text
print(t[:5000])
print('=== refs ===')
for m in re.findall(r'(?:src|href)=["\']([^"\']+)', t):
    print(m)
