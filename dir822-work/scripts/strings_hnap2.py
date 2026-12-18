import pathlib,re
d=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin').read_bytes()
for m in re.finditer(rb'[ -~]{4,}',d):
    if 0x25000 <= m.start() <= 0x29500:
        print(hex(m.start()),repr(m.group().decode('latin1')[:400]))
