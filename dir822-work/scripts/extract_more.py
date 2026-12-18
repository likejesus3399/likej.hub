import pathlib,re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
terms=['SetMACFilters2','ReserveIP','SetClientInfo','SetGuestZoneRouterSettings','GetGuestZoneRouterSettings','SetFactoryDefault','SetQoSSettings','SetIPv4FirewallSettings','SetFirewallSettings','SetDMZSettings','SetIPv6SimpleSecurity','SetWanSettings','Renew','Release','SetStatic']
for term in terms:
    print('\n########',term)
    n=0
    for p in list(base.glob('*.html'))+list(base.glob('js/*.js')):
        try: t=p.read_text(errors='replace')
        except: continue
        for m in re.finditer(re.escape(term),t):
            if n>=4: break
            a=max(0,m.start()-450); b=min(len(t),m.end()+800)
            print('---',p.name, m.start())
            print(t[a:b].replace('\n',' ')[:1250])
            n+=1
        if n>=4: break
