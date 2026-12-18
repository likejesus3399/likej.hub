import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for n in ['pad_v6.py','prep_v6_build.py']:
    p=b/'scripts'/n
    print('===',n,'===')
    print(p.read_text(encoding='utf-8'))
print('=== README ===')
print((b/'docs'/'README.md').read_text(encoding='utf-8'))
