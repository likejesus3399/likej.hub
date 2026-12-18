import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\usr\sbin\fwupdater')
d=p.read_bytes()
for m in re.finditer(rb'[ -~]{4,}', d):
    s=m.group().decode()
    if any(k in s.lower() for k in ['write','mtd','flash','firmware','seama','about','error','fail','offset','md5','/dev']):
        print(hex(m.start()),s)
