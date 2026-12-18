import sys, pathlib, re
try:
    import elftools, capstone
    print('ok libs')
except Exception as e:
    print('missing',e); sys.exit()
from elftools.elf.elffile import ELFFile
from capstone import Cs, CS_ARCH_MIPS, CS_MODE_MIPS32, CS_MODE_BIG_ENDIAN
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin')
data=p.read_bytes()
elf=ELFFile(open(p,'rb'))
symtab=elf.get_section_by_name('.symtab')
print('symtab',symtab)
if symtab:
    for s in symtab.iter_symbols():
        if any(k in s.name for k in ['fwupdater','seama','write','mtd','upgrade','main']):
            print(s.name, hex(s['st_value']), s['st_size'])
