import requests
s=requests.Session()
for path in ['/', '/info/Login.html', '/info/Index.html', '/Login.html', '/index.html', '/htdocs/web/Login.html', '/css/style.css', '/js/Login.js']:
    try:
        r=s.get('http://192.168.0.1'+path, timeout=5, allow_redirects=False)
        print(path, r.status_code, len(r.content), r.headers.get('Location'), r.headers.get('Content-Type'), repr(r.content[:200]))
    except Exception as e:
        print(path, 'ERR', repr(e))
