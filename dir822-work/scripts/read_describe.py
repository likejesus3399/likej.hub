import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')
for n in ['orig.describe','rebuilt.describe']:
    p=b/n
    print('=====',n,p.exists())
    if p.exists(): print(p.read_text(errors='replace')[:3000])
