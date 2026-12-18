import pathlib
root = pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus-dev')
(root/'probes').mkdir(parents=True, exist_ok=True)
hdr = 'HTTP/1.1 200 OK\nContent-Type: text/plain\n\n'
(root/'probes'/'p30.php').write_text(hdr + '<? echo "A"; if ($AUTHORIZED_GROUP < 0) { echo "DENY"; } else { echo "ALLOW"; } echo "B"; ?>', encoding='utf-8')
(root/'probes'/'p31.php').write_text(hdr + '<? setattr("/runtime/nexus_t", "get", "/bin/sh /var/htdocs/web/nexus-dev/probes/t.sh"); $out = get("", "/runtime/nexus_t"); del("/runtime/nexus_t"); echo $out; ?>', encoding='utf-8')
(root/'probes'/'t.sh').write_text('#!/bin/sh\nU=$(cut -d" " -f1 /proc/uptime)\nM=$(free | awk '/Mem:/{print $3}')\necho "{\"uptime\":\"$U\",\"mem\":\"$M\",\"ok\":true}"\n', encoding='utf-8')
(root/'probes'/'p32.php').write_text(hdr + '<? $x = $_GET["x"]; if ($x == "yes") { echo "YES"; } else { echo "NO:"; echo $x; } ?>', encoding='utf-8')
(root/'probes'/'p33.php').write_text(hdr + '<? echo "LEN="; echo strlen($_GET["x"]); echo "|"; echo substr($_GET["x"], 0, 3); echo "|"; echo $_SERVER["REQUEST_METHOD"]; ?>', encoding='utf-8')
print('written')
