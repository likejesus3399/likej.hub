import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
t=(root/'WiFi.html').read_text(errors='replace')
for term in ['GetWLanRadioSettings','GetWLanRadioSecurity','RADIO_2.4G']:
    for m in list(re.finditer(term,t))[:3]:
        i=m.start()
        print('=====',term,i)
        print(t[max(0,i-600):i+900].replace('\\n',' '))
