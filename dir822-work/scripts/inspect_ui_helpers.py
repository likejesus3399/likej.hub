import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
t=(b/'nexus/app.js').read_text(encoding='utf-8'); L=t.splitlines()
for pat in [r'function icon\(', r'var ICONS', r'function openModal\(', r'function toast\(', r'function busy\(', r'function sleep', r'function openBlockClient', r'var NAV =', r'var PAGE_META', r'function renderNav', r'type="checkbox"', r'class="check']:
    print('===',pat)
    n=0
    for i,l in enumerate(L,1):
        if re.search(pat,l):
            print(i, l[:260]); n+=1
            if n>=6: break
# show icon names region
for m in re.finditer(r'function icon\(name\)[\s\S]{0,800}', t):
    print('ICONFN', m.group(0)[:800])
for m in re.finditer(r'var ICONS\s*=\s*\{[\s\S]{0,1600}', t):
    print('ICONSVAR', m.group(0)[:1600])
# show selected lines
for a,bn in [(2355,2405),(266,300)]:
    print('---',a,bn)
    for i in range(a-1,min(bn,len(L))): print(f'{i+1}: {L[i][:360]}')
