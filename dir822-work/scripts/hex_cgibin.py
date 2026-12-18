import pathlib
d=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\cgibin').read_bytes()
print(d[0x25d10:0x25d60].hex())
print(repr(d[0x25d10:0x25d60]))
