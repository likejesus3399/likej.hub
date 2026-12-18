import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for p in root.rglob('*'):
    if not p.is_file(): continue
    if p.suffix.lower() not in ('.sh','.rc','.conf','') and 'init' not in str(p).lower(): continue
    try: t=p.read_text(errors='replace')
    except: continue
    if 'htdocs' in t and len(t)<200000:
        for line in t.splitlines():
            if 'htdocs' in line:
                print(str(p.relative_to(root)), '::', line.strip()[:200])
