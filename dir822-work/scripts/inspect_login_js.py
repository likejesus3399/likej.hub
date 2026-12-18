import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\login.htm')
t=p.read_text(encoding='utf-8')
print(t[4000:])
