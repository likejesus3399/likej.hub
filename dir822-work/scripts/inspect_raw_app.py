import pathlib
t=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8')
for kw in ['10080','block-client','blockTimer = null','async function navigate']:
    print('---', kw)
    for i,l in enumerate(t.splitlines(),1):
        if kw in l:
            print(i, repr(l[:400]))
