import pathlib,re
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\web')
t=(root/'Firewall_IPv4.html').read_text(errors='replace')
for term in ['FWv4_SourceIPRange','FWv4_DestinationIPRange','FWv4_PortRange','FWv4_Name','select_FWv4_Protocol']:
    for m in list(re.finditer(term,t)):
        i=m.start()
        seg=t[max(0,i-300):i+500]
        if 'input' in seg or 'option' in seg or 'validate' in seg or 'placeholder' in seg:
            print('=====',term,i)
            print(seg.replace('\\n',' '))
            break
for p in root.rglob('*.js'):
    try: x=p.read_text(errors='replace')
    except: continue
    for term in ['function Data(','Data=function','Data = function','prototype.createRange']:
        i=x.find(term)
        if i>=0:
            print('HIT',term,p.relative_to(root),i)
            print(x[max(0,i-200):i+1500])
