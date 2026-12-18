#!/bin/sh
# DIR-822 C1 LIKEJ: scheduled internet block control (API backend)
if [ -z "$LIKEJ_SCHED_DB" ]; then LIKEJ_SCHED_DB=/var/run/likej_schedules.tsv; fi
if [ -z "$LIKEJ_SCHED_LOCK" ]; then LIKEJ_SCHED_LOCK=/var/run/likej_block.lock; fi
if [ -z "$LIKEJ_SCHED_CHANGED" ]; then LIKEJ_SCHED_CHANGED=/var/run/likej_schedule_changed; fi

cmd="$1"

if [ "$cmd" = "list" ]; then
  tm=`date '+%u %H %M' 2>/dev/null`
  dow=`echo "$tm" | awk '{print $1}'`
  nowmin=`echo "$tm" | awk '{print $2*60+$3}'`
  if [ -f "$LIKEJ_SCHED_DB" ]; then
    awk -F '|' -v dow="$dow" -v now="$nowmin" '
      NF>=6 && $1!="" {
        id=$1; mac=$2; days=$3; st=$4+0; en=$5+0; on=$6+0;
        printf "schedule=%s|%s|%s|%d|%d|%d\n", id, mac, days, st, en, on;
        if (on==1 && days!="" && mac!="") {
          pd=(dow==1?7:dow-1); act=0;
          if (st<en) { if (index(days,dow)>0 && now>=st && now<en) act=1; }
          else if (st>en) {
            if (index(days,dow)>0 && now>=st) act=1;
            if (index(days,pd)>0 && now<en) act=1;
          }
          if (act) printf "active=%s|%s\n", id, mac;
        }
      }' "$LIKEJ_SCHED_DB"
  fi
  echo "time="`date '+%Y-%m-%d %H:%M:%S' 2>/dev/null`
  echo "epoch="`date +%s 2>/dev/null`
  echo "DONE"
  exit 0
fi

if [ "$cmd" = "add" ]; then
  mac=`echo "$2" | tr 'A-F' 'a-f'`
  days="$3"
  start="$4"
  end="$5"
  enabled="$6"
  okmac=`awk -v m="$mac" 'BEGIN{ if (m ~ /^[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]$/ && m != "00:00:00:00:00:00") print 1; else print 0 }'`
  if [ "$okmac" != "1" ]; then echo "error=invalid_mac"; exit 0; fi
  okdays=`awk -v s="$days" 'BEGIN{ if (s=="" || s !~ /^[1-7]+$/) {print 0; exit} for(i=1;i<=length(s);i++){c=substr(s,i,1); if(seen[c]++){print 0; exit}} print 1 }'`
  if [ "$okdays" != "1" ]; then echo "error=invalid_days"; exit 0; fi
  oktime=`awk -v s="$start" -v e="$end" 'BEGIN{ if (s ~ /^[0-9]+$/ && e ~ /^[0-9]+$/ && s+0>=0 && s+0<=1439 && e+0>=0 && e+0<=1439 && s+0!=e+0) print 1; else print 0 }'`
  if [ "$oktime" != "1" ]; then echo "error=invalid_time"; exit 0; fi
  if [ "$enabled" != "0" ] && [ "$enabled" != "1" ]; then enabled="1"; fi
fi

if [ "$cmd" = "remove" ] || [ "$cmd" = "toggle" ]; then
  id="$2"
  okid=`awk -v n="$id" 'BEGIN{ if (n ~ /^[0-9]+$/ && n+0>0) print 1; else print 0 }'`
  if [ "$okid" != "1" ]; then echo "error=invalid_id"; exit 0; fi
fi

if [ "$cmd" = "add" ] || [ "$cmd" = "remove" ] || [ "$cmd" = "toggle" ]; then
  tries=0
  acquired=0
  while [ "$acquired" = "0" ]; do
    if mkdir "$LIKEJ_SCHED_LOCK" 2>/dev/null; then
      echo $$ > "$LIKEJ_SCHED_LOCK/pid"
      acquired=1
    else
      pid=`cat "$LIKEJ_SCHED_LOCK/pid" 2>/dev/null`
      if [ -n "$pid" ] && [ ! -d "/proc/$pid" ]; then
        rm -rf "$LIKEJ_SCHED_LOCK"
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

  if [ ! -f "$LIKEJ_SCHED_DB" ]; then echo -n "" > "$LIKEJ_SCHED_DB"; fi
  tmp="$LIKEJ_SCHED_DB.new"
  if [ "$cmd" = "add" ]; then
    newid=`awk -F '|' 'BEGIN{m=0} $1+0>m{m=$1+0} END{print m+1}' "$LIKEJ_SCHED_DB"`
    awk -F '|' '{print}' "$LIKEJ_SCHED_DB" > "$tmp" 2>/dev/null
    echo "$newid|$mac|$days|$start|$end|$enabled" >> "$tmp"
  elif [ "$cmd" = "remove" ]; then
    awk -F '|' -v id="$id" '$1+0!=id+0 {print}' "$LIKEJ_SCHED_DB" > "$tmp" 2>/dev/null
  else
    awk -F '|' -v id="$id" '$1+0==id+0 { $6=($6+0==1?0:1); print $1"|"$2"|"$3"|"$4"|"$5"|"$6; next } {print}' "$LIKEJ_SCHED_DB" > "$tmp" 2>/dev/null
  fi
  if [ -s "$tmp" ]; then
    mv "$tmp" "$LIKEJ_SCHED_DB"
  else
    rm -f "$tmp"
    echo -n "" > "$LIKEJ_SCHED_DB"
  fi
  touch "$LIKEJ_SCHED_CHANGED"
  rm -rf "$LIKEJ_SCHED_LOCK"
  echo "ok=1"
  exit 0
fi

echo "error=unknown_schedule_cmd"
