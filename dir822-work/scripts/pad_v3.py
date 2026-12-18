import pathlib,struct,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')
d=(b/'rootfs_nostock.squashfs').read_bytes()
print('squashfs',hex(len(d)),'used',hex(struct.unpack('<Q',d[40:48])[0]),'inodes',struct.unpack('<I',d[4:8])[0])
assert len(d)<=0x53d000
r=d+b'\x00'*(0x53d000-len(d))
(b/'r.bin').write_bytes(r)
print('r.bin md5',hashlib.md5(r).hexdigest(),len(r))
