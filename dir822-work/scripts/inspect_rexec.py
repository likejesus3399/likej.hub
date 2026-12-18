import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts\router_exec.py')
print(p.read_text(errors='replace'))
p2=pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts\telnet_run.py')
print('=== telnet_run ===')
print(p2.read_text(errors='replace')[:4000])
