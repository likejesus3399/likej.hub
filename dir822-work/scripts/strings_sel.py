import re, pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for name in ['usr/sbin/flash','htdocs/cgibin','usr/sbin/rgbin','usr/sbin/encimg']:
    p=root/name
    d=p.read_bytes()
    ss=re.findall(rb'[ -~]{4,}', d)
    print('===',name,len(d))
    seen=set()
    for s in ss:
        st=s.decode('latin1')
        if any(k in st.lower() for k in ['mtd','flash','seama','upgrade','fwupdate','usage','erase','write','burn','image_sign','decrypt','/dev/']):
            if st not in seen:
                seen.add(st); print(st[:240])
