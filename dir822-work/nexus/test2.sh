#!/bin/sh
x=`echo hello`
echo "X=$x"
case "$1" in
status)
  echo -n "uptime="; awk '{print $1}' /proc/uptime
  echo -n "loadavg="; awk '{print $1" "$2" "$3}' /proc/loadavg
  awk '/^MemTotal:/{print "mem_total="$2} /^MemFree:/{print "mem_free="$2} /^Buffers:/{print "mem_buffers="$2} /^Cached:/{print "mem_cached="$2}' /proc/meminfo
  echo -n "conntrack="; cat /proc/sys/net/netfilter/nf_conntrack_count 2>/dev/null; echo ""
  awk 'NR>2 {gsub(":"," "); if ($1=="br0"||$1=="br1"||$1=="wlan0"||$1=="wlan1"||$1=="eth0"||$1=="eth4") print "net:"$1":"$2":"$10}' /proc/net/dev
  echo -n "default_route="; awk '$2=="00000000"{f=1} END{print f+0}' /proc/net/route
  ps | awk '/[h]ttpd/ {c++} END{print "proc_httpd=" c+0}'
  ps | awk '/[h]ostapd/ {c++} END{print "proc_hostapd=" c+0}'
  ps | awk '/[d]nsmasq/ {c++} END{print "proc_dnsmasq=" c+0}'
  ps | awk '/[m]fcd/ {c++} END{print "proc_mfcd=" c+0}'
  awk 'NR>1 && $4!="00:00:00:00:00:00" {print "arp:"$1":"$4}' /proc/net/arp
  echo -n "time="; date '+%Y-%m-%d %H:%M:%S' 2>/dev/null
  ;;
esac
