import pathlib
cmds = """echo ===NEGTEST
if [ ! -f /var/run/no_such_file_xyz ]; then echo NOFILE_OK; else echo NOFILE_BAD; fi
if [ ! -d /var/run/no_such_dir_xyz ]; then echo NODIR_OK; else echo NODIR_BAD; fi
if [ -f /var/run/no_such_file_xyz ]; then echo FILE_BAD; else echo FILE_MISSING_OK; fi
x=abc
if [ "$x" != "def" ]; then echo NEQ_OK; else echo NEQ_BAD; fi
if [ "$x" = "abc" ] && [ -d /var/run ]; then echo AND_OK; else echo AND_BAD; fi
if [ "$x" = "zzz" ] || [ -d /var/run ]; then echo OR_OK; else echo OR_BAD; fi
mkdir -p /var/run/p4tmp
if [ ! -d /var/run/p4tmp ]; then echo NODIR2_BAD; else echo NODIR2_OK; fi
echo ===CHAINCREATE
/usr/sbin/iptables -S NEXUS_TEST >/dev/null 2>&1
echo DIRECT_RC=$?
if /usr/sbin/iptables -S NEXUS_TEST >/dev/null 2>&1; then echo HAVE_CHAIN; else echo NO_CHAIN; fi
if /usr/sbin/iptables -S NEXUS_TEST >/dev/null 2>&1; then true; else /usr/sbin/iptables -N NEXUS_TEST; echo CREATED_RC=$?; fi
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/iptables -A NEXUS_TEST -m mac --mac-source 02:11:22:33:44:55 -j DROP 2>&1
echo ADD_RC=$?
/usr/sbin/iptables -S NEXUS_TEST 2>&1
/usr/sbin/iptables -D FORWARD -j NEXUS_TEST >/dev/null 2>&1
/usr/sbin/iptables -F NEXUS_TEST >/dev/null 2>&1
/usr/sbin/iptables -X NEXUS_TEST >/dev/null 2>&1
echo CLEAN_RC=$?
/usr/sbin/iptables -S NEXUS_TEST 2>&1
echo ===XMLCLEAN
/usr/sbin/xmldbc -X /device/nexus_blocks_test
/usr/sbin/xmldbc -X /device/nexus_blocks
/etc/scripts/dbsave.sh
echo DBSAVE_RC=$?
rm -rf /var/run/nbtest
echo ===DONE
"""
pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts\cmds_probe4.txt').write_text(cmds, encoding='utf-8', newline='\n')
