#!/bin/bash
# vm_run.sh <vm name>: copies NtkStage1.app into the VM, launches it once (-ntkStep basic), reads its log,
# removes what it copied and the app's container, syncs and stops the VM. One VM at a time.
set -u
VM="$1"
S=$HOME/Desktop/ntk-macos-1a9-probe/s1
K="$HOME/.tart/ntk-ssh"
running=$(tart list 2>/dev/null | awk 'NR>1 && $1=="local" && $NF=="running"{print $2}')
[ -z "$running" ] || { echo "a VM is already running: $running"; exit 2; }
tart run "$VM" --no-graphics --no-clipboard > "$S/logs/tart-$VM.log" 2>&1 &
TP=$!
ip=""; for i in $(seq 1 90); do ip=$(tart ip "$VM" 2>/dev/null) && [ -n "$ip" ] && break; sleep 2; done
[ -n "$ip" ] || { echo "no IP"; kill $TP; exit 1; }
v() { ssh -F /dev/null -i "$K/id_ed25519" -o UserKnownHostsFile="$K/known_hosts" -o StrictHostKeyChecking=yes -o ConnectTimeout=10 -o LogLevel=ERROR "admin@$ip" "$@"; }
for i in $(seq 1 60); do v true 2>/dev/null && break; sleep 2; done
echo "VM: $(v 'sw_vers -productVersion; sysctl -n kern.hv_vmm_present; sysctl -n hw.model' | tr '\n' ' ') free=$(v "df -h / | tail -1 | awk '{print \$4}'")"
tar -C "$S/out-a/build/Release" -cf - NtkStage1.app | v 'rm -rf ~/ntk/unity-s1 && mkdir -p ~/ntk/unity-s1 && tar -xf - -C ~/ntk/unity-s1'
echo "copied: $(v 'find ~/ntk/unity-s1/NtkStage1.app/Contents/Frameworks -maxdepth 2 -type l | wc -l') links; verify: $(v 'codesign --verify --deep --strict ~/ntk/unity-s1/NtkStage1.app 2>&1 | tail -1')"
C='~/Library/Containers/com.jonghyunkim.nativetoolkit.stage1'
v "rm -rf $C"
v 'open -n ~/ntk/unity-s1/NtkStage1.app --args -ntkStep basic'
for i in $(seq 1 60); do sleep 2; v 'pgrep -f NtkStage1.app/Contents/MacOS >/dev/null' || break; done
echo "process left: $(v 'pgrep -f NtkStage1.app/Contents/MacOS | wc -l')"
v "cat $C/Data/Library/Application\\ Support/com.jonghyunkim.nativetoolkit.stage1/ntk-s1.log 2>/dev/null" > "$S/logs/vm-$VM.log"
echo "log lines: $(wc -l < "$S/logs/vm-$VM.log")"
v 'pkill -f NtkStage1.app/Contents/MacOS; sleep 1; rm -rf ~/ntk/unity-s1'; v "rm -rf $C; sync"
echo "cleaned; free=$(v "df -h / | tail -1 | awk '{print \$4}'")"
tart stop "$VM"; wait $TP 2>/dev/null
echo "stopped: $(tart list 2>/dev/null | awk -v n="$VM" '$2==n{print $NF}')"
