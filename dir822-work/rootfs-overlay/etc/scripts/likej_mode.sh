#!/bin/sh
# LikeJ safe router <-> bridge/AP mode conversion for DIR-822.
# Usage: likej_mode.sh status | set router | set bridge
# BusyBox 1.14 ash on this firmware has no shell function support; keep flat.

cmd="$1"
arg="$2"

m=`xmldbc -g /device/layout 2>/dev/null`
if [ "$m" = "router" ]; then mode="router"; else mode="bridge"; fi

runtime=`xmldbc -g /runtime/device/layout 2>/dev/null`
wirelessmode=`xmldbc -g /device/wirelessmode 2>/dev/null`
nat_disabled=`xmldbc -g /device/disable_nat 2>/dev/null`

router_ip=`xmldbc -g /inet/entry:1/ipv4/ipaddr 2>/dev/null`
if [ -z "$router_ip" ] || [ "$router_ip" = "0.0.0.0" ]; then router_ip="192.168.0.1"; fi
bridge_ip=`xmldbc -g /inet/entry:5/ipv4/ipaddr 2>/dev/null`
if [ -z "$bridge_ip" ] || [ "$bridge_ip" = "0.0.0.0" ]; then bridge_ip="192.168.1.2"; fi

if [ "$mode" = "bridge" ]; then next="router"; else next="bridge"; fi

if [ "$cmd" = "set" ]; then
  if [ "$arg" != "router" ] && [ "$arg" != "bridge" ]; then
    echo "ok=0"
    echo "error=invalid_mode"
    exit 0
  fi
  if [ "$arg" = "$mode" ]; then
    echo "ok=1"
    echo "unchanged=1"
    echo "reboot=0"
    echo "mode=$mode"
    exit 0
  fi
  target="$arg"
else
  if [ "$cmd" != "status" ]; then
    echo "ok=0"
    echo "error=invalid_command"
    exit 0
  fi
  target="$next"
fi

# Validate selected target using the persisted and runtime XMLDB shape.
valid=1
reason=""
if [ "`xmldbc -g /inf:1/uid 2>/dev/null`" != "BRIDGE-1" ]; then reason="missing_bridge_inf"; valid=0; fi
if [ "$valid" = "1" ] && [ -z "`xmldbc -g /inf:1/inet 2>/dev/null`" ]; then reason="missing_bridge_inet"; valid=0; fi
if [ "$valid" = "1" ] && [ -z "`xmldbc -g /inf:1/phyinf 2>/dev/null`" ]; then reason="missing_bridge_phyinf"; valid=0; fi
if [ "$valid" = "1" ] && [ "`xmldbc -g /inf:2/uid 2>/dev/null`" != "LAN-1" ]; then reason="missing_lan1"; valid=0; fi
if [ "$valid" = "1" ] && [ "`xmldbc -g /inf:8/uid 2>/dev/null`" != "WAN-1" ]; then reason="missing_wan1"; valid=0; fi
if [ "$valid" = "1" ] && [ "`xmldbc -g /inet/entry:1/uid 2>/dev/null`" != "INET-1" ]; then reason="missing_lan_inet"; valid=0; fi
if [ "$valid" = "1" ] && [ "`xmldbc -g /inet/entry:3/uid 2>/dev/null`" != "INET-3" ]; then reason="missing_wan_inet"; valid=0; fi
if [ "$valid" = "1" ] && [ "`xmldbc -g /inet/entry:5/uid 2>/dev/null`" != "INET-5" ]; then reason="missing_bridge_inet_entry"; valid=0; fi
if [ "$valid" = "1" ] && [ "`xmldbc -g /dhcps4/entry:1/uid 2>/dev/null`" != "DHCPS4-1" ]; then reason="missing_lan_dhcp"; valid=0; fi
if [ "$valid" = "1" ] && [ "`xmldbc -g /phyinf:1/uid 2>/dev/null`" != "ETH-1" ]; then reason="missing_eth1"; valid=0; fi
if [ "$valid" = "1" ] && [ "`xmldbc -g /phyinf:3/uid 2>/dev/null`" != "ETH-3" ]; then reason="missing_eth3"; valid=0; fi

if [ "$valid" = "1" ]; then
  echo "$router_ip" | awk -F. 'NF==4 && $1>=0 && $1<=255 && $2>=0 && $2<=255 && $3>=0 && $3<=255 && $4>=0 && $4<=255 {ok=1} END{exit(ok?0:1)}'
  if [ "$?" != "0" ]; then reason="invalid_router_ip"; valid=0; fi
fi
if [ "$valid" = "1" ]; then
  echo "$bridge_ip" | awk -F. 'NF==4 && $1>=0 && $1<=255 && $2>=0 && $2<=255 && $3>=0 && $3<=255 && $4>=0 && $4<=255 {ok=1} END{exit(ok?0:1)}'
  if [ "$?" != "0" ]; then reason="invalid_bridge_ip"; valid=0; fi
fi

if [ "$valid" = "1" ] && [ "$target" = "router" ]; then
  if [ "`xmldbc -g /inf:2/inet 2>/dev/null`" != "INET-1" ]; then reason="lan1_inet_mismatch"; valid=0; fi
fi
if [ "$valid" = "1" ] && [ "$target" = "router" ]; then
  if [ "`xmldbc -g /inf:2/dhcps4 2>/dev/null`" != "DHCPS4-1" ]; then reason="lan1_dhcp_mismatch"; valid=0; fi
fi
if [ "$valid" = "1" ] && [ "$target" = "router" ]; then
  if [ "`xmldbc -g /inf:8/inet 2>/dev/null`" != "INET-3" ]; then reason="wan1_inet_mismatch"; valid=0; fi
fi
if [ "$valid" = "1" ] && [ "$target" = "router" ]; then
  if [ -z "`xmldbc -g /inf:8/nat 2>/dev/null`" ]; then reason="missing_wan_nat"; valid=0; fi
fi
if [ "$valid" = "1" ] && [ "$target" = "router" ]; then
  rm=`xmldbc -g /device/router/mode 2>/dev/null`
  if [ -n "$rm" ] && [ "$rm" != "1W2L" ] && [ "$rm" != "1W1L" ]; then reason="unsupported_router_mode"; valid=0; fi
fi
if [ "$valid" = "1" ] && [ "$target" = "router" ]; then
  st=`xmldbc -g /dhcps4/entry:1/start 2>/dev/null`
  en=`xmldbc -g /dhcps4/entry:1/end 2>/dev/null`
  if [ -n "$st" ]; then
    echo "$st" | awk '/^[0-9][0-9]*$/ {ok=1} END{exit(ok?0:1)}'
    if [ "$?" != "0" ]; then reason="invalid_dhcp_start"; valid=0; fi
  fi
  if [ "$valid" = "1" ] && [ -n "$en" ]; then
    echo "$en" | awk '/^[0-9][0-9]*$/ {ok=1} END{exit(ok?0:1)}'
    if [ "$?" != "0" ]; then reason="invalid_dhcp_end"; valid=0; fi
  fi
fi

if [ "$cmd" = "set" ]; then
  if [ "$valid" != "1" ]; then
    echo "ok=0"
    echo "error=validation_failed"
    echo "reason=$reason"
    exit 0
  fi

  if [ "$target" = "bridge" ]; then
    ip="$bridge_ip"
    prefix=`xmldbc -g /inet/entry:5/ipv4/mask 2>/dev/null`
    if [ -z "$prefix" ]; then
      prefix="24"
    else
      echo "$prefix" | awk '/^[0-9][0-9]*$/ {ok=1} END{exit(ok?0:1)}'
      if [ "$?" != "0" ]; then prefix="24"; fi
    fi

    xmldbc -s /device/layout bridge
    xmldbc -s /device/wirelessmode WirelessBridge
    xmldbc -s /device/disable_nat 1
    xmldbc -s /device/op_mode ""

    xmldbc -s /inf:1/active 1
    xmldbc -s /inf:1/phyinf ETH-1
    xmldbc -s /inf:1/inet INET-5
    xmldbc -s /inf:1/web 80
    xmldbc -s /inf:1/defaultroute 100
    xmldbc -s /inf:1/nameresolve 1
    xmldbc -s /inf:1/dhcps4 ""

    xmldbc -s /inet/entry:5/addrtype ipv4
    xmldbc -s /inet/entry:5/ipv4/static 1
    xmldbc -s /inet/entry:5/ipv4/ipaddr "$ip"
    xmldbc -s /inet/entry:5/ipv4/mask "$prefix"
    xmldbc -s /inet/entry:5/ipv4/gateway ""
    xmldbc -s /inet/entry:5/ipv4/mtu 1500

    recovery="192.168.0.50"
    newip="$ip"
  else
    rip="$router_ip"
    rprefix=`xmldbc -g /inet/entry:1/ipv4/mask 2>/dev/null`
    if [ -z "$rprefix" ]; then
      rprefix="24"
    else
      echo "$rprefix" | awk '/^[0-9][0-9]*$/ {ok=1} END{exit(ok?0:1)}'
      if [ "$?" != "0" ]; then rprefix="24"; fi
    fi
    rm=`xmldbc -g /device/router/mode 2>/dev/null`
    if [ -z "$rm" ]; then rm="1W2L"; fi
    wi=`xmldbc -g /device/router/wanindex 2>/dev/null`
    if [ -z "$wi" ]; then wi="4"; fi
    dstart=`xmldbc -g /dhcps4/entry:1/start 2>/dev/null`
    dend=`xmldbc -g /dhcps4/entry:1/end 2>/dev/null`
    dlease=`xmldbc -g /dhcps4/entry:1/leasetime 2>/dev/null`
    dbcast=`xmldbc -g /dhcps4/entry:1/broadcast 2>/dev/null`
    if [ -z "$dstart" ]; then dstart="100"; fi
    if [ -z "$dend" ]; then dend="199"; fi
    if [ -z "$dlease" ]; then dlease="604800"; fi
    if [ -z "$dbcast" ]; then dbcast="no"; fi

    xmldbc -s /device/layout router
    xmldbc -s /device/wirelessmode WirelessRouter
    xmldbc -s /device/disable_nat 0
    xmldbc -s /device/op_mode ""
    xmldbc -s /device/router/mode "$rm"
    xmldbc -s /device/router/wanindex "$wi"

    xmldbc -s /inf:2/active 1
    xmldbc -s /inf:2/phyinf ETH-1
    xmldbc -s /inf:2/inet INET-1
    xmldbc -s /inf:2/dhcps4 DHCPS4-1
    xmldbc -s /inf:2/dns4 DNS4-1
    xmldbc -s /inf:2/web 80
    xmldbc -s /inf:2/hnap 1
    xmldbc -s /inf:2/nameresolve 1

    xmldbc -s /inet/entry:1/addrtype ipv4
    xmldbc -s /inet/entry:1/ipv4/static 1
    xmldbc -s /inet/entry:1/ipv4/ipaddr "$rip"
    xmldbc -s /inet/entry:1/ipv4/mask "$rprefix"
    xmldbc -s /inet/entry:1/ipv4/gateway ""
    xmldbc -s /inet/entry:1/ipv4/mtu 1500

    xmldbc -s /dhcps4/entry:1/start "$dstart"
    xmldbc -s /dhcps4/entry:1/end "$dend"
    xmldbc -s /dhcps4/entry:1/leasetime "$dlease"
    xmldbc -s /dhcps4/entry:1/broadcast "$dbcast"

    xmldbc -s /inf:8/active 1
    xmldbc -s /inf:8/phyinf ETH-3
    xmldbc -s /inf:8/inet INET-3
    xmldbc -s /inf:8/nat NAT-1
    xmldbc -s /inf:8/web 8181
    xmldbc -s /inf:8/defaultroute 100

    recovery="$rip"
    newip="$rip"
  fi

  rm -f /var/config.xml.gz /var/config.xml
  sh /etc/scripts/dbsave.sh >/dev/null 2>&1
  rm -f /var/config.xml.gz /var/config.xml
  echo "ok=1"
  echo "reboot=1"
  echo "mode=$target"
  echo "new_ip=$newip"
  echo "recovery_ip=$recovery"
  (trap '' 1 2 15; sleep 3; /sbin/reboot) >/dev/null 2>&1 < /dev/null &
  exit 0
fi

# status output
ip=`ifconfig br0 2>/dev/null | awk '/inet addr:/{for(i=1;i<=NF;i++){if($i ~ /^addr:/){sub("addr:","",$i); print $i; exit}}}'`
mask=`ifconfig br0 2>/dev/null | awk '/inet addr:/{for(i=1;i<=NF;i++){if($i ~ /^Mask:/){sub("Mask:","",$i); print $i; exit}}}'`
if [ "$runtime" = "bridge" ]; then
  recovery="192.168.0.50"
else
  recovery="$router_ip"
fi
if [ -z "$ip" ]; then
  if [ "$mode" = "bridge" ]; then ip="$bridge_ip"; else ip="$router_ip"; fi
fi
prefix=""
case "$mask" in
  255.0.0.0) prefix="8" ;;
  255.255.0.0) prefix="16" ;;
  255.255.255.0) prefix="24" ;;
  255.255.255.128) prefix="25" ;;
  255.255.255.192) prefix="26" ;;
  255.255.255.240) prefix="28" ;;
  255.255.255.252) prefix="30" ;;
esac
if [ -z "$prefix" ]; then
  if [ "$mode" = "bridge" ]; then prefix=`xmldbc -g /inet/entry:5/ipv4/mask 2>/dev/null`; else prefix=`xmldbc -g /inet/entry:1/ipv4/mask 2>/dev/null`; fi
fi
if [ -z "$prefix" ]; then prefix="24"; fi
if [ -z "$mask" ]; then
  case "$prefix" in
    8) mask="255.0.0.0" ;;
    16) mask="255.255.0.0" ;;
    25) mask="255.255.255.128" ;;
    26) mask="255.255.255.192" ;;
    28) mask="255.255.255.240" ;;
    30) mask="255.255.255.252" ;;
    *) mask="255.255.255.0" ;;
  esac
fi

switch_ready="$valid"
echo "ok=1"
echo "mode=$mode"
echo "runtime_layout=$runtime"
echo "wirelessmode=$wirelessmode"
echo "nat_disabled=$nat_disabled"
echo "ip=$ip"
echo "mask=$mask"
echo "prefix=$prefix"
echo "subnet=$mask"
echo "router_ip=$router_ip"
echo "bridge_ip=$bridge_ip"
echo "recovery_ip=$recovery"
echo "next_mode=$next"
echo "switch_ready=$switch_ready"
echo "reason=$reason"
exit 0
