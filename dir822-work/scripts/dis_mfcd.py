from capstone import *
from elftools.elf.elffile import ELFFile
import pathlib,struct,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\usr\sbin\mfcd')
with open(p,'rb') as f:
    e=ELFFile(f)
    def secdata(name): return e.get_section_by_name(name)
    ro=secdata('.rodata'); rod=ro.data(); roa=ro['sh_addr']
    txt=secdata('.text'); txtd=txt.data(); txta=txt['sh_addr']
print('RODATA:')
for m in re.finditer(rb'[ -~]{3,}', rod):
    print(hex(roa+m.start()), m.group().decode())
md=Cs(CS_ARCH_MIPS, CS_MODE_MIPS32|CS_MODE_BIG_ENDIAN)
md.detail=True
ins=list(md.disasm(txtd, txta))
print('first 60:')
for i in ins[:60]:
    print(hex(i.address), i.mnemonic, i.op_str)
