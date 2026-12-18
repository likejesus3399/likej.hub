import pathlib,re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
for fn,keys in [('WiFi.html',['SaveWLanValue','function SaveWLanValue']),('Internet.html',['function SaveWAN','SetWanSettings']),('Network.html',['SetNetworkSettings','SetRouterLanSettings']),('PortForwarding.html',['SetPortForwardingSettings']),('WebsiteFilter.html',['SetWebFilterSettings']),('Firewall_IPv4.html',['SetIPv4FirewallSettings'])]:
    s=(base/fn).read_text(errors='replace')
    print('\n#####',fn,len(s))
    for k in keys:
        i=s.find(k)
        print('---',k,'at',i)
        if i>=0: print(s[max(0,i-1500):i+5000])
