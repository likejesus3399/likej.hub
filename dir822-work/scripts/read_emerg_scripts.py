import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts')
for n in ['chk_emerg.py','chk_emerg2.py','emergency_upload.py','make_test_seama.py','probe_emergency.py','build_dlink_enc.py','decrypt_encimg.py','remote_fixpw.sh','remote_write_mtd0.sh']:
    p=b/n
    print('=====',n,p.exists())
    if p.exists(): print(p.read_text(errors='replace')[:4000])
