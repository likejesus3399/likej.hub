import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
t=(root/'Admin.html').read_text(errors='replace')
for m in list(re.finditer('SetDeviceSettings',t))[:6]:
    i=m.start(); print('=====',i); print(t[max(0,i-1000):i+1800].replace('\\n',' '))
