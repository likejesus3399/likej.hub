#!/bin/sh
# DIR-822 C1 LIKEJ: timed internet block control (API backend)
if [ -z "$LIKEJ_BLOCK_DB" ]; then LIKEJ_BLOCK_DB=/var/run/likej_blocks.tsv; fi
if [ -z "$LIKEJ_BLOCK_LOCK" ]; then LIKEJ_BLOCK_LOCK=/var/run/likej_block.lock; fi
if [ -z "$LIKEJ_BLOCK_CHANGED" ]; then LIKEJ_BLOCK_CHANGED=/var/run/likej_block_changed; fi
if [ -z "$LIKEJ_BLOCK_XML" ]; then LIKEJ_BLOCK_XML=/device/likej_blocks; fi

cmd="$1"

if [ "$cmd" = "list" ]; then
  if [ -f "$LIKEJ_BLOCK_DB" ]; then
    awk -F '|' '$2+0>0 {printf "block=%s|%d|%s\n",$1,$2,$3}' "$LIKEJ_BLOCK_DB"
  fi
  echo "DONE"
  exit 0
fi

if [ "$cmd" = "add" ] || [ "$cmd" = "remove" ]; then
  mac=`echo "$2" | tr 'A-F' 'a-f'`
  okmac=`awk -v m="$mac" 'BEGIN{ if (m ~ /^[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]$/ && m != "00:00:00:00:00:00") print 1; else print 0 }'`
  if [ "$okmac" != "1" ]; then
    echo "error=invalid_mac"
    exit 0
  fi
  sec="$3"
  ip="$4"
  if [ "$cmd" = "add" ]; then
    oksec=`awk -v s="$sec" 'BEGIN{ if (s ~ /^[0-9]+$/ && s+0 > 0 && s+0 <= 604800) print 1; else print 0 }'`
    if [ "$oksec" != "1" ]; then
      echo "error=invalid_minutes"
      exit 0
    fi
    if [ "$ip" = "-" ]; then ip=""; fi
    okip=`awk -v ip="$ip" 'BEGIN{ if (ip == "" || ip ~ /^[0-9.]+$/) print 1; else print 0 }'`
    if [ "$okip" != "1" ]; then ip=""; fi
  fi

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
      if [ "$tries" -ge 15 ]; then
        echo "error=busy"
        exit 0
      fi
      sleep 1
    fi
  done

  if [ ! -f "$LIKEJ_BLOCK_DB" ]; then echo -n "" > "$LIKEJ_BLOCK_DB"; fi
  tmp="$LIKEJ_BLOCK_DB.new"
  if [ "$cmd" = "add" ]; then
    awk -F '|' -v m="$mac" -v s="$sec" -v ip="$ip" 'BEGIN{done=0} $1==m {print m "|" s "|" ip; done=1; next} NF {print} END{if(!done) print m "|" s "|" ip}' "$LIKEJ_BLOCK_DB" > "$tmp" 2>/dev/null
  else
    awk -F '|' -v m="$mac" '$1!=m {print}' "$LIKEJ_BLOCK_DB" > "$tmp" 2>/dev/null
  fi
  if [ -s "$tmp" ]; then
    mv "$tmp" "$LIKEJ_BLOCK_DB"
  else
    rm -f "$tmp"
    echo -n "" > "$LIKEJ_BLOCK_DB"
  fi

  touch "$LIKEJ_BLOCK_CHANGED"
  rm -rf "$LIKEJ_BLOCK_LOCK"
  echo "ok=1"
  exit 0
fi

echo "error=unknown_block_cmd"
