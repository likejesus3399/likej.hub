import pathlib
BT=chr(96)
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nex=base/'nexus'

schedctl = r'''#!/bin/sh
# DIR-822 C1 NEXUS: scheduled internet block control (API backend)
if [ -z "$NEXUS_SCHED_DB" ]; then NEXUS_SCHED_DB=/var/run/nexus_schedules.tsv; fi
if [ -z "$NEXUS_SCHED_LOCK" ]; then NEXUS_SCHED_LOCK=/var/run/nexus_block.lock; fi
if [ -z "$NEXUS_SCHED_CHANGED" ]; then NEXUS_SCHED_CHANGED=/var/run/nexus_schedule_changed; fi

cmd="$1"

if [ "$cmd" = "list" ]; then
  tm=@BT@date '+%u %H %M' 2>/dev/null@BT@
  dow=@BT@echo "$tm" | awk '{print $1}'@BT@
  nowmin=@BT@echo "$tm" | awk '{print $2*60+$3}'@BT@
  if [ -f "$NEXUS_SCHED_DB" ]; then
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
      }' "$NEXUS_SCHED_DB"
  fi
  echo "time="@BT@date '+%Y-%m-%d %H:%M:%S' 2>/dev/null@BT@
  echo "epoch="@BT@date +%s 2>/dev/null@BT@
  echo "DONE"
  exit 0
fi

if [ "$cmd" = "add" ]; then
  mac=@BT@echo "$2" | tr 'A-F' 'a-f'@BT@
  days="$3"
  start="$4"
  end="$5"
  enabled="$6"
  okmac=@BT@awk -v m="$mac" 'BEGIN{ if (m ~ /^[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]$/ && m != "00:00:00:00:00:00") print 1; else print 0 }'@BT@
  if [ "$okmac" != "1" ]; then echo "error=invalid_mac"; exit 0; fi
  okdays=@BT@awk -v s="$days" 'BEGIN{ if (s=="" || s !~ /^[1-7]+$/) {print 0; exit} for(i=1;i<=length(s);i++){c=substr(s,i,1); if(seen[c]++){print 0; exit}} print 1 }'@BT@
  if [ "$okdays" != "1" ]; then echo "error=invalid_days"; exit 0; fi
  oktime=@BT@awk -v s="$start" -v e="$end" 'BEGIN{ if (s ~ /^[0-9]+$/ && e ~ /^[0-9]+$/ && s+0>=0 && s+0<=1439 && e+0>=0 && e+0<=1439 && s+0!=e+0) print 1; else print 0 }'@BT@
  if [ "$oktime" != "1" ]; then echo "error=invalid_time"; exit 0; fi
  if [ "$enabled" != "0" ] && [ "$enabled" != "1" ]; then enabled="1"; fi
fi

if [ "$cmd" = "remove" ] || [ "$cmd" = "toggle" ]; then
  id="$2"
  okid=@BT@awk -v n="$id" 'BEGIN{ if (n ~ /^[0-9]+$/ && n+0>0) print 1; else print 0 }'@BT@
  if [ "$okid" != "1" ]; then echo "error=invalid_id"; exit 0; fi
fi

if [ "$cmd" = "add" ] || [ "$cmd" = "remove" ] || [ "$cmd" = "toggle" ]; then
  tries=0
  acquired=0
  while [ "$acquired" = "0" ]; do
    if mkdir "$NEXUS_SCHED_LOCK" 2>/dev/null; then
      echo $$ > "$NEXUS_SCHED_LOCK/pid"
      acquired=1
    else
      pid=@BT@cat "$NEXUS_SCHED_LOCK/pid" 2>/dev/null@BT@
      if [ -n "$pid" ] && [ ! -d "/proc/$pid" ]; then
        rm -rf "$NEXUS_SCHED_LOCK"
        continue
      fi
      tries=@BT@expr $tries + 1@BT@
      if [ "$tries" -ge 15 ]; then
        echo "error=busy"
        exit 0
      fi
      sleep 1
    fi
  done

  if [ ! -f "$NEXUS_SCHED_DB" ]; then echo -n "" > "$NEXUS_SCHED_DB"; fi
  tmp="$NEXUS_SCHED_DB.new"
  if [ "$cmd" = "add" ]; then
    newid=@BT@awk -F '|' 'BEGIN{m=0} $1+0>m{m=$1+0} END{print m+1}' "$NEXUS_SCHED_DB"@BT@
    awk -F '|' '{print}' "$NEXUS_SCHED_DB" > "$tmp" 2>/dev/null
    echo "$newid|$mac|$days|$start|$end|$enabled" >> "$tmp"
  elif [ "$cmd" = "remove" ]; then
    awk -F '|' -v id="$id" '$1+0!=id+0 {print}' "$NEXUS_SCHED_DB" > "$tmp" 2>/dev/null
  else
    awk -F '|' -v id="$id" '$1+0==id+0 { $6=($6+0==1?0:1); print $1"|"$2"|"$3"|"$4"|"$5"|"$6; next } {print}' "$NEXUS_SCHED_DB" > "$tmp" 2>/dev/null
  fi
  if [ -s "$tmp" ]; then
    mv "$tmp" "$NEXUS_SCHED_DB"
  else
    rm -f "$tmp"
    echo -n "" > "$NEXUS_SCHED_DB"
  fi
  touch "$NEXUS_SCHED_CHANGED"
  rm -rf "$NEXUS_SCHED_LOCK"
  echo "ok=1"
  exit 0
fi

echo "error=unknown_schedule_cmd"
'''.replace('@BT@',BT)
(nex/'schedctl.sh').write_text(schedctl,encoding='utf-8',newline='\n')
print('schedctl', (nex/'schedctl.sh').stat().st_size)

# api.php insert blocks
p=nex/'api.php'; t=p.read_text(encoding='utf-8')
anchor='''  if ($action == "diagnostics") {'''
ins='''  if ($action == "schedule") {
    fwrite("w", "/var/run/nexus_req", $_GET["target"]);
    setattr("/runtime/nexus_api", "get", "sh /var/htdocs/web/nexus/api.sh schedule 2>&1");
    $out = get("", "/runtime/nexus_api");
    del("/runtime/nexus_api");
    echo $out;
  }
  if ($action == "time") {
    setattr("/runtime/nexus_api", "get", "sh /var/htdocs/web/nexus/api.sh time 2>&1");
    $out = get("", "/runtime/nexus_api");
    del("/runtime/nexus_api");
    echo $out;
  }
  if ($action == "sync_time") {
    fwrite("w", "/var/run/nexus_req", $_GET["target"]);
    setattr("/runtime/nexus_api", "get", "sh /var/htdocs/web/nexus/api.sh sync_time 2>&1");
    $out = get("", "/runtime/nexus_api");
    del("/runtime/nexus_api");
    echo $out;
  }
'''
assert anchor in t and 'action == "schedule"' not in t
t=t.replace(anchor, ins+anchor,1)
p.write_text(t,encoding='utf-8',newline='\n')
print('api.php', p.stat().st_size)

# api.sh insert schedule branch after block branch, and time branches
p=nex/'api.sh'; t=p.read_text(encoding='utf-8')
anchor='''if [ "$cmd" = "status" ]; then'''
sched_branch='''if [ "$cmd" = "schedule" ]; then
  req=@BT@cat /var/run/nexus_req 2>/dev/null | tr -cd 'A-Za-z0-9.:_-'@BT@
  op=@BT@echo "$req" | awk -F: '{print $1}'@BT@
  if [ "$op" = "list" ]; then
    sh /var/htdocs/web/nexus/schedctl.sh list 2>&1
    exit 0
  fi
  mac=@BT@echo "$req" | awk -F: '{print $2":"$3":"$4":"$5":"$6":"$7}'@BT@
  if [ "$op" = "add" ]; then
    days=@BT@echo "$req" | awk -F: '{print $8}'@BT@
    start=@BT@echo "$req" | awk -F: '{print $9}'@BT@
    end=@BT@echo "$req" | awk -F: '{print $10}'@BT@
    enabled=@BT@echo "$req" | awk -F: '{print $11}'@BT@
    sh /var/htdocs/web/nexus/schedctl.sh add "$mac" "$days" "$start" "$end" "$enabled" 2>&1
    exit 0
  fi
  if [ "$op" = "remove" ] || [ "$op" = "toggle" ]; then
    id=@BT@echo "$req" | awk -F: '{print $2}'@BT@
    sh /var/htdocs/web/nexus/schedctl.sh "$op" "$id" 2>&1
    exit 0
  fi
  echo "error=invalid_schedule_request"
  exit 0
fi
'''.replace('@BT@',BT)
assert anchor in t and 'cmd" = "schedule"' not in t
t=t.replace(anchor, sched_branch+anchor,1)
anchor2='''if [ "$cmd" = "wifi_restart" ]; then'''
time_branch='''if [ "$cmd" = "time" ]; then
  echo -n "epoch="
  date +%s 2>/dev/null
  echo -n "time="
  date '+%Y-%m-%d %H:%M:%S' 2>/dev/null
  exit 0
fi
if [ "$cmd" = "sync_time" ]; then
  req=@BT@cat /var/run/nexus_req 2>/dev/null | tr -cd '0-9.:-'@BT@
  okt=@BT@awk -v t="$req" 'BEGIN{ if (t ~ /^[0-9][0-9][0-9][0-9]\\.[0-9][0-9]\\.[0-9][0-9]-[0-9][0-9]:[0-9][0-9]:[0-9][0-9]$/) print 1; else print 0 }'@BT@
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
'''.replace('@BT@',BT)
assert anchor2 in t and 'cmd" = "sync_time"' not in t
t=t.replace(anchor2, time_branch+anchor2,1)
p.write_text(t,encoding='utf-8',newline='\n')
print('api.sh', p.stat().st_size)

# blockd.sh full rewrite
p=nex/'blockd.sh'; old=p.read_text(encoding='utf-8')
assert 'schedule' not in old.lower() or True
new_blockd = r'''#!/bin/sh
# DIR-822 C1 NEXUS: timed + scheduled internet block daemon
if [ -z "$NEXUS_BLOCK_DB" ]; then NEXUS_BLOCK_DB=/var/run/nexus_blocks.tsv; fi
if [ -z "$NEXUS_BLOCK_LOCK" ]; then NEXUS_BLOCK_LOCK=/var/run/nexus_block.lock; fi
if [ -z "$NEXUS_BLOCK_CHANGED" ]; then NEXUS_BLOCK_CHANGED=/var/run/nexus_block_changed; fi
if [ -z "$NEXUS_BLOCK_XML" ]; then NEXUS_BLOCK_XML=/device/nexus_blocks; fi
if [ -z "$NEXUS_SCHED_DB" ]; then NEXUS_SCHED_DB=/var/run/nexus_schedules.tsv; fi
if [ -z "$NEXUS_SCHED_ACTIVE" ]; then NEXUS_SCHED_ACTIVE=/var/run/nexus_sched_active.tsv; fi
if [ -z "$NEXUS_SCHED_CHANGED" ]; then NEXUS_SCHED_CHANGED=/var/run/nexus_schedule_changed; fi
if [ -z "$NEXUS_SCHED_XML" ]; then NEXUS_SCHED_XML=/device/nexus_schedules; fi
if [ -z "$NEXUS_BLOCK_CHAIN" ]; then NEXUS_BLOCK_CHAIN=NEXUS_BLOCK; fi
if [ -z "$NEXUS_BLOCK_RULES_TMP" ]; then NEXUS_BLOCK_RULES_TMP=/var/run/nexus_block_rules.txt; fi
if [ -z "$NEXUS_BLOCK_PIDFILE" ]; then NEXUS_BLOCK_PIDFILE=/var/run/nexus_blockd.pid; fi

rm -rf "$NEXUS_BLOCK_LOCK"
mkdir -p /var/run
echo $$ > "$NEXUS_BLOCK_PIDFILE"
if [ ! -f "$NEXUS_BLOCK_DB" ]; then
  raw=@BT@/usr/sbin/xmldbc -g "$NEXUS_BLOCK_XML" 2>/dev/null@BT@
  if [ -n "$raw" ]; then
    echo -n "$raw" | tr ';' '\n' | awk -F '|' 'function validmac(m, a,n,i){ if(length(m)!=17) return 0; n=split(m,a,":"); if(n!=6) return 0; for(i=1;i<=6;i++){ if(a[i] !~ /^[0-9a-f][0-9a-f]$/) return 0 } if(m=="00:00:00:00:00:00") return 0; return 1 } { gsub(/\r/,"",$3); mac=tolower($1); rem=$2+0; ip=$3; if(!validmac(mac) || rem<=0) next; if(ip=="-" || ip !~ /^[0-9.]+$/) ip=""; printf "%s|%d|%s\n", mac, rem, ip }' > "$NEXUS_BLOCK_DB"
  else
    echo -n "" > "$NEXUS_BLOCK_DB"
  fi
fi
if [ ! -f "$NEXUS_SCHED_DB" ]; then
  sraw=@BT@/usr/sbin/xmldbc -g "$NEXUS_SCHED_XML" 2>/dev/null@BT@
  if [ -n "$sraw" ]; then
    echo -n "$sraw" | tr ';' '\n' | awk -F '|' 'function validmac(m, a,n,i){ if(length(m)!=17) return 0; n=split(m,a,":"); if(n!=6) return 0; for(i=1;i<=6;i++){ if(a[i] !~ /^[0-9a-f][0-9a-f]$/) return 0 } if(m=="00:00:00:00:00:00") return 0; return 1 } function validdays(s,i,c,seen){ if(s=="" || s !~ /^[1-7]+$/) return 0; for(i=1;i<=length(s);i++){c=substr(s,i,1); if(seen[c]++) return 0} return 1 } { gsub(/\r/,"",$6); id=$1+0; mac=tolower($2); days=$3; st=$4+0; en=$5+0; on=$6+0; if(id<=0 || !validmac(mac) || !validdays(days) || st<0 || st>1439 || en<0 || en>1439 || st==en) next; if(on!=0 && on!=1) on=1; printf "%d|%s|%s|%d|%d|%d\n", id, mac, days, st, en, on }' > "$NEXUS_SCHED_DB"
  else
    echo -n "" > "$NEXUS_SCHED_DB"
  fi
fi
echo -n "" > "$NEXUS_SCHED_ACTIVE"

last_up=0
last_persist=0
last_sync=0
last_was_active=0
changed_apply=0
sched_last="__init__"
while true; do
  up=@BT@cut -d. -f1 /proc/uptime 2>/dev/null@BT@
  if [ -z "$up" ]; then up=0; fi
  delta=0
  if [ "$last_up" -gt 0 ]; then
    delta=@BT@expr $up - $last_up@BT@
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
    if mkdir "$NEXUS_BLOCK_LOCK" 2>/dev/null; then
      echo $$ > "$NEXUS_BLOCK_LOCK/pid"
      acquired=1
    else
      pid=@BT@cat "$NEXUS_BLOCK_LOCK/pid" 2>/dev/null@BT@
      if [ -n "$pid" ] && [ ! -d "/proc/$pid" ]; then
        rm -rf "$NEXUS_BLOCK_LOCK"
        continue
      fi
      tries=@BT@expr $tries + 1@BT@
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

  if [ "$delta" -gt 0 ] && [ -f "$NEXUS_BLOCK_DB" ] && [ -s "$NEXUS_BLOCK_DB" ]; then
    tmp="$NEXUS_BLOCK_DB.tick"
    awk -F '|' -v d="$delta" 'BEGIN{ex=0} NF {r=$2+0-d; if(r>0){printf "%s|%d|%s\n",$1,r,$3} else {ex=1}} END{if(ex) exit 3}' "$NEXUS_BLOCK_DB" > "$tmp"
    rc=$?
    if [ "$rc" -eq 3 ]; then expired=1; fi
    if [ "$rc" -eq 0 ] || [ "$rc" -eq 3 ]; then
      mv "$tmp" "$NEXUS_BLOCK_DB" 2>/dev/null || echo -n "" > "$NEXUS_BLOCK_DB"
    else
      rm -f "$tmp"
    fi
  fi
  if [ -f "$NEXUS_BLOCK_CHANGED" ]; then
    rm -f "$NEXUS_BLOCK_CHANGED"
    changed=1
  fi
  if [ -f "$NEXUS_SCHED_CHANGED" ]; then
    rm -f "$NEXUS_SCHED_CHANGED"
    sched_changed=1
  fi
  if [ -s "$NEXUS_BLOCK_DB" ]; then active=1; fi

  interval=600
  if [ "$expired" = "0" ] && [ "$active" = "1" ]; then
    maxrem=@BT@awk -F '|' 'BEGIN{m=0} {if($2+0>m) {m=$2+0}} END{print m}' "$NEXUS_BLOCK_DB"@BT@
    if [ "$maxrem" -le 1800 ]; then interval=60; fi
  fi
  persist_now=0
  if [ "$changed" = "1" ]; then persist_now=1; fi
  if [ "$expired" = "1" ]; then persist_now=1; fi
  if [ "$active" = "1" ] && [ "$last_persist" -gt 0 ]; then
    elapsed=@BT@expr $up - $last_persist@BT@
    if [ "$elapsed" -ge "$interval" ]; then persist_now=1; fi
  fi
  ptmp=""
  val=""
  if [ "$persist_now" = "1" ]; then
    ptmp="$NEXUS_BLOCK_DB.persist"
    awk -F '|' 'BEGIN{first=1} { if ($1=="" || $2+0<=0) next; ip=$3; if (ip=="") ip="-"; if (!first) printf ";"; printf "%s|%d|%s", $1, $2+0, ip; first=0 }' "$NEXUS_BLOCK_DB" 2>/dev/null > "$ptmp"
    val=@BT@cat "$ptmp" 2>/dev/null@BT@
    last_persist=$up
  elif [ "$active" = "1" ] && [ "$last_persist" -eq 0 ]; then
    last_persist=$up
  fi
  if [ "$active" = "0" ] && [ "$expired" = "0" ]; then
    last_persist=0
  fi
  rm -rf "$NEXUS_BLOCK_LOCK"

  sched_raw=""
  if [ -f "$NEXUS_SCHED_DB" ] && [ -s "$NEXUS_SCHED_DB" ]; then
    tm=@BT@date '+%u %H %M' 2>/dev/null@BT@
    dow=@BT@echo "$tm" | awk '{print $1}'@BT@
    nowmin=@BT@echo "$tm" | awk '{print $2*60+$3}'@BT@
    sched_raw=@BT@awk -F '|' -v dow="$dow" -v now="$nowmin" '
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
      }' "$NEXUS_SCHED_DB" 2>/dev/null@BT@
  fi
  if [ "$sched_raw" != "$sched_last" ]; then
    echo -n "$sched_raw" > "$NEXUS_SCHED_ACTIVE" 2>/dev/null
    sched_last="$sched_raw"
    sched_dirty=1
  fi
  sched_active=0
  if [ -n "$sched_raw" ]; then sched_active=1; fi
  any_active=0
  if [ "$active" = "1" ] || [ "$sched_active" = "1" ]; then any_active=1; fi

  if [ "$persist_now" = "1" ]; then
    if [ -n "$val" ]; then
      /usr/sbin/xmldbc -s "$NEXUS_BLOCK_XML" "$val" >/dev/null 2>&1
    else
      /usr/sbin/xmldbc -X "$NEXUS_BLOCK_XML" >/dev/null 2>&1
    fi
    rm -f "$ptmp"
    /etc/scripts/dbsave.sh >/dev/null 2>&1
  fi

  if [ "$sched_changed" = "1" ]; then
    sptmp="$NEXUS_SCHED_DB.persist"
    awk -F '|' 'BEGIN{first=1} NF>=6 { if ($1=="" || $2=="") next; if (!first) printf ";"; printf "%s|%s|%s|%d|%d|%s", $1, $2, $3, $4+0, $5+0, $6; first=0 }' "$NEXUS_SCHED_DB" 2>/dev/null > "$sptmp"
    sval=@BT@cat "$sptmp" 2>/dev/null@BT@
    if [ -n "$sval" ]; then
      /usr/sbin/xmldbc -s "$NEXUS_SCHED_XML" "$sval" >/dev/null 2>&1
    else
      /usr/sbin/xmldbc -X "$NEXUS_SCHED_XML" >/dev/null 2>&1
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
      elapsed=@BT@expr $up - $last_sync@BT@
      if [ "$elapsed" -ge 3 ]; then do_sync=1; fi
    fi
  elif [ "$last_was_active" = "1" ] || [ "$last_sync" -eq 0 ]; then
    do_sync=1
  fi

  if [ "$do_sync" = "1" ]; then
    chain="$NEXUS_BLOCK_CHAIN"
    list="$NEXUS_BLOCK_RULES_TMP"
    echo -n "" > "$list"
    if [ -f "$NEXUS_BLOCK_DB" ]; then
      awk -F '|' '$2+0>0 && $1!="" {print $1}' "$NEXUS_BLOCK_DB" > "$list"
    fi
    if [ -f "$NEXUS_SCHED_ACTIVE" ]; then
      awk -F '|' 'NF>=2 && $2!="" {print $2}' "$NEXUS_SCHED_ACTIVE" >> "$list"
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
      want=@BT@awk 'END{print NR}' "$list"@BT@
      actual=@BT@/usr/sbin/iptables -S "$chain" 2>/dev/null | grep -c '^-A '@BT@
      need=0
      if [ "$actual" != "$want" ]; then need=1; fi
      if [ "$need" = "0" ]; then
        rules=@BT@/usr/sbin/iptables -S "$chain" 2>/dev/null@BT@
        for mac in @BT@cat "$list"@BT@; do
          found=@BT@echo "$rules" | grep -ci "mac-source $mac"@BT@
          if [ "$found" = "0" ]; then need=1; fi
        done
      fi
      if [ "$need" = "1" ]; then
        /usr/sbin/iptables -F "$chain" >/dev/null 2>&1
        for mac in @BT@cat "$list"@BT@; do
          /usr/sbin/iptables -A "$chain" -m mac --mac-source "$mac" -j DROP >/dev/null 2>&1
        done
      fi
      first=@BT@/usr/sbin/iptables -S FORWARD 2>/dev/null | awk 'NR==2{$1=$1; print}'@BT@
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
'''.replace('@BT@',BT)
p.write_text(new_blockd,encoding='utf-8',newline='\n')
print('blockd', p.stat().st_size)

# verify LF only
for f in ['schedctl.sh','api.php','api.sh','blockd.sh']:
    data=(nex/f).read_bytes()
    assert b'\r' not in data, f
print('LF ok')
