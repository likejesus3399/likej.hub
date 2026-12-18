import pathlib,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
full=(b/'backup'/'dir822-full-flash-8MB.bin').read_bytes()
r=(b/'extracted'/'r.bin').read_bytes()
assert len(r)==0x53d000
m1=bytearray(full[0x50000:0x7d0000])
assert len(m1)==0x780000
rel=0x1a0060-0x50000
assert m1[rel:rel+0x53d000]==full[0x1a0060:0x1a0060+0x53d000]
m1[rel:rel+len(r)]=r
old=full[0x50000:0x7d0000]
diffs=[i for i,(a,c) in enumerate(zip(old,m1)) if a!=c]
print('diff count',len(diffs),'min',hex(min(diffs)),'max',hex(max(diffs)))
assert min(diffs)>=rel and max(diffs)<rel+len(r)
(b/'extracted'/'up.bin').write_bytes(m1)
print('up.bin',len(m1),hashlib.sha256(m1).hexdigest())
assert m1[rel:rel+4]==b'hsqs'
