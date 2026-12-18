import pathlib
d=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\cgibin').read_bytes()
for off in range(0x25d00,0x25d60):
    pass
for a in [0x425d08,0x425db4,0x425d20,0x425d28,0x425d2c,0x425d30,0x425d34,0x426424]:
    off=a-0x400000
    print(hex(a), repr(d[off:off+60].split(b'\\0')[0]))
