#!/bin/bash
rm -f /tmp/req /tmp/ack /tmp/shot_* /tmp/dlg_*
( while true; do if [ -f /tmp/req ]; then n=$(cat /tmp/req); rm -f /tmp/req; import -window root /tmp/$n.png; touch /tmp/ack; fi; sleep 0.1; done ) &
L=$!
mono --debug ui.exe > /tmp/ui.log 2>&1
kill $L
