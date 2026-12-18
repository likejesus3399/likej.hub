import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
print((root/'etc/init0.d/S24sealpac.sh').read_text(errors='replace')[:2000])
print('==== references to htdocs/web in etc/htdocs outside web')
pat=re.compile(r'/htdocs/web[^\s"\'<>]*')
for base in [root/'etc', root/'htdocs']:
    for p in base.rglob('*'):
        if not p.is_file(): continue
        if 'htdocs/web' in str(p): continue
        if p.is_symlink(): continue
        try: t=p.read_text(errors='replace')
        except: continue
        ms=set(pat.findall(t))
        if ms:
            # filter those pointing to files we might delete
            rel=[m for m in ms if any(x in m for x in ['/js/','/css/','/image/','/webaccess/','/config/','.html'])]
            if rel:
                print(p.relative_to(root), sorted(rel)[:8])
