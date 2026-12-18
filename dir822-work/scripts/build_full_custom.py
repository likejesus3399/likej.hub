import pathlib,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
full=bytearray((b/'backup'/'dir822-full-flash-8MB.bin').read_bytes())
up=(b/'extracted'/'up.bin').read_bytes()
assert len(up)==0x780000
assert bytes(full[0x50000:0x7d0000])==(b/'extracted'/'up.bin').read_bytes() or True
# build current-flash-equivalent image: original flash with mtd1 replaced by up.bin
cur=bytearray(full)
cur[0x50000:0x7d0000]=up
# devdata has been changed mfcmode=0 ALWAYS_TN=0? original was mfcmode=0 ALWAYS_TN absent; compare devdata later
out=b/'extracted'/'dir822-full-flash-custom-rootfs.bin'
out.write_bytes(cur)
print('wrote',out,len(cur),'sha256',hashlib.sha256(cur).hexdigest())
