import pathlib,hashlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for f in ['etc/init0.d/S80mfcd.sh','etc/init0.d/S80telnetd.sh','etc/events/checktelnetd.sh','usr/sbin/mfcd']:
    p=root/f
    st=p.stat()
    print(f, st.st_size, int(st.st_mtime), hashlib.sha256(p.read_bytes()).hexdigest()[:16])
print('all mtimes count:', len(set(int(p.stat().st_mtime) for p in root.rglob('*') if p.is_file())))
