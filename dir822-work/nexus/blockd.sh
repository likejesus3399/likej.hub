#!/bin/sh
# DIR-822 C1 LIKEJ: timed + scheduled internet block daemon
if [ -z "$LIKEJ_BLOCK_DB" ]; then LIKEJ_BLOCK_DB=/var/run/likej_blocks.tsv; fi
if [ -z "$LIKEJ_BLOCK_LOCK" ]; then LIKEJ_BLOCK_LOCK=/var/run/likej_block.lock; fi
if [ -z "$LIKEJ_BLOCK_CHANGED" ]; then LIKEJ_BLOCK_CHANGED=/var/run/likej_block_changed; fi
if [ -z "$LIKEJ_BLOCK_XML" ]; then LIKEJ_BLOCK_XML=/device/likej_blocks; fi
if [ -z "$LIKEJ_SCHED_DB" ]; then LIKEJ_SCHED_DB=/var/run/likej_schedules.tsv; fi
if [ -z "$LIKEJ_SCHED_ACTIVE" ]; then LIKEJ_SCHED_ACTIVE=/var/run/likej_sched_active.tsv; fi
if [ -z "$LIKEJ_SCHED_CHANGED" ]; then LIKEJ_SCHED_CHANGED=/var/run/likej_schedule_changed; fi
if [ -z "$LIKEJ_SCHED_XML" ]; then LIKEJ_SCHED_XML=/device/likej_schedules; fi
if [ -z "$LIKEJ_BLOCK_CHAIN" ]; then LIKEJ_BLOCK_CHAIN=LIKEJ_BLOCK; fi
if [ -z "$LIKEJ_BLOCK_RULES_TMP" ]; then LIKEJ_BLOCK_RULES_TMP=/var/run/likej_block_rules.txt; fi
if [ -z "$LIKEJ_BLOCK_PIDFILE" ]; then LIKEJ_BLOCK_PIDFILE=/var/run/likej_blockd.pid; fi

rm -rf "$LIKEJ_BLOCK_LOCK"
mkdir -p /var/run
echo $$ > "$LIKEJ_BLOCK_PIDFILE"
if [ ! -f "$LIKEJ_BLOCK_DB" ]; then
  raw=`/usr/sbin/xmldbc -g "$LIKEJ_BLOCK_XML" 2>/dev/null`
  if [ -n "$raw" ]; then
    echo -n "$raw" | tr ';' '\n' | awk -F '|' 'function validmac(m, a,n,i){ if(length(m)!=17) return 0; n=split(m,a,":"); if(n!=6) return 0; for(i=1;i<=6;i++){ if(a[i] !~ /^[0-9a-f][0-9a-f]$/) return 0 } if(m=="00:00:00:00:00:00") return 0; return 1 } { gsub(/\r/,"",$3); mac=tolower($1); rem=$2+0; ip=$3; if(!validmac(mac) || rem<=0) next; if(ip=="-" || ip !~ /^[0-9.]+$/) ip=""; printf "%s|%d|%s\n", mac, rem, ip }' > "$LIKEJ_BLOCK_DB"
  else
    echo -n "" > "$LIKEJ_BLOCK_DB"
  fi
fi
if [ ! -f "$LIKEJ_SCHED_DB" ]; then
  sraw=`/usr/sbin/xmldbc -g "$LIKEJ_SCHED_XML" 2>/dev/null`
  if [ -n "$sraw" ]; then
    echo -n "$sraw" | tr ';' '\n' | awk -F '|' 'function validmac(m, a,n,i){ if(length(m)!=17) return 0; n=split(m,a,":"); if(n!=6) return 0; for(i=1;i<=6;i++){ if(a[i] !~ /^[0-9a-f][0-9a-f]$/) return 0 } if(m=="00:00:00:00:00:00") return 0; return 1 } function validdays(s,i,c,seen){ if(s=="" || s !~ /^[1-7]+$/) return 0; for(i=1;i<=length(s);i++){c=substr(s,i,1); if(seen[c]++) return 0} return 1 } { gsub(/\r/,"",$6); id=$1+0; mac=tolower($2); days=$3; st=$4+0; en=$5+0; on=$6+0; if(id<=0 || !validmac(mac) || !validdays(days) || st<0 || st>1439 || en<0 || en>1439 || st==en) next; if(on!=0 && on!=1) on=1; printf "%d|%s|%s|%d|%d|%d\n", id, mac, days, st, en, on }' > "$LIKEJ_SCHED_DB"
  else
    echo -n "" > "$LIKEJ_SCHED_DB"
  fi
fi
echo -n "" > "$LIKEJ_SCHED_ACTIVE"

last_up=0
last_persist=0
last_sync=0
last_was_active=0
changed_apply=0
sched_last="__init__"
while true; do
  up=`cut -d. -f1 /proc/uptime 2>/dev/null`
  if [ -z "$up" ]; then up=0; fi
  delta=0
  if [ "$last_up" -gt 0 ]; then
    delta=`expr $up - $last_up`
    if [ "$delta" -lt 0 ]; then delta=0; fi
  fi
  last_up=$up
  expired=0
  changed=0
  sched_changed=0
  sched_dirty=0
  active=0

  tries=0
  acquired=0
  while [ "$acquired" = "0" ]; do
    if mkdir "$LIKEJ_BLOCK_LOCK" 2>/dev/null; then
      echo $$ > "$LIKEJ_BLOCK_LOCK/pid"
      acquired=1
    else
      pid=`cat "$LIKEJ_BLOCK_LOCK/pid" 2>/dev/null`
      if [ -n "$pid" ] && [ ! -d "/proc/$pid" ]; then
        rm -rf "$LIKEJ_BLOCK_LOCK"
        continue
      fi
      tries=`expr $tries + 1`
      if [ "$tries" -ge 5 ]; then
        break
      fi
      sleep 1
    fi
  done
  if [ "$acquired" != "1" ]; then
    sleep 1
    continue
  fi

  if [ "$delta" -gt 0 ] && [ -f "$LIKEJ_BLOCK_DB" ] && [ -s "$LIKEJ_BLOCK_DB" ]; then
    tmp="$LIKEJ_BLOCK_DB.tick"
    awk -F '|' -v d="$delta" 'BEGIN{ex=0} NF {r=$2+0-d; if(r>0){printf "%s|%d|%s\n",$1,r,$3} else {ex=1}} END{if(ex) exit 3}' "$LIKEJ_BLOCK_DB" > "$tmp"
    rc=$?
    if [ "$rc" -eq 3 ]; then expired=1; fi
    if [ "$rc" -eq 0 ] || [ "$rc" -eq 3 ]; then
      mv "$tmp" "$LIKEJ_BLOCK_DB" 2>/dev/null || echo -n "" > "$LIKEJ_BLOCK_DB"
    else
      rm -f "$tmp"
    fi
  fi
  if [ -f "$LIKEJ_BLOCK_CHANGED" ]; then
    rm -f "$LIKEJ_BLOCK_CHANGED"
    changed=1
  fi
  if [ -f "$LIKEJ_SCHED_CHANGED" ]; then
    rm -f "$LIKEJ_SCHED_CHANGED"
    sched_changed=1
  fi
  if [ -s "$LIKEJ_BLOCK_DB" ]; then active=1; fi

  interval=600
  if [ "$expired" = "0" ] && [ "$active" = "1" ]; then
    maxrem=`awk -F '|' 'BEGIN{m=0} {if($2+0>m) {m=$2+0}} END{print m}' "$LIKEJ_BLOCK_DB"`
    if [ "$maxrem" -le 1800 ]; then interval=60; fi
  fi
  persist_now=0
  if [ "$changed" = "1" ]; then persist_now=1; fi
  if [ "$expired" = "1" ]; then persist_now=1; fi
  if [ "$active" = "1" ] && [ "$last_persist" -gt 0 ]; then
    elapsed=`expr $up - $last_persist`
    if [ "$elapsed" -ge "$interval" ]; then persist_now=1; fi
  fi
  ptmp=""
  val=""
  if [ "$persist_now" = "1" ]; then
    ptmp="$LIKEJ_BLOCK_DB.persist"
    awk -F '|' 'BEGIN{first=1} { if ($1=="" || $2+0<=0) next; ip=$3; if (ip=="") ip="-"; if (!first) printf ";"; printf "%s|%d|%s", $1, $2+0, ip; first=0 }' "$LIKEJ_BLOCK_DB" 2>/dev/null > "$ptmp"
    val=`cat "$ptmp" 2>/dev/null`
    last_persist=$up
  elif [ "$active" = "1" ] && [ "$last_persist" -eq 0 ]; then
    last_persist=$up
  fi
  if [ "$active" = "0" ] && [ "$expired" = "0" ]; then
    last_persist=0
  fi
  rm -rf "$LIKEJ_BLOCK_LOCK"

  sched_raw=""
  if [ -f "$LIKEJ_SCHED_DB" ] && [ -s "$LIKEJ_SCHED_DB" ]; then
    tm=`date '+%u %H %M' 2>/dev/null`
    dow=`echo "$tm" | awk '{print $1}'`
    nowmin=`echo "$tm" | awk '{print $2*60+$3}'`
    sched_raw=`awk -F '|' -v dow="$dow" -v now="$nowmin" '
      NF>=6 {
        id=$1; mac=$2; days=$3; st=$4+0; en=$5+0; on=$6+0;
        if (on!=1 || days=="" || mac=="") next;
        pd=(dow==1?7:dow-1); act=0;
        if (st<en) { if (index(days,dow)>0 && now>=st && now<en) act=1; }
        else if (st>en) {
          if (index(days,dow)>0 && now>=st) act=1;
          if (index(days,pd)>0 && now<en) act=1;
        }
        if (act) printf "%s|%s\n", id, mac;
      }' "$LIKEJ_SCHED_DB" 2>/dev/null`
  fi
  if [ "$sched_raw" != "$sched_last" ]; then
    echo -n "$sched_raw" > "$LIKEJ_SCHED_ACTIVE" 2>/dev/null
    sched_last="$sched_raw"
    sched_dirty=1
  fi
  sched_active=0
  if [ -n "$sched_raw" ]; then sched_active=1; fi
  any_active=0
  if [ "$active" = "1" ] || [ "$sched_active" = "1" ]; then any_active=1; fi

  if [ "$persist_now" = "1" ]; then
    if [ -n "$val" ]; then
      /usr/sbin/xmldbc -s "$LIKEJ_BLOCK_XML" "$val" >/dev/null 2>&1
    else
      /usr/sbin/xmldbc -X "$LIKEJ_BLOCK_XML" >/dev/null 2>&1
    fi
    rm -f "$ptmp"
    /etc/scripts/dbsave.sh >/dev/null 2>&1
  fi

  if [ "$sched_changed" = "1" ]; then
    sptmp="$LIKEJ_SCHED_DB.persist"
    awk -F '|' 'BEGIN{first=1} NF>=6 { if ($1=="" || $2=="") next; if (!first) printf ";"; printf "%s|%s|%s|%d|%d|%s", $1, $2, $3, $4+0, $5+0, $6; first=0 }' "$LIKEJ_SCHED_DB" 2>/dev/null > "$sptmp"
    sval=`cat "$sptmp" 2>/dev/null`
    if [ -n "$sval" ]; then
      /usr/sbin/xmldbc -s "$LIKEJ_SCHED_XML" "$sval" >/dev/null 2>&1
    else
      /usr/sbin/xmldbc -X "$LIKEJ_SCHED_XML" >/dev/null 2>&1
    fi
    rm -f "$sptmp"
    /etc/scripts/dbsave.sh >/dev/null 2>&1
  fi

  if [ "$changed" = "1" ] || [ "$expired" = "1" ] || [ "$sched_changed" = "1" ] || [ "$sched_dirty" = "1" ]; then
    changed_apply=1
  fi
  do_sync=0
  if [ "$changed_apply" = "1" ]; then
    do_sync=1
    changed_apply=0
  elif [ "$any_active" = "1" ]; then
    if [ "$last_sync" -eq 0 ]; then
      do_sync=1
    else
      elapsed=`expr $up - $last_sync`
      if [ "$elapsed" -ge 3 ]; then do_sync=1; fi
    fi
  elif [ "$last_was_active" = "1" ] || [ "$last_sync" -eq 0 ]; then
    do_sync=1
  fi

  if [ "$do_sync" = "1" ]; then
    chain="$LIKEJ_BLOCK_CHAIN"
    list="$LIKEJ_BLOCK_RULES_TMP"
    echo -n "" > "$list"
    if [ -f "$LIKEJ_BLOCK_DB" ]; then
      awk -F '|' '$2+0>0 && $1!="" {print $1}' "$LIKEJ_BLOCK_DB" > "$list"
    fi
    if [ -f "$LIKEJ_SCHED_ACTIVE" ]; then
      awk -F '|' 'NF>=2 && $2!="" {print $2}' "$LIKEJ_SCHED_ACTIVE" >> "$list"
    fi
    if [ -s "$list" ]; then
      awk 'NF && !seen[$0]++' "$list" > "$list.uniq"
      mv "$list.uniq" "$list" 2>/dev/null
    fi
    if [ ! -s "$list" ]; then
      while /usr/sbin/iptables -D FORWARD -j "$chain" >/dev/null 2>&1; do true; done
      /usr/sbin/iptables -F "$chain" >/dev/null 2>&1
      /usr/sbin/iptables -X "$chain" >/dev/null 2>&1
    else
      havechain=0
      if /usr/sbin/iptables -S "$chain" >/dev/null 2>&1; then havechain=1; fi
      if [ "$havechain" = "0" ]; then
        /usr/sbin/iptables -N "$chain" >/dev/null 2>&1
      fi
      want=`awk 'END{print NR}' "$list"`
      actual=`/usr/sbin/iptables -S "$chain" 2>/dev/null | grep -c '^-A '`
      need=0
      if [ "$actual" != "$want" ]; then need=1; fi
      if [ "$need" = "0" ]; then
        rules=`/usr/sbin/iptables -S "$chain" 2>/dev/null`
        for mac in `cat "$list"`; do
          found=`echo "$rules" | grep -ci "mac-source $mac"`
          if [ "$found" = "0" ]; then need=1; fi
        done
      fi
      if [ "$need" = "1" ]; then
        /usr/sbin/iptables -F "$chain" >/dev/null 2>&1
        for mac in `cat "$list"`; do
          /usr/sbin/iptables -A "$chain" -m mac --mac-source "$mac" -j DROP >/dev/null 2>&1
        done
      fi
      first=`/usr/sbin/iptables -S FORWARD 2>/dev/null | awk 'NR==2{$1=$1; print}'`
      if [ "$first" != "-A FORWARD -j $chain" ]; then
        while /usr/sbin/iptables -D FORWARD -j "$chain" >/dev/null 2>&1; do true; done
        /usr/sbin/iptables -I FORWARD 1 -j "$chain" >/dev/null 2>&1
      fi
    fi
    rm -f "$list" "$list.uniq"
    last_sync=$up
  fi

  if [ "$any_active" = "1" ]; then
    last_was_active=1
  else
    last_was_active=0
  fi
  sleep 1
done
