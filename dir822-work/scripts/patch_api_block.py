import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
# app.js submitter fix
p=b/'app.js'
t=p.read_text(encoding='utf-8')
old="""    if (kind === 'block-client') {
      var bi = Number(form.getAttribute('data-index'));
      var dur = String(fd.get('duration') || '');
      var sec = 0;
"""
new="""    if (kind === 'block-client') {
      var bi = Number(form.getAttribute('data-index'));
      var dur = ev.submitter ? String(ev.submitter.getAttribute('value') || '') : String(fd.get('duration') || '');
      if (document.activeElement && document.activeElement.name === 'customMinutes' && dur !== 'custom') dur = 'custom';
      var sec = 0;
"""
assert old in t
t=t.replace(old,new,1)
p.write_text(t,encoding='utf-8',newline='\n')
print('app submitter fixed')
# api.sh
p=b/'api.sh'
t=p.read_text(encoding='utf-8')
branch = """if [ "$cmd" = "block" ]; then
  req=\`cat /var/run/nexus_req 2>/dev/null | tr -cd 'A-Za-z0-9.:_-'\`
  op=\`echo "$req" | awk -F: '{print $1}'\`
  mac=\`echo "$req" | awk -F: '{print $2":"$3":"$4":"$5":"$6":"$7}'\`
  sec=\`echo "$req" | awk -F: '{print $8}'\`
  ip=\`echo "$req" | awk -F: '{print $9}'\`
  if [ "$op" = "list" ]; then
    sh /var/htdocs/web/nexus/blockctl.sh list 2>&1
  elif [ "$op" = "add" ]; then
    if [ -z "$ip" ]; then ip="-"; fi
    sh /var/htdocs/web/nexus/blockctl.sh add "$mac" "$sec" "$ip" 2>&1
  elif [ "$op" = "remove" ]; then
    sh /var/htdocs/web/nexus/blockctl.sh remove "$mac" 2>&1
  else
    echo "error=invalid_block_request"
  fi
  exit 0
fi
"""
anchor="""if [ "$cmd" = "status" ]; then
"""
assert anchor in t
t=t.replace(anchor, branch+anchor,1)
p.write_text(t,encoding='utf-8',newline='\n')
print('api.sh patched')
# api.php
p=b/'api.php'
t=p.read_text(encoding='utf-8')
anchor="""  if ($action == "diagnostics") {
"""
branch="""  if ($action == "block") {
    fwrite("w", "/var/run/nexus_req", $_GET["target"]);
    setattr("/runtime/nexus_api", "get", "sh /var/htdocs/web/nexus/api.sh block 2>&1");
    $out = get("", "/runtime/nexus_api");
    del("/runtime/nexus_api");
    echo $out;
  }
"""
assert anchor in t
t=t.replace(anchor, branch+anchor,1)
p.write_text(t,encoding='utf-8',newline='\n')
print('api.php patched')
