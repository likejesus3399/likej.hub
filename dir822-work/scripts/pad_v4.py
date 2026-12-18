import pathlib,hashlib,struct
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')
sq=(b/'rootfs_nostock.squashfs').read_bytes()
print('sqfs len',len(sq),hex(len(sq)),'used',hex(struct.unpack('<Q',sq[40:48])[0]))
assert len(sq)<=0x53d000
r=sq+b'\x00'*(0x53d000-len(sq))
(b/'r.bin').write_bytes(r)
print('r.bin len',len(r),'md5',hashlib.md5(r).hexdigest())
