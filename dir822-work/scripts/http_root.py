import requests
r=requests.get('http://192.168.0.1/',timeout=5)
print(r.status_code, r.headers.get('Location'), len(r.content))
print(r.text[:1200])
