import requests
base='http://192.168.0.1'
for path in ['/', '/info/Login.html', '/js/initialJQ.js', '/css/style_h.css', '/css/main.css', '/image/logo.png']:
    try:
        r=requests.get(base+path,timeout=5)
        print(path, r.status_code, len(r.content), r.headers.get('Content-Type'), r.headers.get('Last-Modified'))
    except Exception as e:
        print(path,'ERR',repr(e))
