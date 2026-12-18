import pathlib
for f in [r'G:\impl\likej.hub\dir822-work\scripts\emergency_upload.py', r'G:\impl\likej.hub\dir822-work\scripts\build_dlink_enc.py', r'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py']:
    p=pathlib.Path(f)
    print('=====',f,p.exists())
    if p.exists(): print(p.read_text(errors='replace')[:4500])
