import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for rel in ['nexus/blockd.sh','nexus/blockctl.sh','nexus/api.sh','nexus/api.php','scripts/S94nexus_block.sh']:
    p=b/rel
    print('\n========== '+rel+' ('+str(p.stat().st_size)+') ==========')
    t=p.read_text(encoding='utf-8',errors='replace')
    for i,l in enumerate(t.splitlines(),1): print(f'{i:03d}| {l}')
