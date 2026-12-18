import pathlib, shutil
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
stage=base/'stage_block'
stage.mkdir(exist_ok=True)
for f in ['blockctl.sh','blockd.sh']:
    shutil.copyfile(base/'nexus'/f, stage/f)
body = r'''rm -rf /var/run/nbtest2
mkdir -p /var/run/nbtest2
wget -q -O /var/run/nbtest2/blockctl.sh http://192.168.0.250:8000/F/blockctl.sh
wget -q -O /var/run/nbtest2/blockd.sh http://192.168.0.250:8000/F/blockd.sh
export NEXUS_BLOCK_DB=/var/run/nbtest2/blocks.tsv
export NEXUS_BLOCK_LOCK=/var/run/nbtest2/lock
export NEXUS_BLOCK_CHANGED=/var/run/nbtest2/changed
export NEXUS_BLOCK_XML=/device/nexus_blocks_test2
export NEXUS_BLOCK_CHAIN=NEXUS_TEST
export NEXUS_BLOCK_RULES_TMP=/var/run/nbtest2/rules.txt
/usr/sbin/xmldbc -X /device/nexus_blocks_test2 >/dev/null 2>&1
/etc/scripts/dbsave.sh >/dev/null 2>&1
/usr/sbin/iptables -D FORWARD -j NEXUS_TEST >/dev/null 2>&1
/usr/sbin/iptables -F NEXUS_TEST >/dev/null 2>&1
/usr/sbin/iptables -X NEXUS_TEST >/dev/null 2>&1
sh /var/run/nbtest2/blockd.sh > /var/run/nbtest2/dlog 2>&1 &
DPID=$!
echo DPID=$DPID
echo ===ADDTEST
sh /var/run/nbtest2/blockctl.sh add 02:11:22:33:44:55 120 192.168.0.250
sleep 4
echo ===AFTERADD
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/iptables -S FORWARD | awk 'NR<=4{print}'
echo ---DB
cat "$NEXUS_BLOCK_DB"
echo ---LIST
sh /var/run/nbtest2/blockctl.sh list
echo ---XML
/usr/sbin/xmldbc -g "$NEXUS_BLOCK_XML"
echo
echo ---REMOVE
sh /var/run/nbtest2/blockctl.sh remove 02:11:22:33:44:55
sleep 5
echo ===AFTERREMOVE
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/iptables -S FORWARD | awk 'NR<=4{print}'
echo ---DBEMPTY
cat "$NEXUS_BLOCK_DB"
echo ---XMLEMPTY
/usr/sbin/xmldbc -g "$NEXUS_BLOCK_XML"
echo
echo ===EXPIRYTEST
sh /var/run/nbtest2/blockctl.sh add 02:aa:bb:cc:dd:ee 3 192.168.0.251
sleep 2
echo ---MID
cat "$NEXUS_BLOCK_DB"
sleep 5
echo ===AFTEREXPIRY
cat "$NEXUS_BLOCK_DB"
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/iptables -S FORWARD | awk 'NR<=4{print}'
/usr/sbin/xmldbc -g "$NEXUS_BLOCK_XML"
echo
echo ===PERSISTTEST
sh /var/run/nbtest2/blockctl.sh add 02:aa:bb:cc:dd:ee 300 -
sleep 3
cat "$NEXUS_BLOCK_DB"
/usr/sbin/xmldbc -g "$NEXUS_BLOCK_XML"
echo
kill $DPID
sleep 1
rm -f "$NEXUS_BLOCK_DB"
sh /var/run/nbtest2/blockd.sh > /var/run/nbtest2/dlog2 2>&1 &
DPID2=$!
echo DPID2=$DPID2
sleep 4
echo ===RELOAD
cat "$NEXUS_BLOCK_DB"
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/iptables -S FORWARD | awk 'NR<=4{print}'
echo ---DLOG
cat /var/run/nbtest2/dlog
echo ---DLOG2
cat /var/run/nbtest2/dlog2
echo ===CLEAN
sh /var/run/nbtest2/blockctl.sh remove 02:aa:bb:cc:dd:ee
sleep 5
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/iptables -S FORWARD | awk 'NR<=4{print}'
kill $DPID2
sleep 1
/usr/sbin/xmldbc -X /device/nexus_blocks_test2 >/dev/null 2>&1
/etc/scripts/dbsave.sh >/dev/null 2>&1
rm -rf /var/run/nbtest2
echo ===TESTDONE
'''
(stage/'body.sh').write_text(body, encoding='utf-8', newline='\n')
print('stage ready', (stage/'body.sh').stat().st_size)
