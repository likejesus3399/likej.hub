import pathlib,re
d=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\usr\\sbin\\mfcd').read_bytes()
for m in re.finditer(rb'[ -~]{3,}',d):
    print(hex(m.start()),repr(m.group().decode('latin1')))
