from capstone import *
from elftools.elf.elffile import ELFFile
import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\usr\sbin\mfcd')
with open(p,'rb') as f:
    e=ELFFile(f)
    txt=e.get_section_by_name('.text'); txtd=txt.data(); txta=txt['sh_addr']
    ro=e.get_section_by_name('.rodata'); rod=ro.data(); roa=ro['sh_addr']
md=Cs(CS_ARCH_MIPS, CS_MODE_MIPS32|CS_MODE_BIG_ENDIAN)
ins=list(md.disasm(txtd, txta))
# dump functions between 0x400d20 and 0x40135c
for i in ins:
    if 0x400d20 <= i.address < 0x40135c:
        print(f'{i.address:08x}: {i.mnemonic:8} {i.op_str}')
