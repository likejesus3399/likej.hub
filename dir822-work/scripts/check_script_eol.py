import pathlib
for n in ['blocklib.sh','blockd.sh']:
    b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus\\'+n).read_bytes()
    print(n,'len',len(b),'CRLF',b.count(b'\r\n'),'LF',b.count(b'\n'),'first120',b[:120])
