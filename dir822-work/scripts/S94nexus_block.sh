#!/bin/sh
# DIR-822 C1 NEXUS: start timed block daemon before stock S95consolepwd.sh blocks rcS
DAEMON=/htdocs/web/nexus/blockd.sh
PIDFILE=/var/run/nexus_blockd.pid
if [ "$1" = "start" ]; then
  mkdir -p /var/run
  running=0
  if [ -f "$PIDFILE" ]; then
    oldpid=`cat "$PIDFILE" 2>/dev/null`
    if [ -n "$oldpid" ] && [ -d "/proc/$oldpid" ]; then running=1; fi
  fi
  if [ "$running" = "0" ]; then
    rm -f "$PIDFILE"
    sh "$DAEMON" >/dev/null 2>&1 < /dev/null &
  fi
fi
if [ "$1" = "stop" ]; then
  if [ -f "$PIDFILE" ]; then
    oldpid=`cat "$PIDFILE" 2>/dev/null`
    if [ -n "$oldpid" ]; then kill "$oldpid" 2>/dev/null; fi
    rm -f "$PIDFILE"
  fi
fi
