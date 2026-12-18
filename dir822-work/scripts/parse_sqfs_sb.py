import pathlib, struct, lzma
fmt='<5I6H8Q'
names=['magic','inodes','mkfs_time','block_size','fragments','compression','block_log','flags','no_ids','s_major','s_minor','root_inode','bytes_used','id_table_start','xattr_id_table_start','inode_table_start','directory_table_start','fragment_table_start','lookup_table_start']
for name in ['rootfs.squashfs','rootfs_rebuilt.squashfs']:
    d=(pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')/name).read_bytes()
    vals=struct.unpack(fmt,d[:96])
    print('===',name,len(d))
    for n,v in zip(names,vals): print(' ',n,hex(v))
    for label,off in [('inode',vals[15]),('dir',vals[16]),('frag',vals[17]),('lookup',vals[18])]:
        if off and off<len(d):
            hdr=struct.unpack('<H',d[off:off+2])[0]
            print(' ',label,hex(off),'hdr',hex(hdr),'data',d[off+2:off+2+min(20,hdr&0x7fff)].hex())
