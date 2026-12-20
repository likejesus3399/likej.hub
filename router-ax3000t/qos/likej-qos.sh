#!/bin/sh
# likej.hub 流量整形（HTB；上傳 mark + fw、下載 HTB 掛在 LAN 橋接介面）
#   apply   套用設定（失敗會明確回報，不再靜默假成功）
#   clear   全部拆除
#   status  顯示目前 qdisc/class（第一行 version=… 供程式比對版本）
#   pairs   MAC ↔ IP 對應（給程式查詢目前分類方式）
# 設定：/etc/config/likej_qos
#   config settings 'settings'
#       option enabled '1'
#       option wan_up   '20000'   # 上傳總量 kbit（0/空 = 不做上傳整形）
#       option wan_down '50000'   # 下載總量 kbit
#       option wifi_prio '0'      # Wi-Fi 整體優先權 0..3（0 最高）
#       option lan_prio  '2'      # 有線整體優先權 0..3
#   config device
#       option mac  'aa:bb:cc:dd:ee:ff'
#       option up   '5000'        # 上傳上限 kbit（0 = 不限）
#       option down '10000'       # 下載上限 kbit
#       option prio '1'
#
# v6 修正 NAT 後分類不到的問題：
#   - 上傳：pppoe-wan egress 看到的是 SNAT 後的 WAN 來源 IP，原本用 LAN IP 比對
#     永遠不會命中。改由 nftables prerouting（DNAT/SNAT 之前）依來源 IP 設定
#     meta mark，WAN egress 再用 tc fw filter 依 mark 分類。
#   - 下載：WAN ingress/IFB 看到的是 DNAT 前的公網目的 IP，原本用 LAN IP 比對
#     也永遠不會命中。改把 HTB 根節點掛在 LAN 橋接介面（br-lan）egress，封包
#     已完成 DNAT 且仍是送往 LAN 用戶端的原始流量，再以目的 IP 分類。
#   - Wi-Fi／有線池與個別裝置限速都套用同一套分類；未列出的流量落在預設 1:30。

VERSION="6"
WANDEV=pppoe-wan
IFBDEV=ifb0  # 僅用來清除舊版 v5 留下的 IFB qdisc
LEASES=/tmp/dhcp.leases
ARP=/proc/net/arp
HOSTFILE=/tmp/likej_qos_hosts
NFT=/usr/sbin/nft
[ -x "$NFT" ] || NFT=nft

LANDEV=$(uci -q get network.lan.device 2>/dev/null)
[ -z "$LANDEV" ] && LANDEV=br-lan

cfg() { uci -q get "likej_qos.$1" 2>/dev/null; }
num() { echo "$1" | grep -q '^[0-9][0-9]*$' && echo "$1"; }

# settings 節區是 uci add 出來的匿名節區（@settings[0]），
# 用 likej_qos.settings.xxx 查會拿到空字串（實測：整個 apply 會直接當成停用）。
# 所以照型別找出真正的節區名稱再讀值。
settings_get() {
	sec=$(uci -q show likej_qos 2>/dev/null | sed -n 's/^likej_qos\.\([^=]*\)=settings$/\1/p' | head -1)
	[ -n "$sec" ] && uci -q get "likej_qos.$sec.$1" 2>/dev/null
}

# 無線介面名稱不寫死：從 iw 實際列出的介面挑，換韌體或改名都不會靜默失效。
wifi_devs() {
	if [ -n "$WIFIDEVS" ]; then
		echo "$WIFIDEVS"
		return 0
	fi
	for d in $(iw dev 2>/dev/null | awk '/^Interface /{print $2}'); do
		echo "$d"
	done
}

# 目前在 OpenWrt Wi-Fi 介面上關聯的用戶端 MAC（小寫）。
wifi_macs() {
	for dev in $(wifi_devs); do
		iw dev "$dev" station dump 2>/dev/null | awk '/^Station /{print tolower($2)}'
	done
}

lease_ip() {
	[ -r "$LEASES" ] || return 0
	awk -v m="$1" 'tolower($2)==tolower(m) { print $3; exit }' "$LEASES" 2>/dev/null
}

arp_ip_by_mac() {
	[ -r "$ARP" ] || return 0
	awk -v m="$1" 'NR>1 && $3 ~ /^0x2/ && tolower($4)==tolower(m) { print $1; exit }' "$ARP" 2>/dev/null
}

# 已知 LAN 用戶端：輸出「IP 池類別(10 Wi-Fi / 11 有線) MAC」。
# DHCP 租約與 ARP 都取，後者覆蓋前者；沒出現在清單中的來源 IP 走預設類別 1:30。
host_pairs() {
		w=$(wifi_macs | tr '\n' ' ')
		{
			[ -r "$LEASES" ] && awk 'NF>=3 { print $3, tolower($2) }' "$LEASES" 2>/dev/null
			[ -r "$ARP" ] && awk 'NR>1 && $3 ~ /^0x2/ && $4 != "00:00:00:00:00:00" { print $1, tolower($4) }' "$ARP" 2>/dev/null
		} | awk -v w="$w" 'BEGIN { n=split(w,a," "); for (i=1;i<=n;i++) if (a[i] != "") wm[a[i]]=1 } NF==2 { mac[$1]=$2 } END { for (ip in mac) print ip, ((mac[ip] in wm) ? 10 : 11), mac[ip] }'
}

# 建立根 qdisc；回傳 0 = 成功或不需要，1 = 應該成功卻失敗（呼叫端要中止並回報）。
build_root() {
	dev="$1"; total="$2"
	total=$(num "$total"); [ -z "$total" ] && return 0; [ "$total" -le 0 ] && return 0
	if ! tc qdisc add dev "$dev" root handle 1: htb default 30 r2q 10 2>/dev/null; then
		echo "無法在 $dev 建立 HTB 根節點（缺少 tc-full／kmod-sched-core？）" >&2
		return 1
	fi
	if ! tc class add dev "$dev" parent 1: classid 1:1 htb rate "${total}kbit" ceil "${total}kbit" 2>/dev/null; then
		echo "無法在 $dev 建立速率上限 ${total}kbit" >&2
		return 1
	fi
	def=$(( total / 2 )); [ "$def" -lt 100 ] && def=100; [ "$def" -gt "$total" ] && def=$total
	tc class add dev "$dev" parent 1:1 classid 1:30 htb rate "${def}kbit" ceil "${total}kbit" prio 3 quantum 1500 2>/dev/null
	return 0
}

add_class() {
	dev="$1"; cid="$2"; rate="$3"; ceil="$4"; prio="$5"
	tc class add dev "$dev" parent 1:1 classid "1:${cid}" htb rate "${rate}kbit" ceil "${ceil}kbit" prio "$prio" quantum 1500 2>/dev/null \
		|| tc class change dev "$dev" parent 1:1 classid "1:${cid}" htb rate "${rate}kbit" ceil "${ceil}kbit" prio "$prio" quantum 1500 2>/dev/null
}

add_pool_classes() {
	dev="$1"; total="$2"; wprio="$3"; lprio="$4"
	wrate=$(( total / 3 )); [ "$wrate" -lt 100 ] && wrate=100; [ "$wrate" -gt "$total" ] && wrate=$total
	lrate=$(( total / 3 )); [ "$lrate" -lt 100 ] && lrate=100; [ "$lrate" -gt "$total" ] && lrate=$total
	add_class "$dev" 10 "$wrate" "$total" "$wprio"
	add_class "$dev" 11 "$lrate" "$total" "$lprio"
}

add_filter() {
	dev="$1"; dir="$2"; ip="$3"; cid="$4"; pref="$5"
	tc filter add dev "$dev" parent 1: protocol ip pref "$pref" u32 match ip "$dir" "${ip}/32" flowid "1:${cid}" 2>/dev/null
}

add_fw_filter() {
	dev="$1"; cid="$2"; pref="$3"
	tc filter add dev "$dev" parent 1: protocol ip pref "$pref" handle "$cid" fw flowid "1:${cid}" 2>/dev/null
}

setup_nft() {
	"$NFT" delete table inet likej_qos 2>/dev/null
	"$NFT" add table inet likej_qos 2>/dev/null || return 1
	"$NFT" add chain inet likej_qos prerouting '{ type filter hook prerouting priority mangle; policy accept; }' 2>/dev/null || return 1
	while read ip cid mac; do
		[ -n "$ip" ] || continue
		"$NFT" add rule inet likej_qos prerouting ip saddr "$ip" meta mark set "$cid" 2>/dev/null || return 1
	done < "$HOSTFILE"
	return 0
}

add_upload_override() {
	ip="$1"; cid="$2"
	"$NFT" add rule inet likej_qos prerouting ip saddr "$ip" meta mark set "$cid" 2>/dev/null
}

clear_all() {
	tc qdisc del dev "$WANDEV" root 2>/dev/null
	tc qdisc del dev "$WANDEV" ingress 2>/dev/null
	tc qdisc del dev "$IFBDEV" root 2>/dev/null
	tc qdisc del dev "$LANDEV" root 2>/dev/null
	for d in $(wifi_devs); do tc qdisc del dev "$d" root 2>/dev/null; done
	"$NFT" delete table inet likej_qos 2>/dev/null
	rm -f "$HOSTFILE"
	return 0
}

# 確認整形真的掛上去了（只看介面本身，跟外網通不通無關）。
shape_ok() {
	dev="$1"
	[ -z "$dev" ] && return 0
	tc qdisc show dev "$dev" 2>/dev/null | grep -q 'htb'
}

# 整形完之後確認 WAN 介面本身還在、還有 IPv4 位址。
# 刻意不去 ping 8.8.8.8：外網斷線（ISP／數據機問題）不該把原本可用的限速被拆掉，
# 而路由器 ping 自己一定成功、看不出任何問題，也不能當健康檢查。
wan_ok() {
	ip link show "$WANDEV" >/dev/null 2>&1 || return 1
	ip -4 addr show dev "$WANDEV" 2>/dev/null | grep -q ' inet '
}

fail() {
	echo "$1" >&2
	clear_all
	return 1
}

apply_all() {
	[ "$(settings_get enabled)" = "1" ] || { clear_all; echo "disabled"; return 0; }

	# 沒有總頻寬就無從分配（HTB 的根速率），直接維持不整形。
	want_up=$(num "$(settings_get wan_up)"); [ -z "$want_up" ] && want_up=0
	want_down=$(num "$(settings_get wan_down)"); [ -z "$want_down" ] && want_down=0
	if [ "$want_up" -le 0 ] && [ "$want_down" -le 0 ]; then
		clear_all
		echo "no bandwidth configured"
		return 0
	fi

	wan_up=$want_up
	wan_down=$want_down
	wifi_prio=$(num "$(settings_get wifi_prio)"); [ -z "$wifi_prio" ] && wifi_prio=1
	lan_prio=$(num "$(settings_get lan_prio)"); [ -z "$lan_prio" ] && lan_prio=2

	clear_all
	host_pairs > "$HOSTFILE"
	shaped=""

	# --- 下載：HTB 掛在 LAN 橋接介面（br-lan）egress，依 DNAT 後的目的 IP 分類 ---
	if [ "$wan_down" -gt 0 ]; then
		build_root "$LANDEV" "$wan_down" || { fail "下載整形建立失敗，已還原"; return 1; }
		add_pool_classes "$LANDEV" "$wan_down" "$wifi_prio" "$lan_prio"
		while read ip cid mac; do
			[ -n "$ip" ] || continue
			add_filter "$LANDEV" dst "$ip" "$cid" 200 || { fail "無法在 $LANDEV 建立下載分類規則，已還原"; return 1; }
		done < "$HOSTFILE"
		shaped="$shaped $LANDEV"
	fi

	# --- 上傳：nftables 在 NAT 前依來源 IP 設定 mark，WAN egress 以 fw filter 分類 ---
	if [ "$wan_up" -gt 0 ]; then
		build_root "$WANDEV" "$wan_up" || { fail "上傳整形建立失敗，已還原"; return 1; }
		add_pool_classes "$WANDEV" "$wan_up" "$wifi_prio" "$lan_prio"
		add_fw_filter "$WANDEV" 10 100 || { fail "無法在 $WANDEV 建立 fw 分類規則（缺少 cls_fw？），已還原"; return 1; }
		add_fw_filter "$WANDEV" 11 100 || { fail "無法在 $WANDEV 建立 fw 分類規則（缺少 cls_fw？），已還原"; return 1; }
		setup_nft || { fail "無法建立 QoS 套用標記（nftables），已還原"; return 1; }
		shaped="$shaped $WANDEV"
	fi

	# --- 個別裝置限速／優先權（pref 100 蓋過池分類；nft 覆寫規則寫在池規則之後） ---
	idx=100
	devs=$(uci -q show likej_qos 2>/dev/null | sed -n 's/^likej_qos\.\([^=]*\)=device$/\1/p')
	for sec in $devs; do
		mac=$(cfg "$sec.mac")
		[ -z "$mac" ] && continue
		ip=$(lease_ip "$mac")
		[ -z "$ip" ] && ip=$(arp_ip_by_mac "$mac")
		[ -z "$ip" ] && continue
		idx=$(( idx + 1 ))
		down=$(num "$(cfg "$sec.down")")
		up=$(num "$(cfg "$sec.up")")
		prio=$(num "$(cfg "$sec.prio")"); [ -z "$prio" ] && prio=1

		if [ "$wan_up" -gt 0 ]; then
			if [ -n "$up" ] && [ "$up" -gt 0 ]; then
				rate=$up; [ "$rate" -gt "$wan_up" ] && rate=$wan_up
				add_class "$WANDEV" "$idx" "$rate" "$rate" "$prio"
				add_fw_filter "$WANDEV" "$idx" 100 || { fail "無法建立裝置上傳分類規則，已還原"; return 1; }
				add_upload_override "$ip" "$idx" || { fail "無法寫入裝置上傳標記規則，已還原"; return 1; }
			elif [ "$prio" -lt 3 ]; then
				# 只調優先權、沒有設限速：還是要建一個類別，否則沒有任何過濾規則
				# 會把這台裝置放進去，優先權等於沒設（而畫面卻說已更新）。
				# 保證頻寬給很小、上限給滿，讓它能借用剩餘頻寬。
				g=$(( wan_up / 10 )); [ "$g" -lt 100 ] && g=100; [ "$g" -gt "$wan_up" ] && g=$wan_up
				add_class "$WANDEV" "$idx" "$g" "$wan_up" "$prio"
				add_fw_filter "$WANDEV" "$idx" 100 || { fail "無法建立裝置上傳分類規則，已還原"; return 1; }
				add_upload_override "$ip" "$idx" || { fail "無法寫入裝置上傳標記規則，已還原"; return 1; }
			fi
		fi

		if [ "$wan_down" -gt 0 ]; then
			if [ -n "$down" ] && [ "$down" -gt 0 ]; then
				rate=$down; [ "$rate" -gt "$wan_down" ] && rate=$wan_down
				add_class "$LANDEV" "$idx" "$rate" "$rate" "$prio"
				add_filter "$LANDEV" dst "$ip" "$idx" 100 || { fail "無法建立裝置下載分類規則，已還原"; return 1; }
			elif [ "$prio" -lt 3 ]; then
				g=$(( wan_down / 10 )); [ "$g" -lt 100 ] && g=100; [ "$g" -gt "$wan_down" ] && g=$wan_down
				add_class "$LANDEV" "$idx" "$g" "$wan_down" "$prio"
				add_filter "$LANDEV" dst "$ip" "$idx" 100 || { fail "無法建立裝置下載分類規則，已還原"; return 1; }
			fi
		fi
	done

	# --- 驗證：qdisc 真的在，WAN 介面也還正常 ---
	for d in $shaped; do
		shape_ok "$d" || { fail "設定沒有真的套用到 $d，已還原"; return 1; }
	done
	if [ "$wan_up" -gt 0 ] && ! "$NFT" list table inet likej_qos >/dev/null 2>&1; then
		fail "QoS 上傳標記表沒有建立成功，已還原"
		return 1
	fi
	if ! wan_ok; then
		fail "套用後 WAN 介面異常，已還原"
		return 1
	fi

	rm -f "$HOSTFILE"
	echo "applied"
}

status_all() {
	# 第一行固定是版本：rpcd 的 ACL 只放行 status/apply/clear/pairs 這幾個確切參數，
	# 多一個 version 子指令會被擋掉，所以版本併在 status 輸出裡給程式比對。
	echo "version=$VERSION"
	for d in "$WANDEV" "$LANDEV" $(wifi_devs); do
		echo "== $d"
		tc qdisc show dev "$d" 2>/dev/null
		tc class show dev "$d" 2>/dev/null | head -12
	done
}

# 給 likej.hub 用的配對查詢：輸出「MAC 來源 IP」對應，讓程式知道目前的分類方式。
pairs_all() {
	for mac in $(wifi_macs); do
		ip=$(lease_ip "$mac")
		[ -n "$ip" ] && echo "$mac wifi $ip"
	done
	[ -r "$LEASES" ] || return 0
	awk '{ printf "%s dhcp %s\n", $2, $3 }' "$LEASES" 2>/dev/null
}

case "$1" in
	apply) apply_all ;;
	clear) clear_all; echo "cleared" ;;
	status) status_all ;;
	pairs) pairs_all ;;
	*) echo "usage: $0 apply|clear|status|pairs"; exit 1 ;;
esac
