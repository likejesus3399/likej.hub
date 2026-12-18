import pathlib,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
up=(b/'extracted'/'up.bin').read_bytes()
seama=(b/'extracted'/'custom_fixed.seama').read_bytes()
full=(b/'backup'/'dir822-full-flash-8MB.bin').read_bytes()
m1_orig=bytearray(full[0x50000:0x7d0000])
print('up[:64] md5',hashlib.md5(up[:64]).hexdigest())
print('up[0x150000:] md5',hashlib.md5(up[0x150000:]).hexdigest(), 'len',len(up[0x150000:]))
print('seama[:64] md5',hashlib.md5(seama[:64]).hexdigest())
# candidate: original m1 with seama written at offset 0x150060? no
# candidate: fwupdater zeros from 0x68d060 then writes seama at start and erased tail? d99?
for tail_mode in ['zero','ff','orig']:
    c=bytearray(len(m1_orig))
    if tail_mode=='orig': c[:]=m1_orig
    elif tail_mode=='ff': c[:]=b'\xff'*len(c)
    c[:len(seama)]=seama
    # maybe erases only 0x68d060? try tail untouched length
    print(tail_mode,hashlib.md5(c).hexdigest())
# try writing seama at offset 0 of m1 with rest zero but length seama only? md5 of seama
# try m1 full flash context: rootfs at 0x1a0060 in full flash slice? 
c=bytearray(full); c[0x50000:0x50000+len(seama)]=seama
print('full flash with seama slice md5',hashlib.md5(c).hexdigest())
