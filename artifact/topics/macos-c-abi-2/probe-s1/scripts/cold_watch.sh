#!/bin/bash
# Stage 1, form 2 cold start on this Mac (approved runs only): launches out-a with -ntkStep cold, waits for the
# user to quit, then for the process a banner click launches, until it ends. Copies the log with the home
# and user name replaced, then deletes the app's log file.
set -u
S=$HOME/Desktop/ntk-macos-1a9-probe/s1
APP="$S/out-a/build/Release/NtkStage1.app"
pat="NtkStage1.app/Contents/MacOS"
logf="$HOME/Library/Containers/com.jonghyunkim.nativetoolkit.stage1/Data/Library/Application Support/com.jonghyunkim.nativetoolkit.stage1/ntk-s1.log"
pgrep -f "$pat" >/dev/null && { echo "already running"; exit 2; }
before=0; [ -f "$logf" ] && before=$(wc -l < "$logf")
open -n "$APP" --args -ntkStep cold
t0=$(date +%s); sleep 2; echo "first process at $(date '+%H:%M:%S')"
while pgrep -f "$pat" >/dev/null; do [ $(( $(date +%s) - t0 )) -ge 240 ] && { echo "first process still running after 240 s"; break; }; sleep 1; done
tq=$(date +%s); echo "first process gone at $(date '+%H:%M:%S')"
while ! pgrep -f "$pat" >/dev/null; do [ $(( $(date +%s) - tq )) -ge 300 ] && { echo "no cold start within 300 s"; break; }; sleep 0.5; done
p2=$(pgrep -f "$pat" | head -1)
[ -n "$p2" ] && echo "second process at $(date '+%H:%M:%S'): $(ps -o comm= -p "$p2" | sed "s#$HOME#~#; s#~/Desktop/ntk-macos-1a9-probe/#<w>/#")"
t2=$(date +%s)
while pgrep -f "$pat" >/dev/null; do [ $(( $(date +%s) - t2 )) -ge 120 ] && { echo "second process still running after 120 s"; break; }; sleep 1; done
echo "ended at $(date '+%H:%M:%S'); left: $(pgrep -f "$pat" | wc -l | tr -d ' ')"
tail -n +"$((before + 1))" "$logf" | sed "s#$HOME#~#g; s#$(id -un)#<user>#g" > "$S/logs/cold.log"
echo "lines: $(wc -l < "$S/logs/cold.log" | tr -d ' ')"
rm -f "$logf"
