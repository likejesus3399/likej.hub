import requests
for path in ['/','/HNAP1/','/Login.html']:
    try:
        r=requests.get('http://192.168.0.1'+path, timeout=5, headers={'Connection':'close'})
        print(path, r.status_code, len(r.content), repr(r.content[:300]))
    except Exception as e: print(path, repr(e))
