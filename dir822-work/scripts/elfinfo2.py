from elftools.elf.elffile import ELFFile
import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\usr\sbin\mfcd')
with open(p,'rb') as f:
    e=ELFFile(f)
    for sec in e.iter_sections():
        print(sec.name, sec['sh_type'], hex(sec['sh_addr']), hex(sec['sh_offset']), hex(sec['sh_size']), sec['sh_entsize'], sec['sh_link'], sec['sh_info'])
    print('symbols dyn:')
    dyn=e.get_section_by_name('.dynsym')
    for i,s in enumerate(dyn.iter_symbols()):
        print(i, s.name, hex(s['st_value']), s['st_info']['type'], s['st_shndx'])
    print('relocs:')
    for sec in e.iter_sections():
        if 'rel' in sec.name:
            print('SEC',sec.name)
            for r in sec.iter_relocations():
                print(r['r_offset'], r['r_info_type'], r['r_info_sym'], r['r_addend'] if r.is_RELA() else '')
