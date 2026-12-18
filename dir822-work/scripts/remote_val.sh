echo START
wget -O /var/tmp/official.bin "http://192.168.0.250:8000/F/DIR822C1_FW315WWb02.bin"
ls -l /var/tmp/official.bin
fwupdater -v /var/tmp/official.bin
echo OFFRC=$?
echo END
