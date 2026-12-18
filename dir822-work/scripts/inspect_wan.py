import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
t=(root/'Internet.html').read_text(errors='replace')
for term in ['MacCloneEnable','SetWanSettings/MacAddress','MacAddress']:
    for m in list(re.finditer(term,t))[:4]:
        i=m.start(); print('=====',term,i); print(t[max(0,i-700):i+900].replace('\\n',' '))
