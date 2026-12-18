import pathlib
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
for f in ['usr/sbin/xmldbc','usr/sbin/mfcd','usr/sbin/devconf','usr/sbin/devdata','usr/sbin/httpd']:
    p=root/f
    print(f, p.exists(), p.is_file(), p.is_symlink(), p.stat().st_size if p.exists() else None)
    if p.is_symlink(): print(' ->', p.readlink())
