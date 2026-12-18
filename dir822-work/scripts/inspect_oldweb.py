import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
web=root/'htdocs'/'web'
print('TOP WEB:', sorted(p.name + ('/' if p.is_dir() else '') for p in web.iterdir()))
for n in ['index.html','index.htm','login.html','login.htm']:
    p=web/n
    if p.exists():
        d=p.read_bytes()
        print('=== root file',n,len(d),d[:600])
info=web/'info'
if info.exists(): print('INFO:', sorted(p.name for p in info.iterdir())[:50])
print('=== search httpd configs referencing htdocs/web or authcgi')
for p in (root/'etc').rglob('*'):
    if not p.is_file(): continue
    try: t=p.read_text(errors='replace')
    except: continue
    if 'htdocs/web' in t or 'authcgi' in t:
        print('FILE',p.relative_to(root))
        for line in t.splitlines():
            if 'htdocs' in line or 'authcgi' in line or 'DocumentRoot' in line or 'docroot' in line.lower():
                print('  ',line[:200])
