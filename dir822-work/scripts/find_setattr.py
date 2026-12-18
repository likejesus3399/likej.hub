import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs')
for p in root.rglob('*.php'):
    try: t=p.read_text(errors='replace')
    except: continue
    if 'setattr(' in t and '"get"' in t:
        print('##',p.relative_to(root))
        for i,l in enumerate(t.splitlines()):
            if 'setattr(' in l or ('get(' in l and i<200):
                print(i+1,l)
        break
