HTTP/1.1 200 OK
Content-Type: text/plain; charset=utf-8
Cache-Control: no-store

<?
$action = $_GET["action"];
if ($AUTHORIZED_GROUP < 0) {
  echo "error=unauthorized";
} else {
  if ($action == "status") {
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh status 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "traffic") {
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh traffic 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "block") {
    fwrite("w", "/var/run/likej_req", $_GET["target"]);
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh block 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "schedule") {
    fwrite("w", "/var/run/likej_req", $_GET["target"]);
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh schedule 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "qos") {
    fwrite("w", "/var/run/likej_req", $_GET["target"]);
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh qos 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "time") {
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh time 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "sync_time") {
    fwrite("w", "/var/run/likej_req", $_GET["target"]);
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh sync_time 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "diagnostics") {
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh diagnostics 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "ping") {
    fwrite("w", "/var/run/likej_req", $_GET["target"]);
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh ping 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "dns") {
    fwrite("w", "/var/run/likej_req", $_GET["target"]);
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh dns 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "wifi_restart") {
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh wifi_restart 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "dns_restart") {
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh dns_restart 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "reboot") {
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh reboot 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "mode") {
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh mode 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "mode_result") {
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh mode_result 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
  if ($action == "mode_set") {
    fwrite("w", "/var/run/likej_req", $_GET["target"]);
    setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh mode_set 2>&1");
    $out = get("", "/runtime/likej_api");
    del("/runtime/likej_api");
    echo $out;
  }
}
?>