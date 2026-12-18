import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
for n in ['login.htm','login.html','index.htm','index.html']:
    p=base/n
    print('=====',n, p.stat().st_size)
    print(p.read_text(encoding='utf-8')[:900])
