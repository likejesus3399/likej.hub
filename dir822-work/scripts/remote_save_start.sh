xmldbc -s /device/account/entry/password 59203399
sh /etc/scripts/dbsave.sh
echo DBSAVE=$?
tpyrcrsu 1
tpyrcrsu 3
/etc/init0.d/S80mfcd.sh start
echo MFCDSTART=$?
sleep 2
echo PORTS
ps
echo HOSTAPD
ps | grep hostapd
echo END
