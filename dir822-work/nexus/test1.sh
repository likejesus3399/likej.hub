#!/bin/sh
cmd="$1"
case "$cmd" in
status)
  echo "uptime=$(awk '{print $1}' /proc/uptime)"
  echo "loadavg=$(awk '{print $1" "$2" "$3}' /proc/loadavg)"
  awk '/^MemTotal:/{print "mem_total="$2} /^MemFree:/{print "mem_free="$2} /^Buffers:/{print "mem_buffers="$2} /^Cached:/{print "mem_cached="$2}' /proc/meminfo
  echo "conntrack=$(cat /proc/sys/net/netfilter/nf_conntrack_count 2>/dev/null)"
  echo "default_route=$(awk '$2=="00000000"{f=1} END{print f+0}' /proc/net/route)"
  echo "proc_httpd=$(ps | awk '/[h]ttpd/ {c++} END{print c+0}')"
  echo "time=$(date '+%Y-%m-%d %H:%M:%S' 2>/dev/null)"
  ;;
esac
