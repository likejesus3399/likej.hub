import sys
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); c.login()
def test(label, inner):
    r=c.call('SetIPv4FirewallSettings', inner, c.priv, c.uid)
    print('=====',label,r.status_code)
    print(r.text[:900])
    g=c.call('GetIPv4FirewallSettings','',c.priv,c.uid)
    print('GET:',g.text[:1200].replace('\\n',' '))
def rule(name, status='Enable', sched='Always', srcif='WAN', srcs='0.0.0.0', srce='255.255.255.255', dstif='LAN', dsts='0.0.0.0', dste='255.255.255.255', proto='Any', ps='', pe=''):
    return ('<IPv4_FirewallStatus>Enable_BlackList</IPv4_FirewallStatus><IPv4FirewallRuleLists><IPv4FirewallRule>'
      '<Name>'+name+'</Name><Status>'+status+'</Status><Schedule>'+sched+'</Schedule>'
      '<SrcInterface>'+srcif+'</SrcInterface><SrcIPv4AddressRangeStart>'+srcs+'</SrcIPv4AddressRangeStart><SrcIPv4AddressRangeEnd>'+srce+'</SrcIPv4AddressRangeEnd>'
      '<DestInterface>'+dstif+'</DestInterface><DestIPv4AddressRangeStart>'+dsts+'</DestIPv4AddressRangeStart><DestIPv4AddressRangeEnd>'+dste+'</DestIPv4AddressRangeEnd>'
      '<Protocol>'+proto+'</Protocol><PortRangeStart>'+ps+'</PortRangeStart><PortRangeEnd>'+pe+'</PortRangeEnd>'
      '</IPv4FirewallRule></IPv4FirewallRuleLists>')
test('Any empty ports', rule('NEXUS-A'))
test('TCP 80', rule('NEXUS-B', proto='TCP', ps='80', pe='80'))
