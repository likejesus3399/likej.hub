import pathlib,re
d=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin').read_bytes()
for term in [b'FWUPDATER', b'about to write', b'/dev/mtdblock', b'mtdblock/1', b'FIRMWARE', b'seama']:
    for m in list(re.finditer(re.escape(term),d))[:4]:
        i=m.start()
        seg=d[max(0,i-120):i+260]
        print('---',term,i)
        print(''.join(chr(c) if 32<=c<127 else '.' for c in seg))
