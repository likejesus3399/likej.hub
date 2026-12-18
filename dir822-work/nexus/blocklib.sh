#!/bin/sh
# DIR-822 C1 LIKEJ: timed internet block shared library

LIKEJ_BLOCK_DB=${LIKEJ_BLOCK_DB:-/var/run/likej_blocks.tsv}
LIKEJ_BLOCK_LOCK=${LIKEJ_BLOCK_LOCK:-/var/run/likej_block.lock}
LIKEJ_BLOCK_CHANGED=${LIKEJ_BLOCK_CHANGED:-/var/run/likej_block_changed}
LIKEJ_BLOCK_XML=${LIKEJ_BLOCK_XML:-/device/likej_blocks}
LIKEJ_BLOCK_CHAIN=${LIKEJ_BLOCK_CHAIN:-LIKEJ_BLOCK}
LIKEJ_BLOCK_RULES_TMP=${LIKEJ_BLOCK_RULES_TMP:-/var/run/likej_block_rules.txt}

likej_valid_mac() {
  case "$1" in
    [0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]:[0-9a-f][0-9a-f]) return 0 ;;
    *) return 1 ;;
  esac
}

likej_lock() {
  _tries=0
  while ! mkdir "$LIKEJ_BLOCK_LOCK" 2>/dev/null; do
    _pid=$(cat "$LIKEJ_BLOCK_LOCK/pid" 2>/dev/null)
    if [ -n "$_pid" ]; then
      if [ ! -d "/proc/$_pid" ]; then
        rm -rf "$LIKEJ_BLOCK_LOCK"
        continue
      fi
    else
      _tries=$((_tries + 1))
      if [ "$_tries" -ge 3 ]; then
        rm -rf "$LIKEJ_BLOCK_LOCK"
        continue
      fi
      sleep 1
      continue
    fi
    _tries=$((_tries + 1))
    if [ "$_tries" -ge 6 ]; then
      return 1
    fi
    sleep 1
  done
  echo $$ > "$LIKEJ_BLOCK_LOCK/pid"
  return 0
}

likej_unlock() {
  rm -rf "$LIKEJ_BLOCK_LOCK"
}

likej_load_db_unlocked() {
  _tmp="${LIKEJ_BLOCK_DB}.load"
  : > "$_tmp"
  _raw=$(/usr/sbin/xmldbc -g "$LIKEJ_BLOCK_XML" 2>/dev/null)
  if [ -n "$_raw" ]; then
    printf '%s\n' "$_raw" | tr ';' '\n' | while IFS='|' read -r _mac _rem _ip; do
      _mac=$(printf '%s' "$_mac" | tr 'A-F' 'a-f')
      likej_valid_mac "$_mac" || continue
      [ "$_mac" = "00:00:00:00:00:00" ] && continue
      case "$_rem" in ''|*[!0-9]*) continue ;; esac
      [ "$_rem" -gt 0 ] 2>/dev/null || continue
      [ "$_ip" = "-" ] && _ip=""
      case "$_ip" in *[!0-9.]*) _ip="" ;; esac
      printf '%s\t%s\t%s\n' "$_mac" "$_rem" "$_ip" >> "$_tmp"
    done
  fi
  mv "$_tmp" "$LIKEJ_BLOCK_DB" 2>/dev/null || : > "$LIKEJ_BLOCK_DB"
}

likej_persist_db() {
  _tmp="${LIKEJ_BLOCK_DB}.persist"
  awk -F '\t' 'BEGIN{first=1} { if ($1=="" || $2+0<=0) next; ip=$3; if (ip=="") ip="-"; if (!first) printf ";"; printf "%s|%d|%s", $1, $2+0, ip; first=0 }' "$LIKEJ_BLOCK_DB" 2>/dev/null > "$_tmp"
  _val=$(cat "$_tmp" 2>/dev/null)
  if [ -n "$_val" ]; then
    /usr/sbin/xmldbc -s "$LIKEJ_BLOCK_XML" "$_val" >/dev/null 2>&1
  else
    /usr/sbin/xmldbc -X "$LIKEJ_BLOCK_XML" >/dev/null 2>&1
  fi
  rm -f "$_tmp"
  /etc/scripts/dbsave.sh >/dev/null 2>&1
}

likej_list() {
  if [ ! -f "$LIKEJ_BLOCK_DB" ]; then
    if likej_lock; then
      [ ! -f "$LIKEJ_BLOCK_DB" ] && likej_load_db_unlocked
      likej_unlock
    fi
  fi
  if [ -f "$LIKEJ_BLOCK_DB" ]; then
    awk -F '\t' '$2+0>0 {printf "block=%s|%d|%s\n",$1,$2,$3}' "$LIKEJ_BLOCK_DB"
  fi
  echo "DONE"
}

likej_add() {
  _mac=$(printf '%s' "$1" | tr 'A-F' 'a-f')
  _sec=$2
  _ip=$3
  likej_valid_mac "$_mac" || { echo "error=invalid_mac"; return 0; }
  [ "$_mac" = "00:00:00:00:00:00" ] && { echo "error=invalid_mac"; return 0; }
  case "$_sec" in ''|*[!0-9]*) echo "error=invalid_minutes"; return 0 ;; esac
  if [ "$_sec" -le 0 ] || [ "$_sec" -gt 604800 ]; then
    echo "error=invalid_minutes"
    return 0
  fi
  [ "$_ip" = "-" ] && _ip=""
  case "$_ip" in *[!0-9.]*) _ip="" ;; esac
  likej_lock || { echo "error=busy"; return 0; }
  if [ ! -f "$LIKEJ_BLOCK_DB" ]; then likej_load_db_unlocked; fi
  _tmp="${LIKEJ_BLOCK_DB}.new"
  awk -F '\t' -v m="$_mac" -v s="$_sec" -v ip="$_ip" 'BEGIN{done=0} $1==m {print m "\t" s "\t" ip; done=1; next} NF {print} END{if(!done) print m "\t" s "\t" ip}' "$LIKEJ_BLOCK_DB" > "$_tmp" 2>/dev/null
  if [ -s "$_tmp" ]; then mv "$_tmp" "$LIKEJ_BLOCK_DB"; else rm -f "$_tmp"; fi
  likej_persist_db
  touch "$LIKEJ_BLOCK_CHANGED"
  likej_unlock
  echo "ok=1"
  return 0
}

likej_remove() {
  _mac=$(printf '%s' "$1" | tr 'A-F' 'a-f')
  likej_valid_mac "$_mac" || { echo "error=invalid_mac"; return 0; }
  likej_lock || { echo "error=busy"; return 0; }
  if [ ! -f "$LIKEJ_BLOCK_DB" ]; then likej_load_db_unlocked; fi
  _tmp="${LIKEJ_BLOCK_DB}.new"
  awk -F '\t' -v m="$_mac" '$1!=m {print}' "$LIKEJ_BLOCK_DB" > "$_tmp" 2>/dev/null
  mv "$_tmp" "$LIKEJ_BLOCK_DB" 2>/dev/null || : > "$LIKEJ_BLOCK_DB"
  likej_persist_db
  touch "$LIKEJ_BLOCK_CHANGED"
  likej_unlock
  echo "ok=1"
  return 0
}

likej_sync_rules() {
  _chain="$LIKEJ_BLOCK_CHAIN"
  _list="$LIKEJ_BLOCK_RULES_TMP"
  : > "$_list"
  if [ -f "$LIKEJ_BLOCK_DB" ]; then
    awk -F '\t' '$2+0>0 && $1!="" {print $1}' "$LIKEJ_BLOCK_DB" > "$_list"
  fi
  if [ ! -s "$_list" ]; then
    while /usr/sbin/iptables -D FORWARD -j "$_chain" >/dev/null 2>&1; do :; done
    /usr/sbin/iptables -F "$_chain" >/dev/null 2>&1
    /usr/sbin/iptables -X "$_chain" >/dev/null 2>&1
    rm -f "$_list"
    return 0
  fi
  if ! /usr/sbin/iptables -S "$_chain" >/dev/null 2>&1; then
    /usr/sbin/iptables -N "$_chain" >/dev/null 2>&1
  fi
  _want=$(awk 'END{print NR}' "$_list")
  _actual=$(/usr/sbin/iptables -S "$_chain" 2>/dev/null | grep -c '^-A ')
  _need=0
  [ "$_actual" = "$_want" ] || _need=1
  if [ "$_need" = 0 ]; then
    _rules=$(/usr/sbin/iptables -S "$_chain" 2>/dev/null)
    while IFS= read -r _mac; do
      case "$_rules" in
        *"--mac-source $_mac"*) ;;
        *) _need=1; break ;;
      esac
    done < "$_list"
  fi
  if [ "$_need" = 1 ]; then
    /usr/sbin/iptables -F "$_chain" >/dev/null 2>&1
    while IFS= read -r _mac; do
      [ -n "$_mac" ] && /usr/sbin/iptables -A "$_chain" -m mac --mac-source "$_mac" -j DROP >/dev/null 2>&1
    done < "$_list"
  fi
  _first=$(/usr/sbin/iptables -S FORWARD 2>/dev/null | awk 'NR==2{$1=$1; print}')
  if [ "$_first" != "-A FORWARD -j $_chain" ]; then
    while /usr/sbin/iptables -D FORWARD -j "$_chain" >/dev/null 2>&1; do :; done
    /usr/sbin/iptables -I FORWARD 1 -j "$_chain" >/dev/null 2>&1
  fi
  rm -f "$_list"
  return 0
}
