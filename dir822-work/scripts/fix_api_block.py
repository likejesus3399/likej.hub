import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\api.sh')
t=p.read_text(encoding='utf-8')
bt=chr(96)
t=t.replace('\\'+bt, bt)
start=t.index('if [ "$cmd" = "block" ]; then')
end=t.index('if [ "$cmd" = "status" ]; then', start)
new='''if [ "$cmd" = "block" ]; then
  req=`cat /var/run/nexus_req 2>/dev/null | tr -cd 'A-Za-z0-9.:_-'`
  op=`echo "$req" | awk -F: '{print $1}'`
  mac=`echo "$req" | awk -F: '{print $2":"$3":"$4":"$5":"$6":"$7}'`
  sec=`echo "$req" | awk -F: '{print $8}'`
  ip=`echo "$req" | awk -F: '{print $9}'`
  if [ "$op" = "list" ]; then
    sh /var/htdocs/web/nexus/blockctl.sh list 2>&1
    exit 0
  fi
  if [ "$op" = "add" ]; then
    if [ -z "$ip" ]; then ip="-"; fi
    sh /var/htdocs/web/nexus/blockctl.sh add "$mac" "$sec" "$ip" 2>&1
    exit 0
  fi
  if [ "$op" = "remove" ]; then
    sh /var/htdocs/web/nexus/blockctl.sh remove "$mac" 2>&1
    exit 0
  fi
  echo "error=invalid_block_request"
  exit 0
fi
'''.replace('`', chr(96))
t=t[:start]+new+t[end:]
p.write_text(t,encoding='utf-8',newline='\n')
print('fixed api.sh')
print(t[t.index('if [ "$cmd" = "block"'):t.index('if [ "$cmd" = "status"')])
