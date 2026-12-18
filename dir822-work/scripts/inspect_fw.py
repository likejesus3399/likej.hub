import pathlib,re
t=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web\Firewall_IPv4.html').read_text(errors='replace')
for sid in ['select_FWv4_SourceInterface','select_FWv4_DestinationInterface','select_FWv4_Protocol','select_FWv4_Schedule']:
    m=re.search(r'<select[^>]*id="'+sid+r'"[^>]*>.*?</select>', t, re.S)
    print('==',sid)
    print(m.group(0)[:1000] if m else 'NONE')
for term in ['srcInterface=','dstInterface=','protocol=','portStart=','srcIPstart=','new Data(']:
    i=t.find(term)
    print('--',term)
    print(t[max(0,i-200):i+500].replace('\n',' ') if i>=0 else 'NONE')
