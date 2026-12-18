import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\docs')
for f in ['README.md','03-rootfs-build.md','04-flash-workflow.md','10-timed-device-block.md']:
    p=b/f
    print('\n========== '+f+' ==========')
    print(p.read_text(encoding='utf-8',errors='replace'))
