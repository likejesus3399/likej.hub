import sys
from elftools.elf.elffile import ELFFile
p=r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin'
f=open(p,'rb'); e=ELFFile(f)
for secname in ['.dynsym','.symtab']:
    sec=e.get_section_by_name(secname)
    if not sec: continue
    for i in range(sec.num_symbols()):
        s=sec.get_symbol(i)
        if any(k in s.name for k in sys.argv[1:]): print(secname,hex(s.entry.st_value),s.name)
# needed libs
dynstr=e.get_section_by_name('.dynstr').data()
for tag in e.get_section_by_name('.dynamic').iter_tags():
    if tag.entry.d_tag=='DT_NEEDED':
        off=tag.entry.d_val; end=dynstr.find(b'\0',off); print('NEEDED',dynstr[off:end].decode())
