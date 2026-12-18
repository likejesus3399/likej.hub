import pathlib, os, sys, lzma
from PySquashfsImage import SquashFsImage
from PySquashfsImage import compressor as cmpmod

class LZMACompressor:
    name='lzma'
    def __init__(self): self._lib=lzma
    def uncompress(self, src, size, outsize):
        try:
            return lzma.decompress(src)
        except Exception as e:
            # try raw? standard squashfs lzma blocks sometimes have 5-byte props + 8-byte size
            raise
cmpmod.compressors[2]=LZMACompressor

src=pathlib.Path(r'G:\impl\likej.hub\dir822-work\backup\dir822-full-flash-8MB.bin')
out=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs.squashfs')
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
d=src.read_bytes()[0x1a0060:0x1a0060+0x53d000]
out.write_bytes(d)
root.mkdir(parents=True,exist_ok=True)
fd=open(out,'rb')
img=SquashFsImage(fd, offset=0)
n=0
for f in img:
    p=root/f.path.lstrip('/')
    if f.is_dir:
        p.mkdir(parents=True,exist_ok=True)
    elif f.is_file:
        p.parent.mkdir(parents=True,exist_ok=True)
        p.write_bytes(f.read_bytes())
        n+=1
    elif f.is_symlink:
        p.parent.mkdir(parents=True,exist_ok=True)
        if p.exists() or p.is_symlink(): p.unlink()
        try: p.symlink_to(f.readlink())
        except Exception as e: print('symlink fail',f.path,e)
    else:
        print('other',f.path,type(f))
print('extracted files',n)
