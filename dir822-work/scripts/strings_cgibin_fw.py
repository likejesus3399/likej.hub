import pathlib,re
d=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\cgibin').read_bytes()
for m in re.finditer(rb'[ -~]{4,}',d):
    s=m.group().decode('latin1')
    if any(k in s.lower() for k in ['fwupdat','encimg','signature','seama','usage:','firmware']):
        print(hex(m.start()),repr(s[:300]))
