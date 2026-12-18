from capstone import *
from elftools.elf.elffile import ELFFile
import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\usr\sbin\mfcd')
with open(p,'rb') as f:
    e=ELFFile(f)
    txt=e.get_section_by_name('.text'); txtd=txt.data(); txta=txt['sh_addr']; txtoff=txt['sh_offset']
    print('text',hex(txta),hex(txtoff),hex(len(txtd)))
    for seg in e.iter_segments():
        if seg['p_type']=='PT_LOAD': print('seg',hex(seg['p_vaddr']),hex(seg['p_offset']),hex(seg['p_filesz']))
md=Cs(CS_ARCH_MIPS, CS_MODE_MIPS32|CS_MODE_BIG_ENDIAN)
for i in md.disasm(txtd, txta):
    if 0x400d20 <= i.address < 0x40135c:
        print(f'{i.address:08x}: {i.mnemonic:8} {i.op_str}')
