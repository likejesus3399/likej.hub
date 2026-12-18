from elftools.elf.elffile import ELFFile
import pathlib
p=r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\cgibin'
d=pathlib.Path(p).read_bytes()
f=open(p,'rb'); e=ELFFile(f)
dyn=e.get_section_by_name('.dynsym')
# find GOT relocs
relsec=e.get_section_by_name('.rel.dyn')
for secname in ['.rel.dyn','.rel.plt']:
    sec=e.get_section_by_name(secname)
    if not sec: continue
    for r in sec.iter_relocations():
        rl=r['r_offset']; sym=r['r_info_sym']
        if 0x439b00<=rl<=0x43a000:
            print(secname,hex(rl),dyn.get_symbol(sym).name if sym else '')
def s(off):
    b=d[off:off+120].split(b'\\0')[0]
    return repr(b)
for off in [0x26510,0x26520,0x2652c,0x26534,0x2653c,0x26544,0x26550,0x25000]:
    print(hex(off),s(off))
