import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
for fn, terms in [
 ('WiFi.html',['SetWLanRadioSettings','GetWLanRadioSettings','PostXML','hedwig','SetWLanRadioSecurity','setWLan']),
 ('Network.html',['SetNetworkSettings','SetRouterLanSettings','PostXML','hedwig','ActiveModule','CheckModule']),
 ('PortForwarding.html',['SetPortForwardingSettings','GetPortForwardingSettings','VirtualServer','PostXML','ActiveModule']),
 ('Firewall.html',['SetFirewallSettings','GetFirewallSettings','PostXML','ActiveModule']),
 ('QoS.html',['SetQoSSettings','GetQoSSettings','PostXML','ActiveModule']),
]:
    t=(root/fn).read_text(errors='replace')
    print('########',fn,len(t))
    for term in terms:
        idxs=[m.start() for m in re.finditer(re.escape(term),t)]
        if idxs:
            print('---',term,len(idxs))
            for i in idxs[:3]:
                print(t[max(0,i-300):i+500].replace('\n',' ')[:800])
