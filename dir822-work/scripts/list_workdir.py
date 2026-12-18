import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for p in sorted(b.iterdir()):
    print(p.name, 'DIR' if p.is_dir() else p.stat().st_size)
print('--- scripts ---')
for p in sorted((b/'scripts').iterdir()):
    print(p.name, p.stat().st_size)
