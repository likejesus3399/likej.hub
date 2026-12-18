import pathlib,re,sys
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for rel in ['usr/sbin/encimg','htdocs/cgibin','usr/sbin/rgbin','usr/sbin/flash','usr/sbin/mfcd']:
    p=root/rel
    d=p.read_bytes()
    print('='*20, rel, len(d), d[:16].hex())
    ss=re.findall(rb'[ -~]{4,}', d)
    for s in ss:
        t=s.decode('latin1')
        if rel=='usr/sbin/encimg' or any(k in t.lower() for k in ['firmware','seama','encimg','update','image','sign','mtd','upgrade','reboot','config','telnet','password','hnap']):
            print(t[:200])
