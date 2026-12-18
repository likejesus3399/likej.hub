from capstone import *
from elftools.elf.elffile import ELFFile
import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\usr\sbin\mfcd')
with open(p,'rb') as f:
    e=ELFFile(f)
    txt=e.get_section_by_name('.text'); txtd=txt.data(); txta=txt['sh_addr']
    ro=e.get_section_by_name('.rodata'); rod=ro.data(); roa=ro['sh_addr']
    got=e.get_section_by_name('.got'); gotd=got.data(); gota=got['sh_addr']
    # map got values maybe relocations absent; .got contains offsets? print nonzero
    print('GOT nonzero:')
    for i in range(0,len(gotd),4):
        v=int.from_bytes(gotd[i:i+4],'big')
        if v: print(hex(gota+i), hex(v))
md=Cs(CS_ARCH_MIPS, CS_MODE_MIPS32|CS_MODE_BIG_ENDIAN)
ins=list(md.disasm(txtd, txta))
for i in ins:
    if 0x40135c <= i.address < 0x401e70:
        print(f'{i.address:08x}: {i.mnemonic:8} {i.op_str}')
