import pathlib,hashlib
d=pathlib.Path(r'G:\impl\likej.hub\dir822-work\backup\dir822-full-flash-8MB.bin').read_bytes()
for pat in [b'--PaCkImGs--']:
    idx=0
    while True:
        i=d.find(pat,idx)
        if i<0: break
        print(pat,hex(i),d[i-16:i+48])
        idx=i+1
for off in [0x1a0060,0x1a0000,0x1a0040]:
    print(hex(off), hashlib.sha256(d[off:off+0x53d000]).hexdigest())
print('bytes 0x1a0000',d[0x1a0000:0x1a0060].hex())
print('mtd1 root offset if mtd1 0x50000:', hex(0x1a0060-0x50000), hex((0x1a0060-0x50000)+0x53d000))
