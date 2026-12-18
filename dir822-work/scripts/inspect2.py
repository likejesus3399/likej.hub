import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
t=(root/'WiFi.html').read_text(errors='replace')
i=t.find('function SaveWLanValue')
print(t[i:i+3200])
print('=====PORTFWD')
t=(root/'PortForwarding.html').read_text(errors='replace')
i=t.find('SetPortForwardingSettings')
print(t[max(0,i-1200):i+1500])
