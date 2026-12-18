import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
t=(root/'Network.html').read_text(errors='replace')
for m in list(re.finditer('SetAdvNetworkSettings',t))[:3]:
    i=m.start(); print('=====',i); print(t[max(0,i-1400):i+1800].replace('\\n',' '))
