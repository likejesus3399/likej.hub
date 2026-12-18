import pathlib,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
full=(b/'backup'/'dir822-full-flash-8MB.bin').read_bytes()
up=(b/'extracted'/'up.bin').read_bytes()
seama=(b/'extracted'/'custom_fixed.seama').read_bytes()
m1_orig=full[0x50000:0x7d0000]
print('local up md5',hashlib.md5(up).hexdigest())
print('m1_orig md5',hashlib.md5(m1_orig).hexdigest())
print('orig tail nonzero after 0x68d060:', any(m1_orig[0x68d060:]), 'tail len', len(m1_orig)-0x68d060, 'seama len',len(seama),hex(len(seama)))
print('up tail nonzero after 0x68d060:', any(up[0x68d060:]))
for off in [0]:
    c=bytearray(m1_orig); c[off:off+len(seama)]=seama; print('orig tail + seama md5',hashlib.md5(c).hexdigest())
    c2=bytearray(b'\x00'*len(m1_orig)); c2[off:off+len(seama)]=seama; print('zero tail + seama md5',hashlib.md5(c2).hexdigest())
print('seama md5',hashlib.md5(seama).hexdigest())
