import lzma, os, pathlib, sys, collections
from PySquashfsImage import SquashFsImage
from PySquashfsImage import compressor as cm
class LZ:
    def uncompress(self,src,size,outsize): return lzma.decompress(src)
cm.compressors[2]=LZ
imgp=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs.squashfs')
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
out=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs.list')
img=SquashFsImage(open(imgp,'rb'))
def q(s):
    if not s or any(c in s for c in ' \t\n\r"\\\'') or any(ord(c)<32 or ord(c)>126 for c in s):
        return '"' + s.replace('\\','\\\\').replace('"','\\"') + '"'
    return s
entries=[]
inodes=collections.defaultdict(list)
for f in img.root.riter():
    if f.path == '/': continue
    rel=f.path.lstrip('/')
    mode=f.mode & 0o7777
    inodes[getattr(f._inode,'inode_number',None)].append(f.path)
    if f.is_dir:
        entries.append(('dir',rel,mode,f.uid,f.gid))
    elif f.is_file:
        entries.append(('file',rel,mode,f.uid,f.gid,rel))
    elif f.is_symlink:
        entries.append(('slink',rel,mode,f.uid,f.gid,f.readlink()))
    elif type(f).__name__=='CharacterDevice':
        entries.append(('nod',rel,mode,f.uid,f.gid,'c',f.major,f.minor))
    elif type(f).__name__=='BlockDevice':
        entries.append(('nod',rel,mode,f.uid,f.gid,'b',f.major,f.minor))
    else:
        print('UNKNOWN',type(f).__name__,f.path)
# sort by depth then path for dirs before children
entries.sort(key=lambda e:(e[1].count('/') + (0 if e[0]=='dir' else 1), e[1]))
with open(out,'w',encoding='utf-8',newline='\n') as fp:
    for e in entries:
        if e[0]=='dir':
            fp.write(f'dir {q("/"+e[1])} {e[2]:04o} {e[3]} {e[4]}\n')
        elif e[0]=='file':
            fp.write(f'file {q("/"+e[1])} {e[2]:04o} {e[3]} {e[4]} {q(e[5])}\n')
        elif e[0]=='slink':
            fp.write(f'slink {q("/"+e[1])} {e[2]:04o} {e[3]} {e[4]} {q(e[5])}\n')
        elif e[0]=='nod':
            fp.write(f'nod {q("/"+e[1])} {e[2]:04o} {e[3]} {e[4]} {e[5]} {e[6]} {e[7]}\n')
print('entries',len(entries))
# duplicate inode check
dups={k:v for k,v in inodes.items() if k is not None and len(v)>1}
print('duplicate inodes',len(dups))
for k,v in list(dups.items())[:10]: print(k,v)
# special characters
print('nonascii', [e[1] for e in entries if any(ord(c)>126 for c in e[1])][:5])
print('with space', [e[1] for e in entries if ' ' in e[1]][:10])
