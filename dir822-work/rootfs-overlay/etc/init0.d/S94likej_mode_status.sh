#!/bin/sh
# Cache likej_mode status for the API/UI and launch the mode request worker.
rm -f /var/run/likej_mode_status.tmp
sh /etc/scripts/likej_mode.sh status > /var/run/likej_mode_status.tmp 2>&1
mv /var/run/likej_mode_status.tmp /var/run/likej_mode_status
(trap '' 1 2 15; exec sh /etc/scripts/likej_mode_daemon.sh) >/dev/null 2>&1 < /dev/null &
