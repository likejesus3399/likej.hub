#!/bin/sh
# DIR-822 C1 LIKEJ: QoS daemon (boot restore + ARP/WAN reapply)
if [ -z "$LIKEJ_QOS_DB" ]; then LIKEJ_QOS_DB=/var/run/likej_qos.tsv; fi
if [ -z "$LIKEJ_QOS_CHANGED" ]; then LIKEJ_QOS_CHANGED=/var/run/likej_qos_changed; fi
if [ -z "$LIKEJ_QOS_PIDFILE" ]; then LIKEJ_QOS_PIDFILE=/var/run/likej_qosd.pid; fi
if [ -z "$LIKEJ_QOS_PERSIST" ]; then LIKEJ_QOS_PERSIST=/var/run/likej_qos_persist; fi

mkdir -p /var/run
echo $$ > "$LIKEJ_QOS_PIDFILE"
layout=`/usr/sbin/xmldbc -g /device/layout 2>/dev/null`
if [ "$layout" != "router" ]; then layout="bridge"; else layout="router"; fi
echo "$layout" > /var/run/likej_qos_layout
sh /var/htdocs/web/likej/qosctl.sh restore >/dev/null 2>&1
sh /var/htdocs/web/likej/qosctl.sh init >/dev/null 2>&1
sh /var/htdocs/web/likej/qosapply.sh force >/dev/null 2>&1

while true; do
  if [ -f "$LIKEJ_QOS_PERSIST" ]; then
    rm -f "$LIKEJ_QOS_PERSIST"
    sh /var/htdocs/web/likej/qosctl.sh persist >/dev/null 2>&1
  fi
  if [ -f "$LIKEJ_QOS_CHANGED" ]; then
    rm -f "$LIKEJ_QOS_CHANGED"
    sh /var/htdocs/web/likej/qosapply.sh force >/dev/null 2>&1
  else
    sh /var/htdocs/web/likej/qosapply.sh >/dev/null 2>&1
  fi
  sleep 5
done