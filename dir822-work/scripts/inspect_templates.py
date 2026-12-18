import pathlib
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
for name in ['SetIPv4FirewallSettings.xml','SetPortForwardingSettings.xml','SetClientInfo.xml','SetNetworkSettings.xml','SetRouterLanSettings.xml','SetAdvNetworkSettings.xml','SetWLanRadioSettings.xml','SetWLanRadioSecurity.xml','SetWanSettings.xml','SetDeviceSettings.xml','SetQoSSettings.xml','SetWebFilterSettings.xml']:
    hits=list(root.rglob(name))
    print('=====',name,[str(h.relative_to(root)) for h in hits])
    if hits:
        print(hits[0].read_text(errors='replace')[:2200])
