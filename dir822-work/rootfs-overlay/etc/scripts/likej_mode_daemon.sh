#!/bin/sh
# Process router <-> bridge mode requests without invoking xmldbc inside
# an XMLDB runtime command handler (which would deadlock the XMLDB daemon).
while :; do
  if [ -f /var/run/likej_mode_req ]; then
    target=`cat /var/run/likej_mode_req 2>/dev/null | tr -cd 'a-z'`
    rm -f /var/run/likej_mode_req
    rm -f /var/run/likej_mode_result.tmp
    if [ "$target" = "router" ] || [ "$target" = "bridge" ]; then
      sh /etc/scripts/likej_mode.sh set "$target" > /var/run/likej_mode_result.tmp 2>&1
    else
      echo "ok=0" > /var/run/likej_mode_result.tmp
      echo "error=invalid_mode" >> /var/run/likej_mode_result.tmp
    fi
    mv /var/run/likej_mode_result.tmp /var/run/likej_mode_result
  fi
  sleep 1
done
