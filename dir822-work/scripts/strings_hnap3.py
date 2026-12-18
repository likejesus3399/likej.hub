import pathlib,re
d=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin').read_bytes()
for m in re.finditer(rb'[ -~]{3,}',d):
    if 0x27f00 <= m.start() <= 0x29600:
        print(hex(m.start()),repr(m.group().decode('latin1')[:400]))
