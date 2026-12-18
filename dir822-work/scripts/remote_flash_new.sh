echo START
wget -O /var/firmware.seama "http://192.168.0.250:8000/F/custom_fixed.seama"
ls -l /var/firmware.seama
md5sum /var/firmware.seama
echo RUNNING_FWUPDATER
sh /etc/events/FWUPDATER.sh
echo DONE_SCRIPT
