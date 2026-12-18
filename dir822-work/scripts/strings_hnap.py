import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin')
d=p.read_bytes()
for m in re.finditer(rb'[ -~]{4,}',d):
    s=m.group().decode('latin1')
    if any(k in s.lower() for k in ['login','hmac','challenge','private','publickey','cookie','account','/device/account','password','shadow','passwd']):
        print(hex(m.start()),repr(s[:300]))
