#!/bin/bash
# M-7: launches x7 with -ntkStep M-7, waits for the user to quit it, then for the process a banner click
# launches, until it ends. Copies this run's log lines (home and user name replaced).
set -u
W=$HOME/Desktop/ntk-macos-1a9-probe
APP="$W/exports/x7/build/Release/NtkProbe1a9.app"
pat="NtkProbe1a9.app/Contents/MacOS"
logf="$HOME/Library/Containers/com.jonghyunkim.nativetoolkit.probe1a9/Data/Library/Application Support/com.jonghyunkim.nativetoolkit.probe1a9/ntk-1a9.log"
pgrep -f "$pat" >/dev/null && { echo "already running"; exit 2; }
before=$(wc -l < "$logf")
open -n "$APP" --args -ntkStep M-7
t0=$(date +%s); sleep 2
pid1=$(pgrep -f "$pat" | head -1); echo "first process launched at $(date '+%H:%M:%S')"
# wait for the user to quit (up to 180 s)
while pgrep -f "$pat" >/dev/null; do [ $(( $(date +%s) - t0 )) -ge 180 ] && { echo "first process still running after 180 s"; break; }; sleep 1; done
tq=$(date +%s); echo "first process gone at $(date '+%H:%M:%S') (pid gone: $(kill -0 $pid1 2>/dev/null && echo no || echo yes)); schedule line: $(grep -a 'call tag=72' "$logf" | tail -1 | grep -o 'ms=[0-9]*')"
# wait for the cold start (up to 120 s)
while ! pgrep -f "$pat" >/dev/null; do [ $(( $(date +%s) - tq )) -ge 300 ] && { echo "no cold start within 300 s"; break; }; sleep 0.5; done
pid2=$(pgrep -f "$pat" | head -1); echo "second process: $( [ -n "$pid2" ] && echo "launched at $(date '+%H:%M:%S'), path $(ps -o comm= -p $pid2 | sed "s#$HOME#~#; s#^.*/exports/#<w>/exports/#")" || echo none)"
t2=$(date +%s)
while pgrep -f "$pat" >/dev/null; do [ $(( $(date +%s) - t2 )) -ge 420 ] && { echo "second process still running after 420 s"; break; }; sleep 1; done
echo "ended at $(date '+%H:%M:%S'); left: $(pgrep -f "$pat" | wc -l | tr -d ' ')"
tail -n +"$((before + 1))" "$logf" | sed "s#$HOME#~#g; s#$(id -un)#<user>#g" > "$W/logs/run-D-M7-${M7_LABEL:-1}.log"
echo "lines: $(wc -l < "$W/logs/run-D-M7-${M7_LABEL:-1}.log" | tr -d ' ')"
