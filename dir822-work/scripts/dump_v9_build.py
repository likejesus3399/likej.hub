import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for rel in ['scripts/make_stage_v9.py','scripts/patch_v9.py','scripts/prep_flash_v7.py','scripts/check_v8.py','scripts/ui_test_v9b.py']:
    p=b/rel
    print('\n========== '+rel+' ('+str(p.stat().st_size)+') ==========')
    print(p.read_text(encoding='utf-8',errors='replace')[:11000])
