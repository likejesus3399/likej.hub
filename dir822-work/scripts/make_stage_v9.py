import pathlib, shutil
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work'); stage=base/'stage_block'
for f in ['blockctl.sh','blockd.sh']:
    shutil.copyfile(base/'nexus'/f, stage/f)
body = '''mkdir -p /var/run/nbtest4
wget -q -O /var/run/nbtest4/blockctl.sh http://192.168.0.250:8000/F/blockctl.sh
wget -q -O /var/run/nbtest4/blockd.sh http://192.168.0.250:8000/F/blockd.sh
export NEXUS_BLOCK_DB=/var/run/nbtest4/blocks.tsv
export NEXUS_BLOCK_LOCK=/var/run/nbtest4/lock
export NEXUS_BLOCK_CHANGED=/var/run/nbtest4/changed
export NEXUS_BLOCK_XML=/device/nexus_blocks_test4
export NEXUS_BLOCK_CHAIN=NEXUS_TEST
export NEXUS_BLOCK_RULES_TMP=/var/run/nbtest4/rules.txt
export NEXUS_BLOCK_PIDFILE=/var/run/nbtest4/pid
/usr/sbin/xmldbc -X /device/nexus_blocks_test4 >/dev/null 2>&1
/etc/scripts/dbsave.sh >/dev/null 2>&1
sh /var/run/nbtest4/blockd.sh > /var/run/nbtest4/dlog 2>&1 &
DPID=$!
sleep 1
echo T1_ADD
sh /var/run/nbtest4/blockctl.sh add 02:11:22:33:44:55 600 192.168.0.250
sleep 2
echo T2_REMOVE
sh /var/run/nbtest4/blockctl.sh remove 02:11:22:33:44:55
echo T3_IMMEDIATE_ADD
sh /var/run/nbtest4/blockctl.sh add 02:aa:bb:cc:dd:ee 300 192.168.0.251
sleep 3
echo T4_STATE
cat /var/run/nbtest4/blocks.tsv
/usr/sbin/xmldbc -g /device/nexus_blocks_test4
echo
/usr/sbin/iptables -S NEXUS_TEST 2>&1
ls -ld /var/run/nbtest4/lock 2>&1
echo T5_REMOVE
sh /var/run/nbtest4/blockctl.sh remove 02:aa:bb:cc:dd:ee
sleep 3
echo T6_CLEAN
cat /var/run/nbtest4/blocks.tsv
/usr/sbin/xmldbc -g /device/nexus_blocks_test4
echo
/usr/sbin/iptables -S NEXUS_TEST 2>&1
echo T7_EXPIRY_ADD
sh /var/run/nbtest4/blockctl.sh add 02:aa:bb:cc:dd:ee 3 192.168.0.251
sleep 6
echo T8_EXPIRED
cat /var/run/nbtest4/blocks.tsv
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/xmldbc -g /device/nexus_blocks_test4
echo
echo T9_DLOG
cat /var/run/nbtest4/dlog
kill $DPID
sleep 1
/usr/sbin/xmldbc -X /device/nexus_blocks_test4 >/dev/null 2>&1
/etc/scripts/dbsave.sh >/dev/null 2>&1
rm -rf /var/run/nbtest4
echo TESTDONE
'''
(stage/'body_v9.sh').write_text(body, encoding='utf-8', newline='\n')
print('ready')
