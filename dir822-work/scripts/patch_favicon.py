import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
for n in ['login.htm','login.html','index.htm','index.html']:
    p=base/n
    t=p.read_text(encoding='utf-8')
    if 'rel="icon"' not in t:
        t=t.replace('<link rel="stylesheet" href="styles.css">','<link rel="icon" href="data:,">\n  <link rel="stylesheet" href="styles.css">',1)
        p.write_text(t,encoding='utf-8',newline='\n')
        print('patched',n,len(t))
