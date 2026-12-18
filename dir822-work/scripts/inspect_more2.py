import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
t=(root/'Firewall_IPv4.html').read_text(errors='replace')
for term in ['FWv4_IPStart','FWv4_Src','SrcIPv4','new Data(']:
    for m in list(re.finditer(re.escape(term),t))[:4]:
        i=m.start(); print('==FW',term,i); print(t[max(0,i-250):i+450].replace('\n',' '))
t=(root/'Ethernet.html').read_text(errors='replace')
i=t.find('C==0&&document.getElementById("TimmyCheckBox").checked==false')
print('== ETH mac filter'); print(t[i:i+2600] if i>=0 else 'NONE')
for m in list(re.finditer('TimmyCheckBox',t))[:6]:
    i=m.start(); print('-- Timmy',i,t[max(0,i-200):i+200].replace('\n',' '))
t=(root/'QoS.html').read_text(errors='replace')
for term in ['rule_type','enable','SetQoSSettings','uplink_speed']:
    i=t.find(term); print('==QOS',term,i); print(t[max(0,i-250):i+450].replace('\n',' ') if i>=0 else '')
