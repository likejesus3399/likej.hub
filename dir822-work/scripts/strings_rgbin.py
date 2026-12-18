import pathlib,re
d=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\usr\sbin\rgbin').read_bytes()
for m in re.finditer(rb'[ -~]{4,}',d):
    s=m.group().decode('latin1')
    if any(k in s.lower() for k in ['passwd','usr_','crypt','wburfe','usage','option','-','/device','/runtime','account','encrypt','decrypt']):
        print(hex(m.start()),repr(s[:300]))
