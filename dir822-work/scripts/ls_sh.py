import pathlib
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
for n in ['bin/sh','bin/busybox','bin/grep','bin/sed','bin/mkdir']:
    p=root/n
    print(n,'islink',p.is_symlink(),'->',p.readlink() if p.is_symlink() else '')
