import sys
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
def rule(name, sched='Always', srcif='WAN', srcs='192.168.0.1', srce='192.168.0.254', dstif='LAN', dsts='192.168.0.1', dste='192.168.0.254', proto='TCP', ps='80', pe='80'):
    return ('<IPv4_FirewallStatus>Enable_BlackList</IPv4_FirewallStatus><IPv4FirewallRuleLists><IPv4FirewallRule>'
      '<Name>'+name+'</Name><Status>Enable</Status><Schedule>'+sched+'</Schedule>'
      '<SrcInterface>'+srcif+'</SrcInterface><SrcIPv4AddressRangeStart>'+srcs+'</SrcIPv4AddressRangeStart><SrcIPv4AddressRangeEnd>'+srce+'</SrcIPv4AddressRangeEnd>'
      '<DestInterface>'+dstif+'</DestInterface><DestIPv4AddressRangeStart>'+dsts+'</DestIPv4AddressRangeStart><DestIPv4AddressRangeEnd>'+dste+'</DestIPv4AddressRangeEnd>'
      '<Protocol>'+proto+'</Protocol><PortRangeStart>'+ps+'</PortRangeStart><PortRangeEnd>'+pe+'</PortRangeEnd>'
      '</IPv4FirewallRule></IPv4FirewallRuleLists>')
for label, inner in [
 ('real ip TCP80', rule('NEXUS-B')),
 ('single 192.168.0.1 both Any', rule('NEXUS-C', srcs='192.168.0.1', srce='192.168.0.1', dsts='192.168.0.1', dste='192.168.0.1', proto='Any', ps='', pe='')),
]:
    r=c.call('SetIPv4FirewallSettings', inner, c.priv, c.uid)
    print('=====',label,r.status_code)
    print(r.text[:700])
    g=c.call('GetIPv4FirewallSettings','',c.priv,c.uid)
    print('GET:',g.text[:1600].replace('\\n',' '))
