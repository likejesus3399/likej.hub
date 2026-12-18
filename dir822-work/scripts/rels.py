from elftools.elf.elffile import ELFFile
p=r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin'
f=open(p,'rb'); e=ELFFile(f)
try:
    rels=list(e.iter_relocations())
    print('num',len(rels))
    for r in rels[:20]:
        print(hex(r['r_offset']), r['r_info_type'], r['r_info_sym'], r['r_info_type'])
except Exception as ex:
    print('ERR',repr(ex))
# dynamic tags
for tag in e.get_section_by_name('.dynamic').iter_tags():
    print(tag.entry.d_tag, tag.entry.d_val)
