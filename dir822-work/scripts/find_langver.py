import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for p in root.rglob('*'):
    if not p.is_file() or p.suffix.lower() not in ('.html','.js','.htm','.php','.sh'): continue
    try: t=p.read_text(errors='replace')
    except: continue
    if 'localization/version' in t or 'localization/builddate' in t or 'LANG_VER' in t or 'langPack' in t and 'version' in t:
        print('REF',p.relative_to(root))
        for term in ['localization/version','localization/builddate']:
            i=t.find(term)
            if i>=0: print(' ',t[max(0,i-200):i+300].replace('\n',' '))
print('old files exist elsewhere?')
for f in ['rootfs.squashfs']:
    pass
