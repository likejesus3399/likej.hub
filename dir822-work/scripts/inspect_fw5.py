import pathlib,re
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\web')
t=(root/'Firewall_IPv4.html').read_text(errors='replace')
i=t.find('function change_select_FWv4_Protocol')
print(t[i:i+1800])
for term in ['FWv4_PortRange','Port Range','Protocol']:
    for m in list(re.finditer(term,t))[:8]:
        i=m.start()
        seg=t[max(0,i-200):i+350]
        if 'input' in seg or 'validate' in seg or 'PortRange' in seg:
            print('--',term,i,seg.replace('\\n',' '))
