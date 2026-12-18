import pathlib,sys,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
pat=sys.argv[1].encode()
for p in root.rglob('*'):
    if not p.is_file(): continue
    try: b=p.read_bytes()
    except: continue
    if pat in b:
        print(p.relative_to(root))
        for m in list(re.finditer(re.escape(pat),b))[:3]:
            s=max(0,m.start()-100); e=min(len(b),m.end()+160)
            print(' ',repr(b[s:e]))
