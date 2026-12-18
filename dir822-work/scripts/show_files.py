import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for f in ['nexus/api.php','nexus/api.sh','scripts/router_cmds.py']:
    print('==== '+f)
    print((base/f).read_text(encoding='utf-8'))
