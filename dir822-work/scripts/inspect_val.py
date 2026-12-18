import pathlib
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\web')
for p in root.rglob('*'):
    if not p.is_file(): continue
    if p.suffix.lower() not in ('.html','.js','.htm','.php'): continue
    try: t=p.read_text(errors='replace')
    except: continue
    i=t.find('checkIPFormat')
    if i>=0 and 'validate' not in str(p):
        print('FILE',p.relative_to(root),i)
        print(t[max(0,i-1200):i+2400])
        break
