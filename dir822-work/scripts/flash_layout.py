import pathlib,struct
b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work')
full=(b/'backup'/'dir822-full-flash-8MB.bin').read_bytes()
print('full len',len(full),hex(len(full)))
# find all hsqs and seama magic
magic=bytes.fromhex('5ea3a417')
i=0
print('SEAMA magic offsets:')
while True:
    i=full.find(magic,i)
    if i<0: break
    print(hex(i), full[i:i+16].hex()); i+=1
print('hsqs offsets:')
i=0
while True:
    i=full.find(b'hsqs',i)
    if i<0: break
    print(hex(i), 'mkfs', hex(struct.unpack('<I',full[i+8:i+12])[0]), 'bytes_used', hex(struct.unpack('<Q',full[i+40:i+48])[0]) if i+48<=len(full) else ''); i+=1
up=(b/'extracted'/'up.bin').read_bytes()
print('up head',up[:0x60].hex())
print('up 0x40 ascii',bytes(c if 32<=c<127 else 46 for c in up[0x40:0x100]))
print('up[0x40:0x44]',up[0x40:0x44].hex(),'0x150060',up[0x150060:0x150064])
# check flash[0x50000:0x7d0000] vs up_old?
print('up_old matches flash mtd1?', (b/'extracted'/'up_old.bin').read_bytes()==full[0x50000:0x7d0000])
# md5 of mtd0 in backup vs squashfs
sq=full[0x1a0060:0x1a0060+0x53d000]
print('sq len',len(sq),'magic',sq[:4])
