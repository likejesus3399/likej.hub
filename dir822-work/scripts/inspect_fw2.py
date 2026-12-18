import pathlib
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\web')
t=(root/'Firewall_IPv4.html').read_text(errors='replace')
for m in [i for i in range(len(t)) if t.startswith('SetIPv4FirewallSettings',i)]:
    print('=====',m)
    print(t[max(0,m-1200):m+2600])
    print()
