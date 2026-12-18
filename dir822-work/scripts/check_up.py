import pathlib,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
r=(b/'extracted'/'r.bin').read_bytes()
m=(b/'extracted'/'up.bin').read_bytes()
rel=0x1a0060-0x50000
print('r[:32]',r[:32].hex())
print('m[rel:rel+32]',m[rel:rel+32].hex())
print('equal',r[:32]==m[rel:rel+32], type(m[rel:rel+32]))
print('up sha',hashlib.sha256(m).hexdigest())
