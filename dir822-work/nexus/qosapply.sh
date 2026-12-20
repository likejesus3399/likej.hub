#!/bin/sh
# DIR-822 C1 LIKEJ: per-device traffic limits & priority via tc HTB + iptables CLASSIFY
# Download: HTB on each LAN bridge port (wifi/wired default priority) + per-device classes
# Upload:   HTB on WAN default-route interface + per-device classes
if [ -z "$LIKEJ_QOS_DB" ]; then LIKEJ_QOS_DB=/var/run/likej_qos.tsv; fi
if [ -z "$LIKEJ_QOS_MAP" ]; then LIKEJ_QOS_MAP=/var/run/likej_qos.map; fi
if [ -z "$LIKEJ_QOS_SIG" ]; then LIKEJ_QOS_SIG=/var/run/likej_qos.sig; fi
if [ -z "$LIKEJ_QOS_STATE" ]; then LIKEJ_QOS_STATE=/var/run/likej_qos.state; fi
if [ -z "$LIKEJ_QOS_APPLY_LOCK" ]; then LIKEJ_QOS_APPLY_LOCK=/var/run/likej_qos_apply.lock; fi
if [ -z "$LIKEJ_QOS_CHANGED" ]; then LIKEJ_QOS_CHANGED=/var/run/likej_qos_changed; fi
TC=/usr/sbin/tc
IPT=/usr/sbin/iptables
force="$1"

if [ ! -f "$LIKEJ_QOS_DB" ]; then
  sh /var/htdocs/web/likej/qosctl.sh init >/dev/null 2>&1
fi

tries=0
acquired=0
while [ "$acquired" = "0" ]; do
  if mkdir "$LIKEJ_QOS_APPLY_LOCK" 2>/dev/null; then
    echo $$ > "$LIKEJ_QOS_APPLY_LOCK/pid"
    acquired=1
  else
    pid=`cat "$LIKEJ_QOS_APPLY_LOCK/pid" 2>/dev/null`
    if [ -n "$pid" ] && [ ! -d "/proc/$pid" ]; then
      rm -rf "$LIKEJ_QOS_APPLY_LOCK"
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

enabled=`awk -F '|' '$1=="settings"{print $2+0; exit}' "$LIKEJ_QOS_DB" 2>/dev/null`
upk=`awk -F '|' '$1=="settings"{print $3+0; exit}' "$LIKEJ_QOS_DB" 2>/dev/null`
downk=`awk -F '|' '$1=="settings"{print $4+0; exit}' "$LIKEJ_QOS_DB" 2>/dev/null`
wifi=`awk -F '|' '$1=="settings"{print $5+0; exit}' "$LIKEJ_QOS_DB" 2>/dev/null`
lan=`awk -F '|' '$1=="settings"{print $6+0; exit}' "$LIKEJ_QOS_DB" 2>/dev/null`
if [ -z "$enabled" ]; then enabled=0; fi
if [ -z "$upk" ]; then upk=0; fi
if [ -z "$downk" ]; then downk=0; fi
if [ -z "$wifi" ]; then wifi=1; fi
if [ -z "$lan" ]; then lan=2; fi

layout=`cat /var/run/likej_qos_layout 2>/dev/null`
if [ -z "$layout" ] && [ -f /var/run/likej_mode_status ]; then
  layout=`awk -F= '$1=="runtime_layout" || $1=="mode" { print $2; exit }' /var/run/likej_mode_status 2>/dev/null`
fi
if [ "$layout" = "bridge" ]; then
  bridge_blocked=1
else
  layout="router"
  bridge_blocked=0
fi

wandev=`awk '$2=="00000000" {print $1; exit}' /proc/net/route 2>/dev/null`
if [ -n "$wandev" ] && [ ! -d "/sys/class/net/$wandev" ]; then wandev=""; fi
if [ "$wandev" = "br0" ] || [ "$wandev" = "br1" ] || [ "$wandev" = "wlan0" ] || [ "$wandev" = "wlan1" ] || [ "$wandev" = "lo" ] || [ "$wandev" = "eth0" ] || [ "$wandev" = "peth0" ]; then
  wandev=""
fi

oldwan=`awk -F '=' '$1=="wan_dev"{print $2; exit}' "$LIKEJ_QOS_STATE" 2>/dev/null`

awk -F '|' '
function validmac(m, a,n,i){ if(length(m)!=17) return 0; n=split(m,a,":"); if(n!=6) return 0; for(i=1;i<=6;i++){ if(a[i] !~ /^[0-9a-f][0-9a-f]$/) return 0 } if(m=="00:00:00:00:00:00") return 0; return 1 }
FNR==NR {
  line=$0;
  gsub(/[ \t]+/, " ", line);
  na=split(line, a, " ");
  if (na>=4 && a[1] ~ /^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$/ && a[3] != "0x0" && a[4] != "" && a[4] != "00:00:00:00:00:00") {
    m=tolower(a[4]);
    ip[m]=a[1];
  }
  next;
}
$1=="device" {
  m=tolower($2);
  if (!validmac(m)) next;
  nd++;
  dmac[nd]=m;
  dd[nd]=$4+0;
  du[nd]=$5+0;
  dp[nd]=$6+0;
}
END {
  for (i=1; i<=nd; i++) {
    aip=ip[dmac[i]];
    if (aip=="") aip="-";
    cid=100+i*10;
    printf "%d|%d|%s|%s|%d|%d|%d\n", i, cid, dmac[i], aip, dd[i], du[i], dp[i];
  }
}
' /proc/net/arp "$LIKEJ_QOS_DB" > "$LIKEJ_QOS_MAP" 2>/dev/null

sig="$LIKEJ_QOS_SIG.new"
echo "enabled=$enabled" > "$sig"
echo "upk=$upk" >> "$sig"
echo "downk=$downk" >> "$sig"
echo "wifi=$wifi" >> "$sig"
echo "lan=$lan" >> "$sig"
echo "layout=$layout" >> "$sig"
echo "wandev=$wandev" >> "$sig"
cat "$LIKEJ_QOS_MAP" >> "$sig"

oldsig=`cat "$LIKEJ_QOS_SIG" 2>/dev/null`
newsig=`cat "$sig" 2>/dev/null`
if [ "$force" != "force" ] && [ "$oldsig" = "$newsig" ] && [ -f "$LIKEJ_QOS_STATE" ]; then
  rm -f "$sig"
  rm -f "$LIKEJ_QOS_CHANGED"
  rm -rf "$LIKEJ_QOS_APPLY_LOCK"
  echo "ok=1"
  exit 0
fi
mv "$sig" "$LIKEJ_QOS_SIG" 2>/dev/null

# Clear jumps/chains owned by LikeJ QoS (OUTPUT/PREROUTING are legacy cleanup)
while $IPT -t mangle -D OUTPUT -j LIKEJ_QOS_DL >/dev/null 2>&1; do true; done
while $IPT -t mangle -D PREROUTING -j LIKEJ_QOS_DL >/dev/null 2>&1; do true; done
while $IPT -t mangle -D OUTPUT -j LIKEJ_QOS_UL >/dev/null 2>&1; do true; done
while $IPT -t mangle -D PREROUTING -j LIKEJ_QOS_UL >/dev/null 2>&1; do true; done
while $IPT -t mangle -D POSTROUTING -j LIKEJ_QOS_DL >/dev/null 2>&1; do true; done
while $IPT -t mangle -D POSTROUTING -j LIKEJ_QOS_UL >/dev/null 2>&1; do true; done
$IPT -t mangle -F LIKEJ_QOS_DL >/dev/null 2>&1
$IPT -t mangle -X LIKEJ_QOS_DL >/dev/null 2>&1
$IPT -t mangle -F LIKEJ_QOS_UL >/dev/null 2>&1
$IPT -t mangle -X LIKEJ_QOS_UL >/dev/null 2>&1
$IPT -t mangle -F LIKEJ_QOS >/dev/null 2>&1
$IPT -t mangle -X LIKEJ_QOS >/dev/null 2>&1

active_req=1
if [ "$enabled" != "1" ]; then active_req=0; fi
if [ "$downk" -le 0 ] && [ "$upk" -le 0 ]; then active_req=0; fi
if [ "$bridge_blocked" = "1" ]; then active_req=0; fi

lan_devs=""
for dev in eth0 peth0 wlan0 wlan1; do
  if [ -d "/sys/class/net/$dev" ]; then
    if [ -z "$lan_devs" ]; then lan_devs="$dev"; else lan_devs="$lan_devs $dev"; fi
  fi
done

if [ -n "$oldwan" ] && [ "$oldwan" != "-" ] && [ "$oldwan" != "$wandev" ]; then
  $TC qdisc del dev "$oldwan" root >/dev/null 2>&1
fi

if [ "$active_req" = "0" ]; then
  for dev in eth0 peth0 wlan0 wlan1; do
    if [ -d "/sys/class/net/$dev" ]; then
      $TC qdisc del dev "$dev" root >/dev/null 2>&1
    fi
  done
  if [ -n "$wandev" ]; then
    $TC qdisc del dev "$wandev" root >/dev/null 2>&1
  fi
  if [ -f /proc/alpha_fast_route ]; then echo 1 > /proc/alpha_fast_route; fi
  echo "active=0" > "$LIKEJ_QOS_STATE"
  echo "wan_dev=-" >> "$LIKEJ_QOS_STATE"
  echo "lan_devs=-" >> "$LIKEJ_QOS_STATE"
  echo "bridge=$bridge_blocked" >> "$LIKEJ_QOS_STATE"
  rm -rf "$LIKEJ_QOS_APPLY_LOCK"
  echo "ok=1"
  exit 0
fi

# Alpha fast route bypasses netfilter (marks/CLASSIFY); disable it while QoS is active.
if [ -f /proc/alpha_fast_route ]; then echo 0 > /proc/alpha_fast_route; fi

if [ "$downk" -gt 0 ]; then
  half=`expr $downk / 2`
  if [ "$half" -lt 1 ]; then half=1; fi
  for dev in $lan_devs; do
    defprio="$lan"
    if [ "$dev" = "wlan0" ] || [ "$dev" = "wlan1" ]; then defprio="$wifi"; fi
    $TC qdisc del dev "$dev" root >/dev/null 2>&1
    $TC qdisc add dev "$dev" root handle 1: htb default 30 r2q 10 >/dev/null 2>&1
    $TC class add dev "$dev" parent 1: classid 1:1 htb rate ${downk}kbit ceil ${downk}kbit burst 32k cburst 32k >/dev/null 2>&1
    $TC class add dev "$dev" parent 1:1 classid 1:30 htb rate ${half}kbit ceil ${downk}kbit prio $defprio burst 32k cburst 32k >/dev/null 2>&1
    $TC qdisc add dev "$dev" parent 1:30 handle 30: sfq perturb 10 >/dev/null 2>&1
    if [ -s "$LIKEJ_QOS_MAP" ]; then
      for rec in `cat "$LIKEJ_QOS_MAP"`; do
        set -- `echo "$rec" | tr '|' ' '`
        cid="$2"
        dd="$5"
        dp="$7"
        need=0
        if [ "$dd" -gt 0 ]; then need=1; fi
        if [ "$dp" -lt 3 ]; then need=1; fi
        if [ "$need" = "0" ]; then continue; fi
        rate="$dd"
        ceil="$dd"
        if [ "$dd" -le 0 ]; then
          rate=`expr $downk / 10`
          if [ "$rate" -lt 100 ]; then rate=100; fi
          if [ "$rate" -gt "$downk" ]; then rate="$downk"; fi
          ceil="$downk"
        else
          if [ "$rate" -gt "$downk" ]; then rate="$downk"; fi
          ceil="$rate"
        fi
        $TC class add dev "$dev" parent 1:1 classid 1:$cid htb rate ${rate}kbit ceil ${ceil}kbit prio $dp burst 32k cburst 32k >/dev/null 2>&1
        $TC qdisc add dev "$dev" parent 1:$cid handle ${cid}: sfq perturb 10 >/dev/null 2>&1
      done
    fi
  done
  $IPT -t mangle -N LIKEJ_QOS_DL >/dev/null 2>&1
  dl_rules=0
  if [ -s "$LIKEJ_QOS_MAP" ]; then
    for rec in `cat "$LIKEJ_QOS_MAP"`; do
      set -- `echo "$rec" | tr '|' ' '`
      cid="$2"
      ip="$4"
      dd="$5"
      dp="$7"
      need=0
      if [ "$dd" -gt 0 ]; then need=1; fi
      if [ "$dp" -lt 3 ]; then need=1; fi
      if [ "$need" = "0" ] || [ "$ip" = "-" ]; then continue; fi
      if $IPT -t mangle -A LIKEJ_QOS_DL -d "$ip" -j CLASSIFY --set-class 1:$cid >/dev/null 2>&1; then
        dl_rules=`expr $dl_rules + 1`
      fi
    done
  fi
  if [ "$dl_rules" -gt 0 ]; then
    $IPT -t mangle -I POSTROUTING 1 -j LIKEJ_QOS_DL >/dev/null 2>&1
  else
    $IPT -t mangle -X LIKEJ_QOS_DL >/dev/null 2>&1
  fi
else
  for dev in $lan_devs; do
    $TC qdisc del dev "$dev" root >/dev/null 2>&1
  done
fi

wan_active="-"
if [ "$upk" -gt 0 ] && [ -n "$wandev" ]; then
  wan_active="$wandev"
  half=`expr $upk / 2`
  if [ "$half" -lt 1 ]; then half=1; fi
  $TC qdisc del dev "$wandev" root >/dev/null 2>&1
  $TC qdisc add dev "$wandev" root handle 1: htb default 30 r2q 10 >/dev/null 2>&1
  $TC class add dev "$wandev" parent 1: classid 1:1 htb rate ${upk}kbit ceil ${upk}kbit burst 32k cburst 32k >/dev/null 2>&1
  $TC class add dev "$wandev" parent 1:1 classid 1:30 htb rate ${half}kbit ceil ${upk}kbit prio $lan burst 32k cburst 32k >/dev/null 2>&1
  $TC qdisc add dev "$wandev" parent 1:30 handle 30: sfq perturb 10 >/dev/null 2>&1
  if [ -s "$LIKEJ_QOS_MAP" ]; then
    for rec in `cat "$LIKEJ_QOS_MAP"`; do
      set -- `echo "$rec" | tr '|' ' '`
      cid="$2"
      du="$6"
      dp="$7"
      need=0
      if [ "$du" -gt 0 ]; then need=1; fi
      if [ "$dp" -lt 3 ]; then need=1; fi
      if [ "$need" = "0" ]; then continue; fi
      rate="$du"
      ceil="$du"
      if [ "$du" -le 0 ]; then
        rate=`expr $upk / 10`
        if [ "$rate" -lt 100 ]; then rate=100; fi
        if [ "$rate" -gt "$upk" ]; then rate="$upk"; fi
        ceil="$upk"
      else
        if [ "$rate" -gt "$upk" ]; then rate="$upk"; fi
        ceil="$rate"
      fi
      $TC class add dev "$wandev" parent 1:1 classid 1:$cid htb rate ${rate}kbit ceil ${ceil}kbit prio $dp burst 32k cburst 32k >/dev/null 2>&1
      $TC qdisc add dev "$wandev" parent 1:$cid handle ${cid}: sfq perturb 10 >/dev/null 2>&1
    done
  fi
  $IPT -t mangle -N LIKEJ_QOS_UL >/dev/null 2>&1
  ul_rules=0
  if [ -s "$LIKEJ_QOS_MAP" ]; then
    for rec in `cat "$LIKEJ_QOS_MAP"`; do
      set -- `echo "$rec" | tr '|' ' '`
      cid="$2"
      ip="$4"
      du="$6"
      dp="$7"
      need=0
      if [ "$du" -gt 0 ]; then need=1; fi
      if [ "$dp" -lt 3 ]; then need=1; fi
      if [ "$need" = "0" ] || [ "$ip" = "-" ]; then continue; fi
      if $IPT -t mangle -A LIKEJ_QOS_UL -o "$wandev" -s "$ip" -j CLASSIFY --set-class 1:$cid >/dev/null 2>&1; then
        ul_rules=`expr $ul_rules + 1`
      fi
    done
  fi
  if [ "$ul_rules" -gt 0 ]; then
    $IPT -t mangle -I POSTROUTING 1 -j LIKEJ_QOS_UL >/dev/null 2>&1
  else
    $IPT -t mangle -X LIKEJ_QOS_UL >/dev/null 2>&1
  fi
else
  if [ -n "$wandev" ]; then
    $TC qdisc del dev "$wandev" root >/dev/null 2>&1
  fi
fi

echo "active=1" > "$LIKEJ_QOS_STATE"
echo "wan_dev=$wan_active" >> "$LIKEJ_QOS_STATE"
echo "lan_devs=$lan_devs" >> "$LIKEJ_QOS_STATE"
echo "bridge=0" >> "$LIKEJ_QOS_STATE"
rm -rf "$LIKEJ_QOS_APPLY_LOCK"
echo "ok=1"
exit 0