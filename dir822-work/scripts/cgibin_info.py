from elftools.elf.elffile import ELFFile
p=r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin'
f=open(p,'rb'); e=ELFFile(f)
print('machine',e.header.e_machine,'entry',hex(e.header.e_entry),'flags',hex(e.header.e_flags))
for sec in e.iter_sections():
    print(sec.name,hex(sec['sh_addr']),hex(sec['sh_offset']),hex(sec['sh_size']),sec['sh_type'])
for secname in ['.dynsym','.symtab']:
    sec=e.get_section_by_name(secname)
    if not sec: continue
    print('===',secname,sec.num_symbols())
    for i in range(sec.num_symbols()):
        try:
            s=sec.get_symbol(i)
            if s.name and any(k in s.name.lower() for k in ['hnap','login','passwd','account','xmldb','auth','sess','private','hmac']):
                print(hex(s.entry.st_value),s.name, s.entry.st_size)
        except Exception as ex: pass
