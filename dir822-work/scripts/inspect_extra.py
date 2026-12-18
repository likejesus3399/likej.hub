import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
t=(root/'WiFi.html').read_text(errors='replace')
for m in re.finditer(r'<select[^>]*id="channelWidth_[^"]*"[^>]*>.*?</select>', t, re.S):
    print('CHANNELWIDTH', m.group(0)[:1200])
for m in re.finditer(r'<select[^>]*id="channelWidth_smartconnect"[^>]*>.*?</select>', t, re.S):
    print('CW smart', m.group(0)[:800])
t=(root/'Firewall_IPv4.html').read_text(errors='replace')
for term in ['SetIPv4FirewallSettings','IPv4FirewallRule:']:
    for i in [m.start() for m in re.finditer(re.escape(term),t)][:2]:
        print('--- FIREWALL',term,i); print(t[max(0,i-400):i+2600][:3000])
t=(root/'Ethernet.html').read_text(errors='replace')
for term in ['SetClientInfo']:
    for i in [m.start() for m in re.finditer(re.escape(term),t)][:2]:
        print('--- ETHERNET',term,i); print(t[max(0,i-900):i+1600][:2500])
t=(root/'ConnectedClients.js').read_text(errors='replace')
for term in ['SetClientInfo']:
    for i in [m.start() for m in re.finditer(re.escape(term),t)][:2]:
        print('--- CCJS',term,i); print(t[max(0,i-1100):i+1700][:2800])
t=(root/'QoS.html').read_text(errors='replace')
for term in ['uplink_speed','qos_enable','QoSEnable','enable']:
    for i in [m.start() for m in re.finditer(re.escape(term),t)][:1]:
        print('--- QOS',term,i); print(t[max(0,i-500):i+700][:1200])
