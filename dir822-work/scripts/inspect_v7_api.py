import pathlib,re
b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus')
print('=== api.sh ===')
print((b/'api.sh').read_text(encoding='utf-8'))
print('=== api.php ===')
print((b/'api.php').read_text(encoding='utf-8'))
print('=== files ===')
for p in sorted(b.iterdir()):
    if p.is_file(): print(p.name, p.stat().st_size)
