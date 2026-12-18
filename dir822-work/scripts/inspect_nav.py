import pathlib
L=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8').splitlines()
for i in range(len(L)-1,-1,-1):
    if 'navigate(' in L[i] or 'nav' in L[i] and ('page' in L[i] or 'data-page' in L[i]) or 'DOMContentLoaded' in L[i] or 'window.addEventListener' in L[i] or 'boot' in L[i]:
        print(i+1, L[i][:220])
print('--- nav defs ---')
for i,l in enumerate(L,1):
    if 'clients' in l and ('data-page' in l or "page:" in l or "navigate('clients" in l or 'label' in l):
        print(i,l[:220])
