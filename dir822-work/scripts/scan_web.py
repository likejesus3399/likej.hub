import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
pat=re.compile(r'\b((?:Get|Set)[A-Z][A-Za-z0-9]+)\b')
names={}
for p in list(root.rglob('*.js'))+list(root.rglob('*.html')):
    if 'jquery' in p.name.lower() or 'localization' in str(p): continue
    try: t=p.read_text(errors='replace')
    except: continue
    for m in pat.findall(t):
        names.setdefault(m,set()).add(str(p.relative_to(root)))
for k in sorted(names):
    print(k, len(names[k]), ','.join(sorted(names[k])[:3]))
print('--- endpoints ---')
for ep in ['getcfg.php','hedwig.cgi','pigwidgeon.cgi','session.cgi','authentication.cgi','dlsyslog.cgi','upload.cgi','upgrade.cgi','cgi-bin']:
    m=[]
    for p in list(root.rglob('*.js'))+list(root.rglob('*.html')):
        if 'jquery' in p.name.lower() or 'localization' in str(p): continue
        try: t=p.read_text(errors='replace')
        except: continue
        if ep in t: m.append(str(p.relative_to(root)))
    print(ep, m[:8])
