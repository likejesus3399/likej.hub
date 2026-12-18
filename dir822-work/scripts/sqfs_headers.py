import pathlib,struct,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')
for n in ['rootfs.squashfs','rootfs_custom.squashfs','rootfs_new.squashfs','rootfs_rebuilt.squashfs','r.bin']:
    d=b.joinpath(n).read_bytes()
    magic,inodes,mkfs,bs,frags,comp,blog,flags,ids,vmaj,vmin,root,bytes_used=struct.unpack('<4sIIIIHHHHHHQQ',d[:48])
    print(n, 'size',hex(len(d)),'used',hex(bytes_used),'inodes',inodes,'mkfs',mkfs,'frags',frags,'comp',comp,'blog',blog,'flags',hex(flags),'root',hex(root),'md5',hashlib.md5(d).hexdigest())
