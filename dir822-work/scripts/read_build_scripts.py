import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts')
for n in ['build_full_custom.py','build_seama.py','build_mtd1_image.py','check_rbin.py','make_pack.py','patch_rootfs.py','remote_flash_t_firmware.sh','hash_mtd0.py','make_plain.py']:
    p=b/n
    print('=====',n,p.stat().st_size)
    print(p.read_text(errors='replace')[:4000])
