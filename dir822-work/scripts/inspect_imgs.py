import lzma, pathlib
from PySquashfsImage import SquashFsImage
from PySquashfsImage import compressor as cm
class LZ:
    def uncompress(self,src,size,outsize): return lzma.decompress(src)
cm.compressors[2]=LZ
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')
for n in ['rootfs.squashfs','rootfs_custom.squashfs','rootfs_new.squashfs','rootfs_rebuilt.squashfs']:
    try:
        img=SquashFsImage(open(b/n,'rb'))
        files=[f for f in img.riter()]
        print('===',n,'entries',len(files))
        for f in files:
            if f.path in ['/etc/init0.d/S80mfcd.sh','/etc/init0.d/S80telnetd.sh','/etc/events/checktelnetd.sh','/htdocs/web/nexus/api.php']:
                print(f.path, f.is_file, (f.read_bytes()[:200] if f.is_file else ''))
        # check superblock mkfs time via header bytes?
        d=open(b/n,'rb').read(96)
        import struct
        print('magic',d[:4], 'inodes',struct.unpack('<I',d[4:8])[0], 'mkfs_time',struct.unpack('<I',d[8:12])[0], 'block_size',struct.unpack('<I',d[12:16])[0], 'comp',struct.unpack('<H',d[20:22])[0])
    except Exception as e:
        print(n,'ERR',e)
