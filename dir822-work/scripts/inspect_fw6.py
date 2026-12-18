import pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
t=(root/'Firewall_IPv4.html').read_text(errors='replace')
i=t.find('checkIPFormat')
print(t[i:i+4200])
print('===== HTML inputs =====')
for term in ['FWv4_SourceIPRange','FWv4_DestinationIPRange','FWv4_PortRange','FWv4_Name','select_FWv4_Protocol','select_FWv4_Schedule','select_FWv4_SourceInterface','select_FWv4_DestinationInterface']:
    j=t.find('id="'+term+'"')
    if j<0: j=t.find("id='"+term+"'")
    if j<0: j=t.find(term)
    print('---',term,j)
    print(t[max(0,j-200):j+700].replace('\\n',' '))
