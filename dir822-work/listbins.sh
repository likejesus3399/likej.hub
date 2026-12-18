#!/bin/sh
for d in /bin /sbin /usr/bin /usr/sbin; do
  echo "== $d"
  ls $d
done
