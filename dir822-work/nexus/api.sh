#!/bin/sh
cmd="$1"
if [ "$cmd" = "mode" ]; then
  if [ -s /var/run/likej_mode_status ]; then
    cat /var/run/likej_mode_status
  else
    echo "ok=0"
    echo "error=status_pending"
  fi
  exit 0
fi
if [ "$cmd" = "mode_result" ]; then
  cat /var/run/likej_mode_result 2>/dev/null
  exit 0
fi
if [ "$cmd" = "mode_set" ]; then
  target=`cat /var/run/likej_req 2>/dev/null | tr -cd 'a-z'`
  if [ "$target" != "router" ] && [ "$target" != "bridge" ]; then
    echo "ok=0"
    echo "error=invalid_mode"
    exit 0
  fi
  rm -f /var/run/likej_mode_result /var/run/likej_mode_result.tmp /var/run/likej_mode_req.tmp
  echo "$target" > /var/run/likej_mode_req.tmp
  mv /var/run/likej_mode_req.tmp /var/run/likej_mode_req
  echo "ok=1"
  echo "scheduled=1"
  echo "target=$target"
  exit 0
fi
if [ "$cmd" = "traffic" ]; then
  awk '{print}' /proc/net/ip_conntrack 2>/dev/null || awk '{print}' /proc/net/nf_conntrack 2>/dev/null
  exit 0
fi
if [ "$cmd" = "block" ]; then
  req=`cat /var/run/likej_req 2>/dev/null | tr -cd 'A-Za-z0-9.:_-'`
  op=`echo "$req" | awk -F: '{print $1}'`
  mac=`echo "$req" | awk -F: '{print $2":"$3":"$4":"$5":"$6":"$7}'`
  sec=`echo "$req" | awk -F: '{print $8}'`
  ip=`echo "$req" | awk -F: '{print $9}'`
  if [ "$op" = "list" ]; then
    sh /var/htdocs/web/likej/blockctl.sh list 2>&1
    exit 0
  fi
  if [ "$op" = "add" ]; then
    if [ -z "$ip" ]; then ip="-"; fi
    sh /var/htdocs/web/likej/blockctl.sh add "$mac" "$sec" "$ip" 2>&1
    exit 0
  fi
  if [ "$op" = "remove" ]; then
    sh /var/htdocs/web/likej/blockctl.sh remove "$mac" 2>&1
    exit 0
  fi
  echo "error=invalid_block_request"
  exit 0
fi
if [ "$cmd" = "schedule" ]; then
  req=`cat /var/run/likej_req 2>/dev/null | tr -cd 'A-Za-z0-9.:_-'`
  op=`echo "$req" | awk -F: '{print $1}'`
  if [ "$op" = "list" ]; then
    sh /var/htdocs/web/likej/schedctl.sh list 2>&1
    exit 0
  fi
  mac=`echo "$req" | awk -F: '{print $2":"$3":"$4":"$5":"$6":"$7}'`
  if [ "$op" = "add" ]; then
    days=`echo "$req" | awk -F: '{print $8}'`
    start=`echo "$req" | awk -F: '{print $9}'`
    end=`echo "$req" | awk -F: '{print $10}'`
    enabled=`echo "$req" | awk -F: '{print $11}'`
    sh /var/htdocs/web/likej/schedctl.sh add "$mac" "$days" "$start" "$end" "$enabled" 2>&1
    exit 0
  fi
  if [ "$op" = "remove" ] || [ "$op" = "toggle" ]; then
    id=`echo "$req" | awk -F: '{print $2}'`
    sh /var/htdocs/web/likej/schedctl.sh "$op" "$id" 2>&1
    exit 0
  fi
  echo "error=invalid_schedule_request"
  exit 0
fi
if [ "$cmd" = "qos" ]; then
  req=`cat /var/run/likej_req 2>/dev/null | tr -d '\000-\037\177'`
  sh /var/htdocs/web/likej/qosctl.sh api "$req" 2>&1
  exit 0
fi
if [ "$cmd" = "status" ]; then
  echo -n "uptime="
  awk '{print $1}' /proc/uptime
  echo -n "loadavg="
  awk '{print $1" "$2" "$3}' /proc/loadavg
  awk '/^MemTotal:/{print "mem_total="$2} /^MemFree:/{print "mem_free="$2} /^Buffers:/{print "mem_buffers="$2} /^Cached:/{print "mem_cached="$2}' /proc/meminfo
  echo -n "conntrack="
  cat /proc/sys/net/netfilter/nf_conntrack_count 2>/dev/null
  awk 'NR>2 {gsub(":"," "); if ($1=="br0"||$1=="br1"||$1=="wlan0"||$1=="wlan1"||$1=="eth0"||$1=="eth4") print "net:"$1":"$2":"$10}' /proc/net/dev
  echo -n "default_route="
  awk '$2=="00000000"{f=1} END{print f+0}' /proc/net/route
  ps | awk '/[h]ttpd/ {c++} END{print "proc_httpd=" c+0}'
  ps | awk '/[h]ostapd/ {c++} END{print "proc_hostapd=" c+0}'
  ps | awk '/[d]nsmasq/ {c++} END{print "proc_dnsmasq=" c+0}'
  ps | awk '/[m]fcd/ {c++} END{print "proc_mfcd=" c+0}'
  awk 'NR>1 && $4!="00:00:00:00:00:00" {print "arp:"$1":"$4}' /proc/net/arp
  echo -n "time="
  date '+%Y-%m-%d %H:%M:%S' 2>/dev/null
  exit 0
fi
if [ "$cmd" = "ping" ]; then
  cat /var/run/likej_req 2>/dev/null | tr -cd 'A-Za-z0-9.:_-' > /var/run/likej_req_clean
  host=`cat /var/run/likej_req_clean 2>/dev/null`
  if [ -z "$host" ]; then
    echo "error=invalid_target"
    exit 0
  fi
  case "$host" in
    -*) echo "error=invalid_target"; exit 0 ;;
  esac
  echo "PING $host ..."
  rm -f /var/run/likej_ping.out
  ping "$host" > /var/run/likej_ping.out 2>&1 &
  pid=$!
  sleep 3
  kill -INT $pid 2>/dev/null
  sleep 1
  kill $pid 2>/dev/null
  cat /var/run/likej_ping.out 2>/dev/null
  echo ""
  echo "DONE"
  exit 0
fi
if [ "$cmd" = "dns" ]; then
  cat /var/run/likej_req 2>/dev/null | tr -cd 'A-Za-z0-9.:_-' > /var/run/likej_req_clean
  host=`cat /var/run/likej_req_clean 2>/dev/null`
  if [ -z "$host" ]; then
    echo "error=invalid_target"
    exit 0
  fi
  case "$host" in
    -*) echo "error=invalid_target"; exit 0 ;;
  esac
  echo "DNS QUERY $host ..."
  /usr/sbin/dnsquery -s 192.168.0.1 -d "$host" -i -t 2 2>&1
  echo ""
  echo "DONE"
  exit 0
fi
if [ "$cmd" = "time" ]; then
  echo -n "epoch="
  date +%s 2>/dev/null
  echo -n "time="
  date '+%Y-%m-%d %H:%M:%S' 2>/dev/null
  exit 0
fi
if [ "$cmd" = "sync_time" ]; then
  req=`cat /var/run/likej_req 2>/dev/null | tr -cd '0-9.:-'`
  okt=`awk -v t="$req" 'BEGIN{ if (t ~ /^[0-9][0-9][0-9][0-9]\.[0-9][0-9]\.[0-9][0-9]-[0-9][0-9]:[0-9][0-9]:[0-9][0-9]$/) print 1; else print 0 }'`
  if [ "$okt" != "1" ]; then
    echo "error=invalid_time"
    exit 0
  fi
  date -u "$req" >/dev/null 2>&1
  echo "ok=1"
  echo -n "epoch="
  date +%s 2>/dev/null
  exit 0
fi
if [ "$cmd" = "wifi_restart" ]; then
  echo "Restarting Wi-Fi service..."
  /usr/sbin/service PHYINF.WIFI restart 2>&1
  sleep 2
  echo "DONE"
  exit 0
fi
if [ "$cmd" = "dns_restart" ]; then
  echo "Restarting DNS service..."
  /usr/sbin/service DNS restart 2>&1
  sleep 1
  echo "DONE"
  exit 0
fi
if [ "$cmd" = "reboot" ]; then
  (sleep 1; /sbin/reboot) >/dev/null 2>&1 &
  echo "REBOOT_SCHEDULED"
  exit 0
fi
if [ "$cmd" = "diagnostics" ]; then
  echo "== LIKEJ DIAGNOSTICS =="
  echo -n "TIME: "
  date '+%Y-%m-%d %H:%M:%S' 2>/dev/null
  echo -n "VERSION: "
  cat /etc/version 2>/dev/null
  echo -n "KERNEL: "
  cat /proc/version
  echo -n "UPTIME: "
  awk '{print $1}' /proc/uptime
  echo -n "LOADAVG: "
  cat /proc/loadavg
  echo "--- MEMORY ---"
  awk '/^MemTotal:|^MemFree:|^Buffers:|^Cached:/{print}' /proc/meminfo
  echo "--- INTERFACE br0 ---"
  ifconfig br0 2>&1
  echo "--- ROUTES ---"
  cat /proc/net/route
  echo "--- ARP ---"
  cat /proc/net/arp
  echo "--- PROCESSES ---"
  ps
  exit 0
fi
echo "error=unknown_action"
