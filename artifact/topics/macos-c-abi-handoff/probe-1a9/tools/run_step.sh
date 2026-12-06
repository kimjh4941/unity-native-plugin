#!/bin/bash
# run_step.sh <app path> <step|-> <timeout seconds> <label>
# Launches the probe app (open -n ... --args -ntkStep <step>; "-" launches without arguments), waits until
# no process of it is left or the timeout, then copies this run's lines of the app's log file (in the
# sandbox container) to logs/run-<label>.log, with the home folder and the user name replaced.
# Only for runs the user approved.
set -u
W=$HOME/Desktop/ntk-macos-1a9-probe
app="$1" step="$2" limit="$3" label="$4"
PRODUCT=NtkProbe1a9
pat="$PRODUCT.app/Contents/MacOS"
if pgrep -f "$pat" >/dev/null; then echo "a $PRODUCT process is already running; not launching"; exit 2; fi
logf="$HOME/Library/Containers/com.jonghyunkim.nativetoolkit.probe1a9/Data/Library/Application Support/com.jonghyunkim.nativetoolkit.probe1a9/ntk-1a9.log"
before=0; [ -f "$logf" ] && before=$(wc -l < "$logf")
start=$(date +%s)
if [ "$step" = "-" ]; then open -n "$app"; else open -n "$app" --args -ntkStep "$step"; fi
echo "launched $label ($(basename "$(dirname "$(dirname "$(dirname "$app")")")")) at $(date '+%H:%M:%S')"
sleep 2
while pgrep -f "$pat" >/dev/null; do
  if [ $(( $(date +%s) - start )) -ge "$limit" ]; then echo "still running after ${limit}s (left running for the user)"; break; fi
  sleep 1
done
echo "ended after $(( $(date +%s) - start ))s; processes left: $(pgrep -f "$pat" | wc -l | tr -d ' ')"
out="$W/logs/run-$label.log"
if [ -f "$logf" ]; then
  tail -n +"$((before + 1))" "$logf" | sed "s#$HOME#~#g; s#$(id -un)#<user>#g" > "$out"
  echo "lines: $(wc -l < "$out" | tr -d ' ')  (home or user name left: $(grep -c "$HOME\|$(id -un)" "$out"))"
else
  echo "no log file at the container path"; : > "$out"
fi
