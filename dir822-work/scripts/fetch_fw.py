import requests, pathlib
urls=[
 'https://legacyfiles.us.dlink.com/DIR-822/REVC/',
 'https://legacyfiles.us.dlink.com/DIR-822/Firmware/',
 'https://ftp2.dlink.com/SECURITY_ADVISEMENTS/DIR-822/REVC/DIR-822_REVC_FIRMWARE_3.15B03_HOTFIX.zip',
]
for u in urls:
    try:
        r=requests.get(u,timeout=20,allow_redirects=True)
        print('URL',u,'->',r.status_code,len(r.content),r.headers.get('content-type'))
        print(r.text[:1500] if 'text' in (r.headers.get('content-type') or '') or u.endswith('/') else r.content[:64].hex())
    except Exception as e: print('ERR',u,repr(e))
