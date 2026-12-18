import pathlib
cmds = """ps | awk '/blockd|dlink_run|body/ {print}'
echo ===CHAINS
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/iptables -S NEXUS_BLOCK 2>&1
/usr/sbin/iptables -S FORWARD | awk 'NR<=6{print}'
echo ===XML
/usr/sbin/xmldbc -g /device/nexus_blocks_test 2>&1
echo X1DONE
/usr/sbin/xmldbc -g /device/nexus_blocks 2>&1
echo X2DONE
echo ===TESTIF
if ! /usr/sbin/iptables -S NEXUS_NOSUCH >/dev/null 2>&1; then echo MISSING_OK; else echo EXISTS_OK; fi
if /usr/sbin/iptables -S NEXUS_NOSUCH >/dev/null 2>&1; then echo N_SUCC; else echo N_FAIL; fi
echo ===TESTIF2
if ! /usr/sbin/iptables -S FORWARD >/dev/null 2>&1; then echo FW_MISSING; else echo FW_EXISTS; fi
echo ===TESTVAR
foo=1
if [ -n "$foo" ]; then echo NONEMPTY; fi
echo ===LSVAR
ls -l /var/run/nbtest 2>&1
"""
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts\cmds_probe3.txt')
p.write_text(cmds, encoding='utf-8', newline='\n')
print('written', len(cmds))
