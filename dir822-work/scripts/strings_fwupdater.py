import pathlib,re
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
for name in ['usr/sbin/fwupdater','sbin/fwupdater','usr/bin/fwupdater']:
    p=root/name
    if p.exists():
        d=p.read_bytes(); print('FOUND',name,len(d))
        for m in re.finditer(rb'[ -~]{4,}',d):
            s=m.group().decode('latin1')
            if any(k in s.lower() for k in ['mtd','firm','seama','upgrade','encrypt','usage','-','flash','/tmp','/var']): print(hex(m.start()),repr(s[:250]))
