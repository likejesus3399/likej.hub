import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
import os
web=root/'htdocs'/'web'
# actual entries via os.scandir
for e in os.scandir(web):
    if e.name.lower() in ('index.html','index.htm','login.html','login.htm'):
        print('ENTRY',repr(e.name),e.stat().st_size)
for name in ['Index.html','info/Login.html']:
    p=web/name
    d=p.read_bytes()
    print('=====',name,len(d))
    print(d.decode('utf-8','replace')[:3500])
print('===== binaries/text referencing authcgi')
for p in root.rglob('*'):
    if not p.is_file(): continue
    try: d=p.read_bytes()
    except: continue
    if b'authcgi' in d or b'DocumentRoot' in d or b'documentroot' in d:
        print('FILE',p.relative_to(root),len(d))
        idx=d.find(b'authcgi')
        if idx<0: idx=d.find(b'DocumentRoot')
        print(d[max(0,idx-300):idx+700].decode('utf-8','replace'))
