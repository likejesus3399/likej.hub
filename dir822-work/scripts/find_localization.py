import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for p in root.rglob('*'):
    if not p.is_file() or p.suffix.lower() not in ('.html','.js','.htm','.php','.sh'): continue
    try: t=p.read_text(errors='replace')
    except: continue
    if 'localization/' in t or 'localization' in t and 'lang' in t:
        i=t.find('localization/')
        if i<0: i=t.find('localization')
        print('REF',p.relative_to(root))
        print(t[max(0,i-250):i+450].replace('\n',' '))
        print('---')
