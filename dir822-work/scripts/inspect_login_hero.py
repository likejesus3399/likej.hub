import pathlib,re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
t=(base/'login.htm').read_text(encoding='utf-8')
print('=== HEAD+TITLE ===')
print(t[:500])
print('=== HERO START ===')
i=t.find('<section class="login-hero"')
j=t.find('<main',0)
print(t[i:i+4200])
print('=== NEXUS occurrences ===')
for n in ['login.htm','login.html','index.htm','index.html','app.js']:
    s=(base/n).read_text(encoding='utf-8')
    for m in re.finditer('NEXUS|nexus', s):
        a=max(0,m.start()-80); b=min(len(s),m.end()+80)
        line=s.count('\n',0,m.start())+1
        print(n,line,repr(s[a:b].replace('\n',' ')))
