import pathlib,re
b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\bin\\busybox').read_bytes()
print('size',len(b))
for m in re.finditer(rb'BusyBox v[^\\x00]{0,80}', b):
    print(m.group(0).decode('latin-1'))
for name in [b'ash',b'hush',b'sh',b'msh',b'bash',b'f()']:
    print(name, name in b)
