import pathlib,re
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\web')
t=(root/'Firewall_IPv4.html').read_text(errors='replace')
for term in ['new Data(','function Data','srcIPstart','FWv4_PortRange','PortRangeStart','createRule','saveRule','ipStart']:
    idxs=[m.start() for m in re.finditer(re.escape(term),t)][:4]
    print('=====',term,idxs)
    for i in idxs[:2]:
        print(t[max(0,i-500):i+800].replace('\\n',' '))
        print('--')
