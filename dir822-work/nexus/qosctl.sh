#!/bin/sh
# DIR-822 C1 LIKEJ: per-device traffic limits & priority control (API backend)
if [ -z "$LIKEJ_QOS_DB" ]; then LIKEJ_QOS_DB=/var/run/likej_qos.tsv; fi
if [ -z "$LIKEJ_QOS_LOCK" ]; then LIKEJ_QOS_LOCK=/var/run/likej_qos.lock; fi
if [ -z "$LIKEJ_QOS_CHANGED" ]; then LIKEJ_QOS_CHANGED=/var/run/likej_qos_changed; fi
if [ -z "$LIKEJ_QOS_XML" ]; then LIKEJ_QOS_XML=/device/likej_qos; fi
if [ -z "$LIKEJ_QOS_PERSIST" ]; then LIKEJ_QOS_PERSIST=/var/run/likej_qos_persist; fi

cmd="$1"

if [ "$cmd" = "init" ]; then
  if [ ! -f "$LIKEJ_QOS_DB" ]; then
    mkdir -p /var/run
    echo "settings|0|0|0|1|2" > "$LIKEJ_QOS_DB"
  fi
  exit 0
fi

if [ "$cmd" = "restore" ]; then
  if [ ! -f "$LIKEJ_QOS_DB" ]; then
    mkdir -p /var/run
    raw=`/usr/sbin/xmldbc -g "$LIKEJ_QOS_XML" 2>/dev/null`
    if [ -n "$raw" ]; then
      echo -n "$raw" | tr ';' '\n' | awk -F '|' '
        function validmac(m, a,n,i){ if(length(m)!=17) return 0; n=split(m,a,":"); if(n!=6) return 0; for(i=1;i<=6;i++){ if(a[i] !~ /^[0-9a-f][0-9a-f]$/) return 0 } if(m=="00:00:00:00:00:00") return 0; return 1 }
        BEGIN { have=0 }
        $1=="settings" {
          en=$2+0; up=$3+0; dn=$4+0; wp=$5+0; lp=$6+0;
          if ($2!="0" && $2!="1") en=0;
          if (up<0 || up>10000000) up=0;
          if (dn<0 || dn>10000000) dn=0;
          if (wp<0 || wp>3) wp=1;
          if (lp<0 || lp>3) lp=2;
          if (!have) { printf "settings|%d|%d|%d|%d|%d\n", en, up, dn, wp, lp; have=1; }
          next;
        }
        $1=="device" {
          mac=tolower($2);
          if (!validmac(mac)) next;
          name=$3;
          gsub(/[\001-\037\177|;]/, " ", name);
          gsub(/^[ \t]+/, "", name);
          gsub(/[ \t]+$/, "", name);
          if (name=="") name=mac;
          if (length(name)>480) name=substr(name,1,480);
          dn=$4+0; up=$5+0; pr=$6+0;
          if (dn<0 || dn>1000000 || up<0 || up>1000000 || pr<0 || pr>3) next;
          if (dn==0 && up==0 && pr>=3) next;
          if (seen[mac]++) next;
          printf "device|%s|%s|%d|%d|%d\n", mac, name, dn, up, pr;
        }
        END { if (!have) print "settings|0|0|0|1|2"; }
      ' > "$LIKEJ_QOS_DB.tmp"
      if [ -s "$LIKEJ_QOS_DB.tmp" ]; then
        mv "$LIKEJ_QOS_DB.tmp" "$LIKEJ_QOS_DB"
      else
        rm -f "$LIKEJ_QOS_DB.tmp"
        echo "settings|0|0|0|1|2" > "$LIKEJ_QOS_DB"
      fi
    else
      echo "settings|0|0|0|1|2" > "$LIKEJ_QOS_DB"
    fi
  fi
  exit 0
fi

if [ "$cmd" = "list" ]; then
  if [ -f "$LIKEJ_QOS_DB" ]; then
    awk -F '|' '$1=="device" { printf "device=%s|%s|%d|%d|%d\n", $2, $3, $4+0, $5+0, $6+0 }' "$LIKEJ_QOS_DB"
  fi
  echo "DONE"
  exit 0
fi

if [ "$cmd" = "status" ]; then
  if [ ! -f "$LIKEJ_QOS_DB" ]; then
    sh /var/htdocs/web/likej/qosctl.sh init >/dev/null 2>&1
  fi
  awk -F '|' '$1=="settings" { printf "enabled=%d\nup_kbps=%d\ndown_kbps=%d\nwifi_priority=%d\nlan_priority=%d\n", $2+0, $3+0, $4+0, $5+0, $6+0; exit }' "$LIKEJ_QOS_DB"
  if [ -f /var/run/likej_qos.state ]; then cat /var/run/likej_qos.state; fi
  awk -F '|' '$1=="device" { printf "device=%s|%s|%d|%d|%d\n", $2, $3, $4+0, $5+0, $6+0 }' "$LIKEJ_QOS_DB"
  echo "DONE"
  exit 0
fi

if [ "$cmd" = "api" ]; then
  req="$2"
  op=`echo "$req" | awk -F '|' '{print $1}'`
  f2=`echo "$req" | awk -F '|' '{print $2}'`
  f3=`echo "$req" | awk -F '|' '{print $3}'`
  f4=`echo "$req" | awk -F '|' '{print $4}'`
  f5=`echo "$req" | awk -F '|' '{print $5}'`
  f6=`echo "$req" | awk -F '|' '{print $6}'`
  if [ "$op" = "status" ]; then
    sh /var/htdocs/web/likej/qosctl.sh status 2>&1
    exit 0
  fi
  if [ "$op" = "list" ]; then
    sh /var/htdocs/web/likej/qosctl.sh list 2>&1
    exit 0
  fi
  if [ "$op" = "settings" ]; then
    sh /var/htdocs/web/likej/qosctl.sh set_settings "$f2" "$f3" "$f4" "$f5" "$f6" 2>&1
    exit 0
  fi
  if [ "$op" = "device" ] || [ "$op" = "set_device" ]; then
    sh /var/htdocs/web/likej/qosctl.sh set_device "$f2" "$f3" "$f4" "$f5" "$f6" 2>&1
    exit 0
  fi
  if [ "$op" = "remove" ] || [ "$op" = "remove_device" ]; then
    sh /var/htdocs/web/likej/qosctl.sh remove_device "$f2" 2>&1
    exit 0
  fi
  echo "error=unknown_qos_cmd"
  exit 0
fi

if [ "$cmd" = "persist" ]; then
  if [ ! -f "$LIKEJ_QOS_DB" ]; then exit 0; fi
  val=`awk -F '|' '
    $1=="settings" { s=sprintf("settings|%d|%d|%d|%d|%d",$2+0,$3+0,$4+0,$5+0,$6+0) }
    $1=="device" { s=sprintf("device|%s|%s|%d|%d|%d",$2,$3,$4+0,$5+0,$6+0) }
    $1!="settings" && $1!="device" { next }
    { printf "%s%s", (n++?";":""), s }
  ' "$LIKEJ_QOS_DB" 2>/dev/null`
  if [ -n "$val" ]; then
    /usr/sbin/xmldbc -s "$LIKEJ_QOS_XML" "$val" >/dev/null 2>&1
  else
    /usr/sbin/xmldbc -X "$LIKEJ_QOS_XML" >/dev/null 2>&1
  fi
  /etc/scripts/dbsave.sh >/dev/null 2>&1
  exit 0
fi

if [ "$cmd" = "set_settings" ]; then
  enabled="$2"
  up="$3"
  down="$4"
  wifi="$5"
  lan="$6"
  if [ "$enabled" != "0" ] && [ "$enabled" != "1" ]; then
    echo "error=invalid_enabled"
    exit 0
  fi
  ok=`awk -v v="$up" 'BEGIN{ if (v ~ /^[0-9]+$/ && v+0>=0 && v+0<=10000000) print 1; else print 0 }'`
  if [ "$ok" != "1" ]; then echo "error=invalid_up_kbps"; exit 0; fi
  ok=`awk -v v="$down" 'BEGIN{ if (v ~ /^[0-9]+$/ && v+0>=0 && v+0<=10000000) print 1; else print 0 }'`
  if [ "$ok" != "1" ]; then echo "error=invalid_down_kbps"; exit 0; fi
  if [ "$enabled" = "1" ]; then
    if [ "$up" -le 0 ] || [ "$down" -le 0 ]; then
      echo "error=invalid_bandwidth"
      exit 0
    fi
  fi
  ok=`awk -v v="$wifi" 'BEGIN{ if (v ~ /^[0-9]+$/ && v+0>=0 && v+0<=3) print 1; else print 0 }'`
  if [ "$ok" != "1" ]; then echo "error=invalid_wifi_priority"; exit 0; fi
  ok=`awk -v v="$lan" 'BEGIN{ if (v ~ /^[0-9]+$/ && v+0>=0 && v+0<=3) print 1; else print 0 }'`
  if [ "$ok" != "1" ]; then echo "error=invalid_lan_priority"; exit 0; fi
  action="settings"
fi

if [ "$cmd" = "set_device" ]; then
  mac=`echo "$2" | tr 'A-F' 'a-f'`
  name=`echo "$3" | awk 'NR==1 { gsub(/[\001-\037\177|;]/, " "); gsub(/^ +/, ""); gsub(/ +$/, ""); if (length($0)>480) $0=substr($0,1,480); print }'`
  down="$4"
  up="$5"
  prio="$6"
  okmac=`awk -v m="$mac" 'BEGIN{ if (m ~ /^[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]$/ && m != "00:00:00:00:00:00") print 1; else print 0 }'`
  if [ "$okmac" != "1" ]; then echo "error=invalid_mac"; exit 0; fi
  if [ -z "$name" ]; then name="$mac"; fi
  ok=`awk -v v="$down" 'BEGIN{ if (v ~ /^[0-9]+$/ && v+0>=0 && v+0<=1000000) print 1; else print 0 }'`
  if [ "$ok" != "1" ]; then echo "error=invalid_down_kbps"; exit 0; fi
  ok=`awk -v v="$up" 'BEGIN{ if (v ~ /^[0-9]+$/ && v+0>=0 && v+0<=1000000) print 1; else print 0 }'`
  if [ "$ok" != "1" ]; then echo "error=invalid_up_kbps"; exit 0; fi
  ok=`awk -v v="$prio" 'BEGIN{ if (v ~ /^[0-9]+$/ && v+0>=0 && v+0<=3) print 1; else print 0 }'`
  if [ "$ok" != "1" ]; then echo "error=invalid_priority"; exit 0; fi
  if [ "$down" -eq 0 ] && [ "$up" -eq 0 ] && [ "$prio" -ge 3 ]; then
    cmd="remove_device"
    action="remove"
  else
    action="device"
  fi
fi

if [ "$cmd" = "remove_device" ]; then
  mac=`echo "$2" | tr 'A-F' 'a-f'`
  okmac=`awk -v m="$mac" 'BEGIN{ if (m ~ /^[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]$/ && m != "00:00:00:00:00:00") print 1; else print 0 }'`
  if [ "$okmac" != "1" ]; then echo "error=invalid_mac"; exit 0; fi
  action="remove"
fi

if [ "$action" != "settings" ] && [ "$action" != "device" ] && [ "$action" != "remove" ]; then
  echo "error=unknown_qos_cmd"
  exit 0
fi

tries=0
acquired=0
while [ "$acquired" = "0" ]; do
  if mkdir "$LIKEJ_QOS_LOCK" 2>/dev/null; then
    echo $$ > "$LIKEJ_QOS_LOCK/pid"
    acquired=1
  else
    pid=`cat "$LIKEJ_QOS_LOCK/pid" 2>/dev/null`
    if [ -n "$pid" ] && [ ! -d "/proc/$pid" ]; then
      rm -rf "$LIKEJ_QOS_LOCK"
      continue
    fi
    tries=`expr $tries + 1`
    if [ "$tries" -ge 15 ]; then
      echo "error=busy"
      exit 0
    fi
    sleep 1
  fi
done

if [ ! -f "$LIKEJ_QOS_DB" ]; then
  echo "settings|0|0|0|1|2" > "$LIKEJ_QOS_DB"
fi
tmp="$LIKEJ_QOS_DB.new"
if [ "$action" = "settings" ]; then
  awk -F '|' -v en="$enabled" -v up="$up" -v dn="$down" -v wp="$wifi" -v lp="$lan" '
    BEGIN { done=0 }
    $1=="settings" && !done { printf "settings|%d|%d|%d|%d|%d\n", en+0, up+0, dn+0, wp+0, lp+0; done=1; next }
    NF { print }
    END { if (!done) printf "settings|%d|%d|%d|%d|%d\n", en+0, up+0, dn+0, wp+0, lp+0 }
  ' "$LIKEJ_QOS_DB" > "$tmp" 2>/dev/null
elif [ "$action" = "device" ]; then
  awk -F '|' -v mac="$mac" -v name="$name" -v dn="$down" -v up="$up" -v pr="$prio" '
    BEGIN { done=0 }
    $1=="device" && tolower($2)==mac {
      if (!done) { printf "device|%s|%s|%d|%d|%d\n", mac, name, dn+0, up+0, pr+0; done=1 }
      next
    }
    NF { print }
    END { if (!done) printf "device|%s|%s|%d|%d|%d\n", mac, name, dn+0, up+0, pr+0 }
  ' "$LIKEJ_QOS_DB" > "$tmp" 2>/dev/null
else
  awk -F '|' -v mac="$mac" '$1=="device" && tolower($2)==mac { next } NF { print }' "$LIKEJ_QOS_DB" > "$tmp" 2>/dev/null
fi
if [ -s "$tmp" ]; then
  mv "$tmp" "$LIKEJ_QOS_DB"
else
  rm -f "$tmp"
  echo "settings|0|0|0|1|2" > "$LIKEJ_QOS_DB"
fi

touch "$LIKEJ_QOS_CHANGED"
echo 1 > "$LIKEJ_QOS_PERSIST"
rm -rf "$LIKEJ_QOS_LOCK"
out=`sh /var/htdocs/web/likej/qosapply.sh force 2>&1`
bad=`echo "$out" | grep -c '^error='`
if [ "$bad" != "0" ]; then
  echo "$out"
else
  echo "ok=1"
fi
exit 0