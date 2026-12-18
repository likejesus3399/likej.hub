import pathlib,re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
t=(base/'login.htm').read_text(encoding='utf-8')
print(t[:5200])
print('=== CSS selectors related login ===')
css=(base/'styles.css').read_text(encoding='utf-8')
for m in re.finditer(r'[^{}]*login[^{}]*\{[^{}]*\}', css):
    s=m.group(0).strip()
    print(s[:500].replace('\n',' '))
