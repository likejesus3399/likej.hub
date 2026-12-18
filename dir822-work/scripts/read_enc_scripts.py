import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts')
for n in ['decrypt_encimg.py','build_dlink_enc.py','probe_emergency.py']:
    p=b/n
    print('=====',n)
    print(p.read_text(errors='replace')[:3500])
