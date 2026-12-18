import pathlib, shutil
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nex=base/'nexus'; BT=chr(96)
p=nex/'blockctl.sh'
t=p.read_text(encoding='utf-8')
old='''      if [ -z "$pid" ]; then
        tries=@BT@expr $tries + 1@BT@
        if [ "$tries" -ge 2 ]; then
          rm -rf "$NEXUS_BLOCK_LOCK"
          tries=0
          continue
        fi
      fi
      tries=@BT@expr $tries + 1@BT@
      if [ "$tries" -ge 6 ]; then
        echo "error=busy"
        exit 0
      fi
      sleep 1'''.replace('@BT@',BT)
new='''      tries=@BT@expr $tries + 1@BT@
      if [ "$tries" -ge 15 ]; then
        echo "error=busy"
        exit 0
      fi
      sleep 1'''.replace('@BT@',BT)
assert old in t, 'blockctl lock old not found'
t=t.replace(old,new,1)
p.write_text(t,encoding='utf-8',newline='\n')
print('blockctl patched', p.stat().st_size)
p=nex/'blockd.sh'
t=p.read_text(encoding='utf-8')
old_lock='''      if [ -z "$pid" ]; then
        tries=@BT@expr $tries + 1@BT@
        if [ "$tries" -ge 2 ]; then
          rm -rf "$NEXUS_BLOCK_LOCK"
          tries=0
          continue
        fi
      fi
      tries=@BT@expr $tries + 1@BT@
      if [ "$tries" -ge 5 ]; then
        break
      fi
      sleep 1'''.replace('@BT@',BT)
new_lock='''      tries=@BT@expr $tries + 1@BT@
      if [ "$tries" -ge 5 ]; then
        break
      fi
      sleep 1'''.replace('@BT@',BT)
assert old_lock in t, 'blockd lock old not found'
t=t.replace(old_lock,new_lock,1)
old_persist='''  if [ "$persist_now" = "1" ]; then
    ptmp="$NEXUS_BLOCK_DB.persist"
    awk -F '|' 'BEGIN{first=1} { if ($1=="" || $2+0<=0) next; ip=$3; if (ip=="") ip="-"; if (!first) printf ";"; printf "%s|%d|%s", $1, $2+0, ip; first=0 }' "$NEXUS_BLOCK_DB" 2>/dev/null > "$ptmp"
    val=@BT@cat "$ptmp" 2>/dev/null@BT@
    if [ -n "$val" ]; then
      /usr/sbin/xmldbc -s "$NEXUS_BLOCK_XML" "$val" >/dev/null 2>&1
    else
      /usr/sbin/xmldbc -X "$NEXUS_BLOCK_XML" >/dev/null 2>&1
    fi
    rm -f "$ptmp"
    /etc/scripts/dbsave.sh >/dev/null 2>&1
    last_persist=$up
  elif [ "$active" = "1" ] && [ "$last_persist" -eq 0 ]; then
    last_persist=$up
  fi
  if [ "$active" = "0" ] && [ "$expired" = "0" ]; then
    last_persist=0
  fi
  rm -rf "$NEXUS_BLOCK_LOCK"
'''.replace('@BT@',BT)
new_persist='''  ptmp=""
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

  if [ "$persist_now" = "1" ]; then
    if [ -n "$val" ]; then
      /usr/sbin/xmldbc -s "$NEXUS_BLOCK_XML" "$val" >/dev/null 2>&1
    else
      /usr/sbin/xmldbc -X "$NEXUS_BLOCK_XML" >/dev/null 2>&1
    fi
    rm -f "$ptmp"
    /etc/scripts/dbsave.sh >/dev/null 2>&1
  fi
'''.replace('@BT@',BT)
assert old_persist in t, 'persist block not found'
t=t.replace(old_persist,new_persist,1)
p.write_text(t,encoding='utf-8',newline='\n')
print('blockd patched', p.stat().st_size)
dst=base/'extracted'/'rootfs'/'htdocs'/'web'/'nexus'
for f in ['blockctl.sh','blockd.sh']:
    shutil.copyfile(nex/f, dst/f)
print('rootfs synced')
