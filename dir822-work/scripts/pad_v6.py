import pathlib,hashlib,struct
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
sq=(b/'extracted'/'rootfs_nostock.squashfs').read_bytes()
used=struct.unpack('<Q',sq[40:48])[0]
print('sq size',hex(len(sq)),'used',hex(used),'inodes',struct.unpack('<I',sq[4:8])[0])
assert len(sq)<=0x53d000 and used<=0x53d000
rbin=sq + b'\x00'*(0x53d000-len(sq))
(b/'extracted'/'r.bin').write_bytes(rbin)
print('r.bin md5',hashlib.md5(rbin).hexdigest(),'len',len(rbin))
