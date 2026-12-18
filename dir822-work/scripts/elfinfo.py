from elftools.elf.elffile import ELFFile
import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\usr\sbin\mfcd')
with open(p,'rb') as f:
    e=ELFFile(f)
    print('arch', e.get_machine_arch(), 'entry', hex(e.header.e_entry))
    for sec in e.iter_sections():
        if sec.name in ('.text','.rodata','.data','.sdata'):
            print(sec.name, hex(sec['sh_addr']), hex(sec['sh_offset']), hex(sec['sh_size']), sec['sh_flags'])
    symtab=e.get_section_by_name('.symtab')
    if symtab:
        for sym in symtab.iter_symbols():
            if sym.name in ('main','mfcd_main','init','encrypt_xor','build','encimg_main'):
                print('SYM',sym.name,hex(sym['st_value']),sym['st_size'])
        print('NSYMS', len(list(symtab.iter_symbols())))
