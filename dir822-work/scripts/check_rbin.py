import pathlib
b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted')
r=(b/'r.bin').read_bytes(); sq=(b/'rootfs_custom.squashfs').read_bytes()
print(len(r),len(sq),hex(len(r)),hex(len(sq)))
tail=r[len(sq):]
print('tail len',len(tail),'uniq',set(tail),tail[:16].hex())
# check up.bin rootfs start
up=(b/'up.bin').read_bytes()
rel=0x150060
print('r match up?',up[rel:rel+len(r)]==r)
