import pathlib,re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
t=(base/'login.htm').read_text(encoding='utf-8')
print(t[:6500])
print('=== CSS login hero/login mobile ===')
css=(base/'styles.css').read_text(encoding='utf-8')
for term in ['.login-hero h1','.login-hero .','.login-shell','@media (max-width: 820px)','@media (max-width: 760px)','@media (max-width: 900px)','login-hero','login-verse']:
    inds=[m.start() for m in re.finditer(re.escape(term),css)][:2]
    for i in inds:
        print('---',term,i)
        print(css[max(0,i-120):i+500])
print('=== NEXUS occurrences per file ===')
for p in base.iterdir():
    if p.suffix.lower() in ('.html','.htm','.js','.css','.php','.sh'):
        try: txt=p.read_text(encoding='utf-8')
        except: continue
        hits=[m.start() for m in re.finditer('nexus|NEXUS|Nexus',txt,re.I)]
        print(p.name,len(hits))
