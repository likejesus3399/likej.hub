import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
R=b/'extracted/rootfs'
print('=== full RenewWanConnection.php ===')
print((R/'etc/templates/hnap/RenewWanConnection.php').read_text(encoding='utf-8',errors='replace'))
print('=== WAN.php ===')
print((R/'etc/services/WAN.php').read_text(encoding='utf-8',errors='replace')[:12000])
print('=== references ===')
for p in R.rglob('*'):
    if not p.is_file(): continue
    try:
        if p.stat().st_size>3_000_000: continue
        s=p.read_text(encoding='utf-8',errors='replace')
    except Exception: continue
    if re.search(r'RenewWanConnection|PPPoEDisconnect|DHCPRelease|WAN-1\.PPP\.HANGUP', s):
        print(p.relative_to(R), p.stat().st_size)
        for m in re.finditer(r'.{0,100}(?:RenewWanConnection|PPPoEDisconnect|DHCPRelease|WAN-1\.PPP\.HANGUP).{0,100}', s):
            print('   ', m.group(0).replace('\n',' ')[:220])
