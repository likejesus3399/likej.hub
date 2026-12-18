import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
checks=[('WiFi.html',['SetWLanRadioSettings','SetWLanRadioSecurity']),('Internet.html',['SetWanSettings']),('Network.html',['SetNetworkSettings','SetRouterLanSettings']),('PortForwarding.html',['SetPortForwardingSettings']),('Firewall.html',['SetFirewallSettings','SetDMZSettings']),('Firewall_IPv4.html',['SetIPv4FirewallSettings'])]
for fn,keys in checks:
    t=(root/fn).read_text(errors='replace')
    print('#####',fn)
    for k in keys:
        for m in list(re.finditer(k,t))[:2]:
            s=max(0,m.start()-800); e=min(len(t),m.end()+1800)
            print('---',k,'@',m.start())
            print(t[s:e].replace('\r','')[:2600])
