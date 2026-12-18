import pathlib,struct
d=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\cgibin').read_bytes()
e_phoff=struct.unpack_from('>I',d,0x1c)[0]; e_phentsize=struct.unpack_from('>H',d,0x2a)[0]; e_phnum=struct.unpack_from('>H',d,0x2c)[0]
segs=[]
for i in range(e_phnum):
    off=e_phoff+i*e_phentsize
    p_type,p_offset,p_vaddr,p_paddr,p_filesz,p_memsz,p_flags,p_align=struct.unpack_from('>8I',d,off)
    if p_type==1: segs.append((p_vaddr,p_offset,p_filesz))
print('segs',[(hex(a),hex(b),hex(c)) for a,b,c in segs])
def readv(addr,n):
    for v,o,s in segs:
        if v<=addr<v+s: return d[o+addr-v:o+addr-v+n]
for a in [0x407660,0x407664,0x407668,0x407674,0x407678]:
    b=readv(a,4); print(hex(a),b.hex(), hex(struct.unpack('>I',b)[0]))
