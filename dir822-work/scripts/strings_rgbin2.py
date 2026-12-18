import pathlib,re
d=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\usr\\sbin\\rgbin').read_bytes()
for pat in [b'no signature specified', b'fwupdater', b'FWUPDATER', b'Usage: encimg', b'/var/firmware.seama', b'encimg']:
    print('===',pat)
    for m in list(re.finditer(re.escape(pat),d))[:5]:
        s=max(0,m.start()-220); e=min(len(d),m.end()+400)
        print(hex(m.start()), repr(d[s:e]))
