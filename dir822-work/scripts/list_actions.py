import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
for p in sorted(root.glob('*.html')):
    t=p.read_text(encoding='utf-8',errors='replace')
    acts=sorted(set(re.findall(r'["\']((?:Get|Set|Is|Reboot|Login|Logout|GetMultiple)[A-Za-z0-9]+)["\']',t)))
    if acts:
        print(p.name, ':', ', '.join(acts))
