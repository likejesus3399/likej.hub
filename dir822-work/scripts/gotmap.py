from elftools.elf.elffile import ELFFile
p=r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin'
f=open(p,'rb'); e=ELFFile(f)
dyn=e.get_section_by_name('.dynsym')
gotbase=0x439b60
localno=11; gotsym=12
gotmap={}
for i in range(localno, len(dyn._symbols) if hasattr(dyn,'_symbols') else 294):
    pass
# total symtabno from dynamic tag
total=294
for idx in range(gotsym,total):
    s=dyn.get_symbol(idx)
    got_addr=gotbase + 4*(localno + (idx-gotsym))
    gotmap[got_addr]=s.name
for a in [0x441b50-0x7d9c,0x441b50-0x7ce0,0x441b50-0x7cbc,0x441b50-0x7ea8,0x441b50-0x7f34,0x441b50-0x7fbc,0x441b50-0x7efc,0x441b50-0x7f34,0x441b50-0x7bd0,0x441b50-0x7e44,0x441b50-0x7e68,0x441b50-0x7c28,0x441b50-0x7b9c]:
    print(hex(a),gotmap.get(a))
