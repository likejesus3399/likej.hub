import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts\check_v6.py')
t=p.read_text(encoding='utf-8')
if "str(res).lower()=='success'" not in t:
    t=t.replace("chk('HNAP login', str(res).upper()=='OK' or 'OK' in str(res), str(res))", "chk('HNAP login', str(res).upper()=='OK' or 'OK' in str(res) or str(res).lower()=='success', str(res))")
    p.write_text(t,encoding='utf-8',newline='\n')
    print('fixed')
else: print('already')
