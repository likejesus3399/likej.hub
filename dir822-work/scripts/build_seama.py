import pathlib, hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')
up=(b/'up.bin').read_bytes()  # custom rootfs at relative 0x150060, length 0x780000
print('up len',len(up),hex(len(up)))
# parse seama original header in up
h=bytearray(up[:0x40])
magic=bytes(h[:4]); meta_len=int.from_bytes(h[4:8],'big'); payload_len=int.from_bytes(h[8:12],'big')
print('magic',magic.hex(),'meta_len',hex(meta_len),'payload_len',hex(payload_len))
end=0x1c+meta_len+payload_len
print('seama end',hex(end), 'mtd1 len',hex(len(up)))
assert end==0x68d060
payload=up[0x1c+meta_len:end]
md5=hashlib.md5(payload).digest()
print('new md5',md5.hex(),'old',bytes(h[12:28]).hex())
h[12:28]=md5
custom=bytes(h)+up[0x40:end]
assert hashlib.md5(custom[0x40:]).digest()==md5
(b/'custom_fixed.seama').write_bytes(custom)
print('custom_fixed.seama',len(custom),hex(len(custom)),hashlib.sha256(custom).hexdigest())
# original seama
flash=pathlib.Path(r'G:\impl\likej.hub\dir822-work\backup\dir822-full-flash-8MB.bin').read_bytes()
orig=flash[0x50000:0x50000+end]
(b/'orig_fixed.seama').write_bytes(orig)
print('orig_fixed.seama',len(orig),hashlib.sha256(orig).hexdigest())
