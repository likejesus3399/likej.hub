import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
items=[('WiFi.html','SetWLanRadio'),('Internet.html','SetWanSettings'),('Network.html','SetNetworkSettings'),('Network.html','SetRouterLanSettings'),('PortForwarding.html','SetPortForwardingSettings'),('Firewall.html','SetFirewallSettings'),('Firewall_IPv4.html','SetIPv4FirewallSettings'),('QoS.html','SetQoSSettings'),('Admin.html','SetAdministrationSettings'),('Admin.html','SetDeviceSettings'),('WebsiteFilter.html','SetWebFilterSettings'),('StaticRoute.html','SetStaticRouteIPv4Settings'),('Wireless.html','SetMACFilters2'),('System.html','SetFactoryDefault'),('System.html','Rebooting')]
for fn,pat in items:
    p=root/fn
    if not p.exists(): continue
    t=p.read_text(encoding='utf-8',errors='replace')
    idxs=[m.start() for m in re.finditer(pat,t)]
    print('\n===== ',fn,pat,'count',len(idxs))
    for idx in idxs[:2]:
        print(t[max(0,idx-900):idx+1600].replace('\r',''))
        print('---')
