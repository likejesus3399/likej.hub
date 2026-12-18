import pathlib, shutil
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
stage=base/'stage_block'; stage.mkdir(exist_ok=True)
for f in ['blockctl.sh','blockd.sh']:
    shutil.copyfile(base/'nexus'/f, stage/f)
body = '''rm -rf /var/run/nbtest3
mkdir -p /var/run/nbtest3
wget -q -O /var/run/nbtest3/blockctl.sh http://192.168.0.250:8000/F/blockctl.sh
wget -q -O /var/run/nbtest3/blockd.sh http://192.168.0.250:8000/F/blockd.sh
export NEXUS_BLOCK_DB=/var/run/nbtest3/blocks.tsv
export NEXUS_BLOCK_LOCK=/var/run/nbtest3/lock
export NEXUS_BLOCK_CHANGED=/var/run/nbtest3/changed
export NEXUS_BLOCK_XML=/device/nexus_blocks_test3
export NEXUS_BLOCK_CHAIN=NEXUS_TEST
export NEXUS_BLOCK_RULES_TMP=/var/run/nbtest3/rules.txt
export NEXUS_BLOCK_PIDFILE=/var/run/nbtest3/pid
/usr/sbin/xmldbc -X /device/nexus_blocks_test3 >/dev/null 2>&1
/etc/scripts/dbsave.sh >/dev/null 2>&1
/usr/sbin/iptables -D FORWARD -j NEXUS_TEST >/dev/null 2>&1
/usr/sbin/iptables -F NEXUS_TEST >/dev/null 2>&1
/usr/sbin/iptables -X NEXUS_TEST >/dev/null 2>&1
sh /var/run/nbtest3/blockd.sh > /var/run/nbtest3/dlog 2>&1 &
DPID=$!
sleep 1
echo PIDFILE
cat /var/run/nbtest3/pid
echo ADD1
sh /var/run/nbtest3/blockctl.sh add 02:11:22:33:44:55 600 192.168.0.250
sleep 3
echo DB1
cat /var/run/nbtest3/blocks.tsv
echo XML1
/usr/sbin/xmldbc -g /device/nexus_blocks_test3
echo
echo CHAIN1
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/iptables -S FORWARD | awk 'NR<=3{print}'
echo REMOVE
sh /var/run/nbtest3/blockctl.sh remove 02:11:22:33:44:55
sleep 3
echo DB2
cat /var/run/nbtest3/blocks.tsv
echo XML2
/usr/sbin/xmldbc -g /device/nexus_blocks_test3
echo
/usr/sbin/iptables -S NEXUS_TEST 2>&1
echo ADDEXP
sh /var/run/nbtest3/blockctl.sh add 02:aa:bb:cc:dd:ee 3 192.168.0.251
sleep 2
echo MID
cat /var/run/nbtest3/blocks.tsv
sleep 4
echo AFTEREXP
cat /var/run/nbtest3/blocks.tsv
/usr/sbin/iptables -S NEXUS_TEST 2>&1
echo XML3
/usr/sbin/xmldbc -g /device/nexus_blocks_test3
echo
echo DLOG
cat /var/run/nbtest3/dlog
kill $DPID
sleep 1
echo CLEAN
/usr/sbin/xmldbc -X /device/nexus_blocks_test3 >/dev/null 2>&1
/etc/scripts/dbsave.sh >/dev/null 2>&1
rm -rf /var/run/nbtest3
echo TESTDONE
'''
(stage/'body_v8.sh').write_text(body, encoding='utf-8', newline='\n')
print('stage body ready')
