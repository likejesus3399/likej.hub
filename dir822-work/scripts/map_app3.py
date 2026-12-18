import pathlib,re
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus\\app.js')
L=p.read_text(encoding='utf-8').splitlines()
for i,l in enumerate(L,1):
    if 'LOADERS' in l or 'RENDERERS' in l or "clients:" in l or "PAGE_META" in l:
        print(i,l[:260])
