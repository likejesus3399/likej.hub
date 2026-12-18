import pathlib, re
b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
for p in ['usr/sbin/flash','usr/sbin/seama','usr/sbin/encimg','usr/sbin/fwupdater','usr/sbin/fw_upgrade','bin/dd','usr/bin/dd','bin/busybox','usr/bin/busybox','sbin/busybox']:
    fp=b/p
    print(p, fp.exists(), fp.stat().st_size if fp.exists() else '')
for p in ['usr/sbin/flash','usr/sbin/seama','usr/sbin/encimg']:
    fp=b/p
    if fp.exists():
        d=fp.read_bytes()
        strs=[m.group().decode('latin1') for m in re.finditer(rb'[ -~]{4,}',d)]
        print('===',p,len(d))
        print(' | '.join(strs[:100])[:3500])
        print('--- tail:', ' | '.join(strs[-50:])[:2000])
