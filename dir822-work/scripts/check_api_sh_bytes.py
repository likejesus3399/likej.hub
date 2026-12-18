import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\nexustest_stage\api.sh')
b=p.read_bytes()
print(repr(b[:320]))
print('newlines', b.count(b'\n'), 'CR', b.count(b'\r'))
