import pathlib,hashlib
d=pathlib.Path(r'G:\impl\likej.hub\dir822-work\backup\dir822-full-flash-8MB.bin').read_bytes()
print('len',len(d))
for off in [0x50000,0x80000,0]:
    print(hex(off), hashlib.sha256(d[off:off+0x780000]).hexdigest())
