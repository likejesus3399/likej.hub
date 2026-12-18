import pathlib,re
d=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\cgibin').read_bytes()
start=0x25b00; end=0x26560
i=start
while i<end:
    if 32<=d[i]<127:
        j=i
        while j<end and 32<=d[j]<127: j+=1
        if j-i>=2:
            print(hex(0x400000+i), repr(d[i:j].decode()))
        i=j
    else: i+=1
