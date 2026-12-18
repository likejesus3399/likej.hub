import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for rel in ['nexus/blockctl.sh','nexus/blockd.sh','nexus/api.sh','nexus/api.php']:
    print('========', rel, (b/rel).stat().st_size)
    print((b/rel).read_text(encoding='utf-8'))
