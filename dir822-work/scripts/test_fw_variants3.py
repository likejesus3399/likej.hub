import sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
def rule(name, sched='Always', srcif='WAN', srcs='192.168.0.1', srce='192.168.0.254', dstif='LAN', dsts='192.168.0.1', dste='192.168.0.254', proto='Any', ps='', pe='', status='Enable'):
    return ('<IPv4_FirewallStatus>Enable_BlackList</IPv4_FirewallStatus><IPv4FirewallRuleLists><IPv4FirewallRule>'
      '<Name>'+name+'</Name><Status>'+status+'</Status><Schedule>'+sched+'</Schedule>'
      '<SrcInterface>'+srcif+'</SrcInterface><SrcIPv4AddressRangeStart>'+srcs+'</SrcIPv4AddressRangeStart><SrcIPv4AddressRangeEnd>'+srce+'</SrcIPv4AddressRangeEnd>'
      '<DestInterface>'+dstif+'</DestInterface><DestIPv4AddressRangeStart>'+dsts+'</DestIPv4AddressRangeStart><DestIPv4AddressRangeEnd>'+dste+'</DestIPv4AddressRangeEnd>'
      '<Protocol>'+proto+'</Protocol><PortRangeStart>'+ps+'</PortRangeStart><PortRangeEnd>'+pe+'</PortRangeEnd>'
      '</IPv4FirewallRule></IPv4FirewallRuleLists>')
def t(label, inner):
    r=c.call('SetIPv4FirewallSettings', inner, c.priv, c.uid)
    ok='OK' if '<SetIPv4FirewallSettingsResult>OK' in r.text else 'ERR'
    print('=====',label,r.status_code,ok)
t('1 Any 192.168.0.1-254', rule('T1'))
t('2 Any 0.0.0.0-0.0.0.0', rule('T2', srcs='0.0.0.0', srce='0.0.0.0', dsts='0.0.0.0', dste='0.0.0.0'))
t('3 TCP80 192.168.0.1-254', rule('T3', proto='TCP', ps='80', pe='80'))
t('4 ICMP 192.168.0.1-254', rule('T4', proto='ICMP'))
t('5 Any ports 0-0', rule('T5', ps='0', pe='0'))
t('6 Any 0.0.0.0-255.255.255.255', rule('T6', srcs='0.0.0.0', srce='255.255.255.255', dsts='0.0.0.0', dste='255.255.255.255'))
t('clear empty list', '<IPv4_FirewallStatus>Enable_BlackList</IPv4_FirewallStatus><IPv4FirewallRuleLists></IPv4FirewallRuleLists>')
g=c.call('GetIPv4FirewallSettings','',c.priv,c.uid)
print(g.text[:1800])
