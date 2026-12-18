import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
for p in root.rglob('*'):
    if not p.is_file() or p.suffix.lower() not in ('.html','.js','.htm','.php','.css'): continue
    try: t=p.read_text(errors='replace')
    except: continue
    if 'MacList.json' in t:
        print('REF',p.relative_to(root))
        i=t.find('MacList.json')
        print(t[max(0,i-300):i+300])
print('locales:', [(x.name,x.stat().st_size) for x in sorted((root/'js'/'localization').glob('*.js'))])
print('eth langs:', pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\etc\config\langs').read_text(errors='replace')[:500])
