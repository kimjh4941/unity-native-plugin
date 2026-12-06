#!/bin/bash
#
# Runs the macOS test player in a tart VM with the UI helper next to it (artifact/topics/macos-c-abi-2,
# VM test harness design v3): exports the harness scene as an Xcode project, builds it with the team's signing,
# the sandbox and network.server, checks the .app on this Mac (layer 0), then in the VM: builds and starts the
# helper (XCUITest, Tools~/MacUiTests), opens the player, waits for its results, and applies the gate (HM-4).
#
#   scripts/verify_unity_mac.sh --where vm|vm26 [--steps <steps>] [--then <steps>]... [--wrong-copy]
#                               [--keep-vm-run] [--run-limit <seconds>] [--build-only]
#                               [--backend mono|il2cpp] [--profile <name>] [--hardened-runtime jit|nojit]
#                               [--arch arm64|x86_64]
#   scripts/verify_unity_mac.sh --where vm|vm26 --launch-app <path to .app>
#
#   --where vm        the macOS 15 VM (ntk-macos-15-new); vm26: the macOS 26 VM (ntk-macos-26)
#   --steps           the player's steps, "<gen>:<name>,..." (MacHarnessSteps; default: the stage 2 set below)
#                     A step named permission-before-* makes the run reset the test app's notification
#                     permission in the VM first (HM-7, the run before the permission)
#   --then            another pass after the first, with the same .app at the same path (HM-7: the runs before
#                     and after the permission); may be given more than once
#   --wrong-copy      V-10: opens a second copy at another path; passes when the helper refuses it
#   --keep-vm-run     leaves the run folder in the VM (~/ntk-unity/runs/<run>) for reading; it is removed by
#                     the next run
#   --build-only      stops after layer 0 (export, build, the checks of the .app); no VM is touched
#   --backend         the scripting backend of the export (default mono). IL2CPP builds the app's scheme only
#                     (3-S design v3, R2-3: building GameAssembly's scheme first made the app's scheme build it
#                     again and fail on a .o.tmp rename in stage 1), into a derived data folder of this run
#   --hardened-runtime  3-E (2c plan v2, F-9): signs with the Hardened Runtime; jit also gives the app
#                     com.apple.security.cs.allow-jit (what Mono needs), nojit does not. Layer 0 checks both
#   --arch            stage 4 item 5 (the matrix, G-2): the architecture of the export (default arm64, what the
#                     profile has). x86_64 exports an Intel-only player, which the VM runs under Rosetta; layer 0
#                     checks that the app's executable, UnityPlayer.dylib (or GameAssembly.dylib) have that slice
#   --launch-app      MU-14 (3-S design v3, V-7): no export and no helper; copies the given .app (a user's form,
#                     e.g. from a git URL install) to the VM, opens it, and passes when it still runs 10 s later with
#                     no crash report. Such an app has no VM guard: it is opened in the VM only, never on this Mac
#   --profile         the build profile under Assets/Settings/Build Profiles, without ".asset" (default
#                     "macOS Profile"; "Test macOS Profile" has no build steps, so the committed XCFrameworks are
#                     used as they are; "Test macOS SkipInstall Profile" sets the opt-out of the install)
#
# Rules (native-toolkit agent-rules/device-testing.md, the macOS part): UI tests never run on this Mac; the VMs
# are shared with native-toolkit: the lock ~/.tart/ntk-vm.lock is held for the whole time a VM is touched
# (scripts/ntk_vm_lock.py, a verbatim copy of native-toolkit 88d5b87e), a VM another run started is never used
# or stopped, the VM runs with --no-graphics --no-clipboard and no shared folder, files go by tar over ssh, and
# `sync` comes before `tart stop`. Nothing private goes to the outputs: the team is never printed, the build log
# with signing details stays in a private folder removed at exit, the VM's raw facts are never written.
#
# The VM handling is ported from native-toolkit 88d5b87e scripts/test_mac.sh (vm_ssh_raw, vm_ssh and the
# identity bundle, vm_qualify, vm_nc_group, vm_nc_drop_other_apps, vm_restart_notification_ui,
# vm_reset_permission, vm_unregister_outside, the lock) and scripts/mac_ui_runner.py (scripts/mac_vm_harness.py).
#
# Outputs: Build/verify_unity_mac/<stamp>-<where>/ (results-<run>.json, the helper's [NTK-MAC-UI] lines, the
# player's log, the gate). Exit 0 only when the gate passed.

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
# shellcheck source=scripts/ios_script_common.sh
source "$ROOT/scripts/ios_script_common.sh"

UNITY_EXE="${UNITY_EXE:-/Applications/Unity/Hub/Editor/6000.4.2f1/Unity.app/Contents/MacOS/Unity}"
MAC_XCODE="/Applications/Xcode26.6.app/Contents/Developer"
PROFILE_NAME="macOS Profile"
BUNDLE="com.jonghyunkim.nativetoolkit.mactest"
PRODUCT="NtkMacTest"
APP_NAME="NtkMacTest"
# Stage 3 (3-S design v3, 1.7): the C ABI version and installer; Dialog on 2.0.0, every item of its table compared with
# the expected detail (artifact/macos/dialog, C ABI design v3; the background items last); the other features'
# "unavailable" results and their 3-R items that are C# checks only (MC-48 last: it destroys the Clipboard Manager for
# the rest of the process). The stage 2 set (share-picker-escape, permission-before-allow, the cold start) comes back
# as each feature moves.
DEFAULT_STEPS="1:ping,1:cabi-version,1:cabi-install,1:md-1,1:md-2,1:md-3,1:md-4,1:md-4b,1:md-4c,1:md-4d,1:md-5,1:md-5b,1:md-6,1:md-7,1:md-8,1:md-8b,1:md-30,1:md-10,1:md-11,1:md-12,1:md-13,1:md-14,1:md-15,1:md-16,1:md-17,1:md-18,1:md-19,1:md-26,1:md-26s,1:md-30p,1:md-31,1:md-32,1:md-20,1:md-21,1:md-21b,1:md-22,1:md-23,1:md-24,1:md-25,1:md-27,1:md-9b,1:md-9,1:md-9p,1:ms-1,1:ms-2,1:ms-3,1:ms-4,1:ms-5,1:ms-6,1:ms-7,1:ms-8,1:ms-9,1:ms-10,1:ms-11,1:ms-11b,1:ms-11c,1:ms-11d,1:ms-11e,1:ms-13,1:ms-15,1:ms-17,1:ms-18,1:ms-19,1:ms-20,1:ms-21,1:ms-22,1:ms-23,1:ms-24,1:ms-25,1:ms-26,1:ms-12,1:ms-16,1:ms-16b,1:mc-1,1:mc-2,1:mc-3,1:mc-4,1:mc-5,1:mc-6,1:mc-7,1:mc-8,1:mc-9,1:mc-10,1:mc-11,1:mc-12,1:mc-13,1:mc-14,1:mc-14b,1:mc-15,1:mc-16,1:mc-20,1:mc-21,1:mc-22,1:mc-23,1:mc-24,1:mc-25,1:mc-26,1:mc-27,1:mc-30,1:mc-31,1:mc-32,1:mc-33,1:mc-33b,1:mc-34,1:mc-35,1:mc-36,1:mc-36b,1:mc-37,1:mc-38,1:mc-40,1:mc-41,1:mc-42,1:mc-43,1:mc-45,1:mc-46,1:mc-47,1:mc-49,1:mc-50,1:mc-51,1:mc-52,1:mc-53,1:mc-48"
NC_GROUP_PREFS="Library/Group Containers/group.com.apple.usernoted/Library/Preferences/group.com.apple.usernoted.plist"
PLUGINS="Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS"
LSREGISTER="/System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister"

fail() { echo "Error: $*" >&2; exit 1; }
H() { python3 -I -B "$ROOT/scripts/mac_vm_harness.py" "$@"; }

LAUNCH_APP=""; WHERE=""; STEPS="$DEFAULT_STEPS"; KEEP_VM_RUN=0; RUN_LIMIT=900; BUILD_ONLY=0; WRONG_COPY=0; THEN=(); BACKEND=mono; HARDENED=""; ARCH=arm64
while [ $# -gt 0 ]; do
  case "$1" in
    --where) WHERE="${2:-}"; shift 2 ;;
    --steps) STEPS="${2:-}"; shift 2 ;;
    --keep-vm-run) KEEP_VM_RUN=1; shift ;;
    --build-only) BUILD_ONLY=1; shift ;;
    --then) THEN+=("${2:-}"); shift 2 ;;
    --wrong-copy) WRONG_COPY=1; shift ;;
    --run-limit) RUN_LIMIT="${2:-}"; shift 2 ;;
    --backend) BACKEND="${2:-}"; shift 2 ;;
    --profile) PROFILE_NAME="${2:-}"; shift 2 ;;
    --launch-app) LAUNCH_APP="${2:-}"; shift 2 ;;
    --hardened-runtime) HARDENED="${2:-}"; shift 2 ;;
    --arch) ARCH="${2:-}"; shift 2 ;;
    *) fail "unknown option $1 (see the header of scripts/verify_unity_mac.sh)" ;;
  esac
done
case "$WHERE" in
  vm) VM_NAME="ntk-macos-15-new" ;;
  vm26) VM_NAME="ntk-macos-26" ;;
  *) fail "--where vm|vm26 is required (UI tests never run on this Mac)" ;;
esac
[[ "$RUN_LIMIT" =~ ^[1-9][0-9]{1,4}$ ]] || fail "--run-limit must be seconds"
case "$BACKEND" in mono|il2cpp) ;; *) fail "--backend must be mono or il2cpp" ;; esac
case "$HARDENED" in ""|jit|nojit) ;; *) fail "--hardened-runtime must be jit or nojit" ;; esac
case "$ARCH" in arm64|x86_64) ;; *) fail "--arch must be arm64 or x86_64" ;; esac
PROFILE="Assets/Settings/Build Profiles/$PROFILE_NAME.asset"
[ -f "$ROOT/$PROFILE" ] || fail "no build profile $PROFILE"
# MS-14 chooses Copy in the picker, which only 26's picker has; it runs last, after the background items
# (Share item table v4, 4).
if [ "$STEPS" = "$DEFAULT_STEPS" ] && [ "$WHERE" = vm26 ]; then STEPS="${STEPS/1:ms-16b,/1:ms-16b,1:ms-14,}"; fi
PASSES=("$STEPS" ${THEN[@]+"${THEN[@]}"})
for steps in "${PASSES[@]}"; do
  H expected --steps "$steps" > /dev/null || fail "--steps and --then take a list of <gen>:<name>: $steps"
done
[ "$WRONG_COPY" = 0 ] || [ ${#THEN[@]} = 0 ] || fail "--wrong-copy is a pass of its own (no --then)"

ACCOUNT_HOME="$(python3 -I -c 'import os, pwd; print(pwd.getpwuid(os.getuid()).pw_dir)')"
VM_KEYS="$ACCOUNT_HOME/.tart/ntk-ssh"
PRIVATE="$(umask 077; mktemp -d "${TMPDIR:-/tmp}/ntk-unity-mac-private.XXXXXX")"
STAMP="$(date -u +%Y%m%dT%H%M%SZ)"
OUT="$ROOT/Build/verify_unity_mac/$STAMP-$WHERE"
mkdir -p "$OUT"
TOKEN="$(H new-id)"
VM_IP=""; VM_UUID=""; VM_BOOT=""; VM_SESSION=""; TART_PID=""; VM_FINISHED=0; EXPORT_TOUCHED=0
VM_LOCK_PID=""; VM_LOCK_STOP=""
RD="\$HOME/ntk-unity/runs/$STAMP"
CONTAINER="\$HOME/Library/Containers/$BUNDLE/Data/Library"
HARNESS_DIR="$CONTAINER/Application Support/$BUNDLE/ntk-harness"

# --- The VM -----------------------------------------------------------------------------------

vm_ssh_raw() {
  ssh -F /dev/null -i "$VM_KEYS/id_ed25519" -o UserKnownHostsFile="$VM_KEYS/known_hosts" -o StrictHostKeyChecking=yes \
    -o IdentitiesOnly=yes -o BatchMode=yes -o ConnectTimeout=10 -o ServerAliveInterval=30 -o ServerAliveCountMax=10 \
    -o LogLevel=ERROR "admin@$VM_IP" "$@"
}

# Every command after the qualification checks on this Mac that tart runs the VM as qualified, and in the VM that
# it is the qualified VM in the same boot (native-toolkit test_mac.sh vm_ssh, vm_identity_check).
vm_ssh() {
  ps -axo args= | H tart-check --vm "$VM_NAME" || exit 96
  vm_ssh_raw "u=\$(/usr/sbin/ioreg -rd1 -c IOPlatformExpertDevice | /usr/bin/awk -F'\"' '/IOPlatformUUID/{print \$4}'); \
b=\$(/usr/sbin/sysctl -n kern.boottime | /usr/bin/sed -E 's/^\\{ sec = ([0-9]+),.*/\\1/'); \
s=\$(/usr/sbin/sysctl -n kern.bootsessionuuid); \
case \"\$b\" in ''|*[!0-9]*) b=-1 ;; esac; \
[ \"\$u\" = '$VM_UUID' ] && [ \"\$s\" = '$VM_SESSION' ] && [ -n \"\$s\" ] && [ \"\$b\" -ge 0 ] && \
[ \$((b - $VM_BOOT)) -ge -5 ] && [ \$((b - $VM_BOOT)) -le 5 ] || { echo 'Error: the VM is not the one that was qualified' >&2; exit 96; }; $*"
}

vm_lock_take() {
  local answer="$PRIVATE/vm-lock.answer" waited=0
  VM_LOCK_STOP="$PRIVATE/vm-lock.stop"
  python3 -I -B "$ROOT/scripts/ntk_vm_lock.py" hold --repo unity-native-plugin --run-id "$STAMP" --pid "$$" \
    --answer "$answer" --stop "$VM_LOCK_STOP" &
  VM_LOCK_PID=$!
  while [ ! -s "$answer" ]; do
    waited=$((waited + 1))
    [ "$waited" -le 150 ] || fail "the lock of the shared VMs did not answer in 30 seconds"
    sleep 0.2
  done
  if [ "$(cat "$answer")" != held ]; then
    wait "$VM_LOCK_PID" 2>/dev/null || true
    VM_LOCK_PID=""
    fail "the shared VMs are in use by another run (above); nothing was started or logged into"
  fi
  echo "[vm-lock] held"
}

vm_lock_release() {
  [ -n "$VM_LOCK_PID" ] || return 0
  : > "$VM_LOCK_STOP"
  wait "$VM_LOCK_PID" 2>/dev/null || true
  VM_LOCK_PID=""
}

# Whether the VM is still the one this run started: its `tart run` process lives and is the only one, as qualified.
our_vm() {
  [ -n "$TART_PID" ] && kill -0 "$TART_PID" 2>/dev/null && ps -axo args= | H tart-check --vm "$VM_NAME" 2>/dev/null
}

vm_start() {
  local running i
  running="$(tart list 2>/dev/null | awk 'NR>1 && $NF=="running"{print $2}')"
  [ -z "$running" ] || fail "a VM is already running ($running); it is not ours to use or stop"
  # The VM is this run's while this `tart run` process lives: on_exit stops it only then (HM-6; implementation
  # review v1, Codex C-5 and R-6).
  tart run "$VM_NAME" --no-graphics --no-clipboard > "$PRIVATE/tart.log" 2>&1 &
  TART_PID=$!
  for i in $(seq 1 90); do
    VM_IP="$(tart ip "$VM_NAME" 2>/dev/null || true)"
    [ -n "$VM_IP" ] && break
    sleep 2
  done
  [[ "$VM_IP" =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "the VM did not get an address"
  our_vm || fail "the VM's tart process is not this run's"
  for i in $(seq 1 60); do vm_ssh_raw true 2>/dev/null && break; sleep 2; done
  vm_ssh_raw true || fail "no ssh to the VM"
  echo "[vm] $VM_NAME started"
}

vm_qualify() {
  vm_ssh_raw 'bash -s' > "$PRIVATE/vm-facts.txt" <<'EOS'
echo "hvVmmPresent=$(/usr/sbin/sysctl -n kern.hv_vmm_present 2>/dev/null)"
echo "hwModel=$(/usr/sbin/sysctl -n hw.model 2>/dev/null)"
echo "vmBoottime=$(/usr/sbin/sysctl -n kern.boottime | /usr/bin/sed -E 's/^\{ sec = ([0-9]+),.*/\1/')"
echo "bootSession=$(/usr/sbin/sysctl -n kern.bootsessionuuid 2>/dev/null)"
echo "osVersion=$(sw_vers -productVersion)"
echo "osBuild=$(sw_vers -buildVersion)"
if defaults read MobileMeAccounts Accounts >/dev/null 2>&1; then echo "mobileMeAccounts=present"; else echo "mobileMeAccounts=absent"; fi
sqlite3 -separator '|' "$HOME/Library/Accounts/Accounts4.sqlite" \
  "select t.ZIDENTIFIER, a.ZAUTHENTICATED from ZACCOUNT a left join ZACCOUNTTYPE t on a.ZACCOUNTTYPE = t.Z_PK;" 2>/dev/null \
  | sed 's/^/account=/'
echo "virtiofsMounts=$(mount | grep -c virtiofs)"
xcodebuild -version 2>/dev/null | awk 'NR==1{print "xcodeVersion="$2} NR==2{print "xcodeBuild="$3}'
echo "language=$(defaults read -g AppleLanguages 2>/dev/null | sed -n 2p | tr -d ' ",')"
echo "platformUUID=$(/usr/sbin/ioreg -rd1 -c IOPlatformExpertDevice | /usr/bin/awk -F'"' '/IOPlatformUUID/{print $4}')"
echo "macAddress=$(/sbin/ifconfig en0 2>/dev/null | /usr/bin/awk '/ether/{print $2}')"
EOS
  ps -axo args= > "$PRIVATE/ps.txt"
  echo "[vm] qualification"
  H qualify --facts "$PRIVATE/vm-facts.txt" --vm "$VM_NAME" --where "$WHERE" \
    --tart-config "$ACCOUNT_HOME/.tart/vms/$VM_NAME/config.json" --ps "$PRIVATE/ps.txt" --id-out "$PRIVATE/vm-id" \
    || fail "the VM did not qualify"
  IFS=$'\t' read -r VM_UUID VM_BOOT VM_SESSION < "$PRIVATE/vm-id"
  rm -f "$PRIVATE/vm-facts.txt" "$PRIVATE/ps.txt" "$PRIVATE/vm-id"
}

# The in-VM half: one bash script on stdin, after the VM guard (HM-8) and the identity bundle. $RD is the run folder.
vm_script() {
  vm_ssh "bash -s" <<EOS
set -u
[ "\$(/usr/sbin/sysctl -n kern.hv_vmm_present)" = 1 ] || { echo 'Error: not a VM' >&2; exit 96; }
case "\$(/usr/sbin/sysctl -n hw.model)" in VirtualMac*) ;; *) echo 'Error: not a VM' >&2; exit 96 ;; esac
RD="$RD"; BUNDLE="$BUNDLE"; PRODUCT="$PRODUCT"
CONTAINER="$CONTAINER"; HARNESS_DIR="$HARNESS_DIR"; LSREGISTER="$LSREGISTER"
os_major() { /usr/bin/sw_vers -productVersion | /usr/bin/cut -d. -f1; }
# A command with a limit: SIGALRM ends it after the seconds (review v1, R-8).
limited() { local seconds="\$1"; shift; /usr/bin/perl -e 'alarm shift; exec @ARGV or die "exec: \$!\\n"' "\$seconds" "\$@"; }
stop_player() {
  pkill -x "\$PRODUCT" 2>/dev/null || true
  for i in \$(seq 1 40); do pgrep -x "\$PRODUCT" >/dev/null || return 0; sleep 0.25; done
  return 1
}
$1
EOS
}

vm_prepare() {
  vm_script '
# Earlier runs of this repository: their processes and folders (never ~/ntk, which is native-toolkit'"'"'s).
stop_player || true
for pid in $(pgrep -f "$HOME/ntk-unity/runs/" || true); do
  ps -o args= -p "$pid" 2>/dev/null | grep -qF "$RD" || kill "$pid" 2>/dev/null || true
done
for folder in "$HOME"/ntk-unity/runs/*; do
  [ -d "$folder" ] && [ "$folder" != "$RD" ] && rm -rf "$folder" && echo "NTK-VM removed a previous run folder"
done
rm -rf "$HARNESS_DIR" "$CONTAINER/Logs/ntk-player.log"
rm -f "$HOME/Library/Logs/DiagnosticReports/$PRODUCT"* 2>/dev/null
mkdir -p "$RD/ui"
echo "NTK-VM clean"'
}

vm_prepare_notifications() {
  # U-20 of native-toolkit: banners show (dndMirrored off), other apps' records gone, Notification Center restarted.
  vm_script '
prefs="$HOME/'"$NC_GROUP_PREFS"'"
if [ "$(os_major)" -ge 26 ]; then
  /usr/bin/defaults export "$prefs" - | /usr/bin/python3 -I -c "
import plistlib, sys
d = plistlib.loads(sys.stdin.buffer.read())
dp = plistlib.loads(d[\"dnd_prefs\"]); dp[\"dndMirrored\"] = False
d[\"dnd_prefs\"] = plistlib.dumps(dp, fmt=plistlib.FMT_BINARY)
sys.stdout.buffer.write(plistlib.dumps(d))" > "$RD/nc.plist" && /usr/bin/defaults import "$prefs" "$RD/nc.plist" \
    || { echo "NTK-VM prepare failed (dnd_prefs)"; exit 1; }
  rm -f "$RD/nc.plist"
else
  /usr/bin/python3 -I - <<PY || { echo "NTK-VM prepare failed (dnd_prefs)"; exit 1; }
import os, plistlib
p = os.path.expanduser("~/Library/Preferences/com.apple.ncprefs.plist")
d = plistlib.load(open(p, "rb"))
dp = plistlib.loads(d["dnd_prefs"]); dp["dndMirrored"] = False
d["dnd_prefs"] = plistlib.dumps(dp, fmt=plistlib.FMT_BINARY)
plistlib.dump(d, open(p, "wb"), fmt=plistlib.FMT_BINARY)
PY
  killall cfprefsd 2>/dev/null || true
fi
db="$HOME/Library/Group Containers/group.com.apple.usernoted/db2/db"
[ -f "$db" ] || { echo "NTK-VM prepare failed (no notification records)"; exit 1; }
/usr/bin/sqlite3 "$db" "delete from record where app_id in (select app_id from app where identifier != '"'"'$BUNDLE'"'"');" \
  || { echo "NTK-VM prepare failed (notification records)"; exit 1; }
left="$(/usr/bin/sqlite3 "$db" "select count(*) from record r join app a on r.app_id = a.app_id where a.identifier != '"'"'$BUNDLE'"'"';")"
[ "$left" = 0 ] || { echo "NTK-VM prepare failed ($left notification records of other apps left)"; exit 1; }
killall NotificationCenter usernoted 2>/dev/null || true
for i in $(seq 1 60); do pgrep -x NotificationCenter >/dev/null && pgrep -x usernoted >/dev/null && break; sleep 0.5; done
sleep 5
echo "NTK-VM notifications prepared"'
}

vm_reset_permission() {
  vm_script '
stop_player || true
prefs="$HOME/'"$NC_GROUP_PREFS"'"
for attempt in 1 2 3; do
  if [ "$(os_major)" -ge 26 ]; then
    /usr/bin/defaults export "$prefs" - | /usr/bin/python3 -I -c "
import plistlib, sys
d = plistlib.loads(sys.stdin.buffer.read())
d[\"apps\"] = [a for a in d.get(\"apps\", []) if a.get(\"bundle-id\") != sys.argv[1]]
sys.stdout.buffer.write(plistlib.dumps(d))" "$BUNDLE" > "$RD/nc.plist" && /usr/bin/defaults import "$prefs" "$RD/nc.plist" || continue
    rm -f "$RD/nc.plist"
    killall usernoted NotificationCenter 2>/dev/null || true
    sleep 3
    # 0 there, 1 read and not there, 2 not readable: only 1 is a reset (native-toolkit vm_nc_group has; review v1 C-7, R-4).
    found=0
    /usr/bin/defaults export "$prefs" "$RD/nc-read.plist" && /usr/bin/python3 -I -c "
import plistlib, sys
try:
    d = plistlib.load(open(sys.argv[1], \"rb\"))
    assert isinstance(d, dict) and isinstance(d.get(\"apps\", []), list)
except Exception:
    sys.exit(2)
sys.exit(0 if any(a.get(\"bundle-id\") == sys.argv[2] for a in d.get(\"apps\", [])) else 1)" "$RD/nc-read.plist" "$BUNDLE" || found=$?
    [ -f "$RD/nc-read.plist" ] || found=2
    rm -f "$RD/nc-read.plist"
    [ "$found" = 1 ] && { echo "NTK-VM permission reset attempt=$attempt"; exit 0; }
  else
    /usr/bin/python3 -I - "$BUNDLE" <<PY
import os, plistlib, sys
p = os.path.expanduser("~/Library/Preferences/com.apple.ncprefs.plist")
d = plistlib.load(open(p, "rb"))
d["apps"] = [a for a in d.get("apps", []) if a.get("bundle-id") != sys.argv[1]]
plistlib.dump(d, open(p, "wb"), fmt=plistlib.FMT_BINARY)
PY
    killall cfprefsd usernoted NotificationCenter 2>/dev/null || true
    sleep 2
    defaults read com.apple.ncprefs apps 2>/dev/null | grep -qF "$BUNDLE" || { echo "NTK-VM permission reset attempt=$attempt"; exit 0; }
  fi
done
echo "NTK-VM permission reset failed"; exit 1'
}

# HM-3: every registered copy of the test app outside this run is unregistered, and that is checked.
vm_unregister_outside() {
  vm_script '
# By bundle id, as native-toolkit does (review v1, R-5): the dump is records split by lines of dashes.
outside() {
  "$LSREGISTER" -dump 2>/dev/null > "$RD/ls.txt" || return 1
  [ -s "$RD/ls.txt" ] || return 1
  /usr/bin/python3 -I -c "
import re, sys
text = open(sys.argv[1], encoding=\"utf-8\", errors=\"replace\").read()
paths = set()
for block in re.split(r\"(?m)^-{20,}\\s*$\", text):
    ident = re.search(r\"(?m)^identifier:\\s+(\\S+)\", block)
    path = re.search(r\"(?m)^path:\\s+(.+?)(?: \\(0x[0-9a-f]+\\))?\\s*$\", block)
    if ident and path and ident.group(1) == sys.argv[2] and not path.group(1).startswith(sys.argv[3] + \"/\"):
        paths.add(path.group(1))
print(\"\\n\".join(sorted(paths)))" "$RD/ls.txt" "$BUNDLE" "$RD"
}
paths="$(outside)" || { echo "NTK-VM prepare failed (lsregister -dump)"; exit 1; }
printf "%s\n" "$paths" | while IFS= read -r p; do
  [ -n "$p" ] || continue
  "$LSREGISTER" -u "$p" >/dev/null 2>&1 && echo "NTK-VM unregistered a copy outside this run"
done
left="$(outside)" || { echo "NTK-VM prepare failed (lsregister -dump)"; exit 1; }
rm -f "$RD/ls.txt"
[ -z "$left" ] || { echo "NTK-VM prepare failed (copies outside this run stayed registered)"; exit 1; }'
}

vm_finish() {
  VM_FINISHED=1
  vm_script '
stop_player || true
for f in "$RD"/helper-*.pid; do [ -f "$f" ] && kill "$(cat "$f")" 2>/dev/null; done
# The helper'"'"'s xcodebuild and runner were started from this run'"'"'s folder (review v1, R-17).
pkill -f "$RD/" 2>/dev/null || true
for app in "$RD/'"$PRODUCT"'.app" "$RD/other/'"$PRODUCT"'.app" "$RD"/dd/Build/Products/*/NtkMacUiTests-Runner.app "$RD"/dd/Build/Products/*/NtkMacUiTestHost.app; do
  [ -d "$app" ] && "$LSREGISTER" -u "$app" >/dev/null 2>&1 || true
done
rm -rf "$HARNESS_DIR" /private/tmp/ntk-uitest-* 2>/dev/null
if [ '"$KEEP_VM_RUN"' = 1 ]; then echo "NTK-VM kept the run folder"; else rm -rf "$RD"; echo "NTK-VM removed the run folder"; fi
sync' 2>/dev/null | grep '^NTK-VM' | sed 's/^/  /' || true
}

# The build steps of the macOS Profile copy the dist's xcframework into Plugins/macOS; the tracked one goes back on
# every way out once the export started (review v1, Codex C-6). The run refuses to start when it was not clean.
restore_plugins() {
  [ "$EXPORT_TOUCHED" = 1 ] || return 0
  EXPORT_TOUCHED=0
  if [ -n "$(git -C "$ROOT" status --porcelain -- "$PLUGINS")" ]; then
    git -C "$ROOT" checkout -- "$PLUGINS" && git -C "$ROOT" clean -fdq -- "$PLUGINS" \
      && echo "  put back the tracked $PLUGINS (the build steps had copied the dist's xcframework there)"
  fi
}

on_exit() {
  local code=$?
  trap - EXIT INT TERM HUP
  stop_running_step || true
  restore_plugins
  if [ -n "$VM_UUID" ] && [ "$VM_FINISHED" != 1 ]; then vm_finish; fi
  if our_vm; then
    if [ -n "$VM_UUID" ]; then vm_ssh sync 2>/dev/null || true; elif [ -n "$VM_IP" ]; then vm_ssh_raw sync 2>/dev/null || true; fi
    tart stop "$VM_NAME" >/dev/null 2>&1 || true
    wait "$TART_PID" 2>/dev/null || true
    echo "[vm] $VM_NAME stopped"
  elif [ -n "$TART_PID" ]; then
    echo "[vm] the VM's tart process is no longer this run's; it was not stopped"
  fi
  vm_lock_release
  rm -rf "$PRIVATE"
  exit "$code"
}
trap on_exit EXIT
trap 'exit 130' INT; trap 'exit 143' TERM; trap 'exit 129' HUP

# --- MU-14: launch a given .app only ----------------------------------------------------------------
if [ -n "$LAUNCH_APP" ]; then
  [ -d "$LAUNCH_APP/Contents/MacOS" ] || fail "--launch-app takes a .app"
  PRODUCT="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$LAUNCH_APP/Contents/Info.plist")"
  [[ "$PRODUCT" =~ ^[A-Za-z0-9_-]+$ ]] || fail "the app's executable name must be letters, digits, _ or -"
  # vm_finish unregisters and removes "$RD/$PRODUCT.app".
  [ "$(basename "$LAUNCH_APP")" = "$PRODUCT.app" ] || fail "the .app's folder must be named after its executable"
  echo "[run] $STAMP ($WHERE) launch-only: $PRODUCT.app"
  vm_lock_take
  vm_start
  vm_qualify
  vm_prepare | grep '^NTK-VM' | sed 's/^/  /'
  COPYFILE_DISABLE=1 tar -C "$(dirname "$LAUNCH_APP")" -cf - "$(basename "$LAUNCH_APP")" | vm_ssh "tar -xf - -C \"$RD\""
  vm_script '
app="$RD/'"$(basename "$LAUNCH_APP")"'"
/usr/bin/open -n "$app" || { echo "NTK-VM open failed"; exit 1; }
sleep 10
if pgrep -x "$PRODUCT" >/dev/null; then echo "NTK-VM running after 10 s"; else echo "NTK-VM not running after 10 s"; fi
ls "$HOME/Library/Logs/DiagnosticReports/" 2>/dev/null | grep "^$PRODUCT" | sed "s/^/NTK-VM crash report: /"
stop_player || echo "NTK-VM could not stop the app"' > "$OUT/launch.txt"
  sed 's/^/  /' "$OUT/launch.txt"
  vm_finish
  if grep -qx 'NTK-VM running after 10 s' "$OUT/launch.txt" && ! grep -q 'crash report' "$OUT/launch.txt"; then
    echo "[result] passed"; exit 0
  fi
  echo "[result] FAILED"; exit 1
fi

# --- This Mac: export, build, layer 0 -----------------------------------------------------------

echo "[run] $STAMP ($WHERE) backend=$BACKEND arch=$ARCH profile=$PROFILE_NAME steps=$STEPS"
# The Player Settings the export sets live in ProjectSettings and in the active profile's override; both must come
# back as they were (review v1, R-2).
SETTINGS_PATHS=(ProjectSettings "Assets/Settings/Build Profiles")
SETTINGS_BEFORE="$(git -C "$ROOT" status --porcelain -- "${SETTINGS_PATHS[@]}")"
[ -z "$(git -C "$ROOT" status --porcelain -- "$PLUGINS")" ] \
  || fail "$PLUGINS has local changes; the export's build steps would overwrite them (commit or stash them first)"
EXPORT="$OUT/export"
echo "[export] Unity ($BACKEND, $ARCH)"
EXPORT_TOUCHED=1
run_limited mac-export 3600 900 "$PRIVATE/export.log" "$PRIVATE/export.console.log" "$UNITY_EXE" -batchmode \
  -projectPath "$ROOT" -activeBuildProfile "$PROFILE" \
  -executeMethod JonghyunKim.NativeToolkit.MacHarness.Editor.MacHarnessBuild.Export \
  -ntkHarnessOut "$EXPORT" -ntkHarnessToken "$TOKEN" -ntkHarnessBackend "$BACKEND" -ntkHarnessArch "$ARCH" -logFile "$PRIVATE/export.log" \
  || { grep -E 'error CS|NTK-MAC-HARNESS-BUILD' "$PRIVATE/export.log" | sed "s#$ACCOUNT_HOME#~#g" | head -5; fail "the export failed"; }
# The export log names this Mac's paths: only its harness lines, with the home as ~, are kept (review v1, R-12).
grep -E 'NTK-MAC-HARNESS|\[NativeToolkit\]\[macOS\]|error CS|warning CS' "$PRIVATE/export.log" | sed "s#$ACCOUNT_HOME#~#g" > "$OUT/export-lines.txt" || true
# The export hook's counts (3-S design v3, V-2): each framework linked and embedded once, the install block, the
# il2cpp flag.
SETUP_LINE="$(grep -E '\[NativeToolkit\]\[macOS\]\[Setup\]' "$OUT/export-lines.txt" | tail -1)"
[ -n "$SETUP_LINE" ] || fail "the export hook did not run"
echo "  $SETUP_LINE"
# Each framework linked and embedded once, and for IL2CPP the C ABI flag once per il2cpp call (implementation review v1,
# R-6): an Append that doubled one would otherwise pass.
python3 -I - "$SETUP_LINE" "$BACKEND" <<'PY' || fail "the export hook's counts are not one of each"
import re, sys
line, backend = sys.argv[1], sys.argv[2]
pairs = re.findall(r"(\S+\.xcframework) linked (\d+) embedded (\d+)", line)
ok = len(pairs) == 2 and all(l == "1" and e == "1" for _, l, e in pairs)
m = re.search(r"il2cpp calls: (\d+), C ABI linker flags: (\d+)", line)
if backend == "il2cpp":
    ok = ok and m is not None and m.group(1) == m.group(2) and m.group(1) != "0"
sys.exit(0 if ok else 1)
PY
restore_plugins
[ "$(git -C "$ROOT" status --porcelain -- "${SETTINGS_PATHS[@]}")" == "$SETTINGS_BEFORE" ] \
  || fail "the export changed ProjectSettings or a build profile (the Player Settings it sets must be restored)"

RUNTIME=NO
if [ -n "$HARDENED" ]; then
  RUNTIME=YES
  if [ "$HARDENED" = jit ]; then
    /usr/libexec/PlistBuddy -c "Add :com.apple.security.cs.allow-jit bool true" "$EXPORT/ntk-harness.entitlements" >/dev/null 2>&1 \
      || fail "could not add allow-jit"
  fi
fi
echo "[build] xcodebuild (Xcode 26.6, the team's signing, sandbox + network.server + user-selected, hardened runtime: ${HARDENED:-no})"
select_team || fail "no signing team"
SIGNING=(CODE_SIGN_STYLE=Automatic DEVELOPMENT_TEAM="$TEAM" CODE_SIGN_ENTITLEMENTS="$EXPORT/ntk-harness.entitlements"
  ENABLE_APP_SANDBOX=YES ENABLE_HARDENED_RUNTIME="$RUNTIME")
if [ "$BACKEND" = mono ]; then
  BUILD=(xcodebuild -project "$EXPORT/export.xcodeproj" -target "$PRODUCT" -configuration Release
    SYMROOT="$EXPORT/build" OBJROOT="$EXPORT/obj")
else
  # The app's scheme only: GameAssembly is built as its dependency (3-S design v3, R2-3).
  BUILD=(xcodebuild -project "$EXPORT/export.xcodeproj" -scheme "$PRODUCT" -configuration Release
    -destination 'generic/platform=macOS' -derivedDataPath "$EXPORT/dd")
fi
DEVELOPER_DIR="$MAC_XCODE" run_limited mac-xcodebuild 3600 900 "$PRIVATE/xcodebuild.log" "$PRIVATE/xcodebuild.log" \
  "${BUILD[@]}" "${SIGNING[@]}" build \
  || { TEAM=""; echo "  build: failed ($(grep -c 'error:' "$PRIVATE/xcodebuild.log") error line(s))"
       grep -E 'error:|\.o\.tmp|Undefined symbols' "$PRIVATE/xcodebuild.log" | sed "s#$ACCOUNT_HOME#~#g" | sort -u | head -5
       fail "xcodebuild failed"; }
TEAM=""
# Where the .app went, from the build's own settings (3-S design v3, R2-3): not a fixed path.
PRODUCTS_DIR="$(DEVELOPER_DIR="$MAC_XCODE" "${BUILD[@]}" -showBuildSettings 2>/dev/null \
  | awk -F' = ' '$1 ~ /^ *BUILT_PRODUCTS_DIR$/ {print $2; exit}')"
[ -n "$PRODUCTS_DIR" ] || fail "xcodebuild -showBuildSettings gave no BUILT_PRODUCTS_DIR"
APP="$PRODUCTS_DIR/$PRODUCT.app"

echo "[layer 0] the .app"
[ -d "$APP" ] || fail "no $PRODUCT.app"
codesign --verify --deep --strict "$APP" 2>/dev/null || fail "codesign --verify failed"
# 3-E: the runtime flag and allow-jit as asked, and nothing else changed.
FLAGS="$(codesign -dv "$APP" 2>&1 | sed -n 's/.*flags=\(0x[0-9a-f]*\)(\([^)]*\)).*/\2/p' | head -1)"
if [ -n "$HARDENED" ]; then [[ "$FLAGS" == *runtime* ]] || fail "no hardened runtime flag ($FLAGS)"
else [[ "$FLAGS" != *runtime* ]] || fail "an unexpected hardened runtime flag ($FLAGS)"; fi
JIT="$(codesign -d --entitlements - --xml "$APP" 2>/dev/null | plutil -convert json -o - - | python3 -I -c 'import json,sys; print(1 if json.load(sys.stdin).get("com.apple.security.cs.allow-jit") is True else 0)')"
[ "$JIT" = "$([ "$HARDENED" = jit ] && echo 1 || echo 0)" ] || fail "allow-jit is $JIT for --hardened-runtime ${HARDENED:-none}"
echo "  code signature flags: ${FLAGS:-none}, allow-jit: $JIT"
codesign -d --entitlements - --xml "$APP" 2>/dev/null | plutil -convert json -o - - | python3 -I -c '
import json, sys
e = json.load(sys.stdin)
ok = all(e.get(k) is True for k in ("com.apple.security.app-sandbox", "com.apple.security.network.server",
                                    "com.apple.security.files.user-selected.read-write"))
print("  entitlements:", " ".join(sorted(k for k in e if k.startswith("com.apple.security."))), "ok" if ok else "MISSING")
sys.exit(0 if ok else 1)' || fail "the .app lacks the sandbox, network.server or user-selected.read-write"
[ "$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$APP/Contents/Info.plist")" == "$BUNDLE" ] || fail "bundle id"
[ "$(/usr/libexec/PlistBuddy -c 'Print :NTKTestBuildToken' "$APP/Contents/Info.plist")" == "$TOKEN" ] || fail "build token"
# The guard before the install block (when there is one) and before PlayerMain (review v1, R-11).
python3 -I - "$EXPORT/$PRODUCT/Main.cpp" <<'PY' || fail "Main.cpp has no VM guard before the install and PlayerMain"
import sys
t = open(sys.argv[1], encoding="utf-8").read()
g = t.find("native-toolkit test harness: VM guard (begin)")
i = t.find("native-toolkit: notification install (begin)")
m = t.find("return PlayerMain(argc, argv);")
sys.exit(0 if 0 <= g < m and (i < 0 or g < i) else 1)
PY
# The export hook embeds native-toolkit 2.0.0 (3-S design v3, 1.7 and R-6). An export right after another build
# target's compile once skipped the build steps silently (2026-12-02), so the .app is checked, not the log.
for fw in MacLibrary MacLibraryCApi; do
  f="$APP/Contents/Frameworks/$fw.framework"
  [ -d "$f" ] || fail "the .app has no $fw.framework (the export hook did not run; export again)"
  [ -L "$f/$fw" ] && [ -L "$f/Versions/Current" ] && [ -L "$f/Resources" ] \
    || fail "$fw.framework in the .app lost its symbolic links"
done
[ ! -e "$APP/Contents/Frameworks/UnityMacPlugin.framework" ] || fail "the .app still has 1.x's UnityMacPlugin.framework"
# The architecture asked for (stage 4 item 5, G-2): the executable has exactly that slice, and the engine and the
# two frameworks have it (the frameworks are universal).
EXE_ARCHS="$(lipo -archs "$APP/Contents/MacOS/$PRODUCT")"
[ "$EXE_ARCHS" = "$ARCH" ] || fail "the executable's architectures are '$EXE_ARCHS', not $ARCH"
ARCH_FILES=("$APP/Contents/Frameworks/UnityPlayer.dylib" "$APP/Contents/Frameworks/MacLibrary.framework/MacLibrary"
  "$APP/Contents/Frameworks/MacLibraryCApi.framework/MacLibraryCApi")
[ "$BACKEND" = il2cpp ] && ARCH_FILES+=("$APP/Contents/Frameworks/GameAssembly.dylib")
ARCH_LINE="executable $EXE_ARCHS"
for f in "${ARCH_FILES[@]}"; do
  [ -f "$f" ] || fail "no $(basename "$f") in the .app"
  [[ " $(lipo -archs "$f") " == *" $ARCH "* ]] || fail "$(basename "$f") has no $ARCH slice ($(lipo -archs "$f"))"
  ARCH_LINE="$ARCH_LINE, $(basename "$f") $(lipo -archs "$f")"
done
echo "  architecture: $ARCH_LINE"
# What the export actually compiled, not the profile's name (implementation review v1, Codex C-4).
case "$SETUP_LINE" in
  *"(skip: True)"*) SKIP_INSTALL=1 ;;
  *"(skip: False)"*) SKIP_INSTALL=0 ;;
  *) fail "the export hook's line does not say whether the install was skipped" ;;
esac
python3 -I - "$EXPORT/$PRODUCT/Main.cpp" "$SKIP_INSTALL" <<'PY' || fail "Main.cpp's install block is not as the profile asks"
import sys
t = open(sys.argv[1], encoding="utf-8").read()
blocks = t.count("native-toolkit: notification install (begin)")
calls = t.count("(void)ntk_notification_install();")
want = 0 if sys.argv[2] == "1" else 1
print(f"  Main.cpp install blocks: {blocks} (want {want})")
sys.exit(0 if blocks == want and calls == want else 1)
PY
if [ "$BACKEND" = il2cpp ]; then
  ga="$APP/Contents/Frameworks/GameAssembly.dylib"
  [ -f "$ga" ] || fail "no GameAssembly.dylib"
  rpaths="$(otool -l "$ga" | awk '/LC_RPATH/{f=1} f&&/ path /{print $2; f=0}' | tr '\n' ' ')"
  echo "  GameAssembly.dylib: archs=$(lipo -archs "$ga") rpaths=$rpaths"
  otool -L "$ga" | grep -q '@rpath/MacLibraryCApi.framework' || fail "GameAssembly.dylib does not link MacLibraryCApi"
  # Recorded, not checked: native-toolkit's G-7 found GameAssembly resolves @rpath through the app's own run
  # paths without an LC_RPATH of its own; the launch in the VM is what proves it (3-S design v3, R-6, R2-4/5).
fi
echo "  bundle id, build token, VM guard, MacLibrary and MacLibraryCApi (with their links), Main.cpp: ok"
if [ "$BUILD_ONLY" = 1 ]; then
  echo "[out] Build/verify_unity_mac/$STAMP-$WHERE/ (--build-only: no VM was touched)"
  exit 0
fi

# --- The VM -------------------------------------------------------------------------------------

vm_lock_take
vm_start
vm_qualify
vm_prepare | grep '^NTK-VM' | sed 's/^/  /'
echo "[vm] copying the .app and the helper"
COPYFILE_DISABLE=1 tar -C "$(dirname "$APP")" -cf - "$PRODUCT.app" | vm_ssh "tar -xf - -C \"$RD\""
COPYFILE_DISABLE=1 tar -C "$ROOT/Tools~/MacUiTests" -cf - NtkMacUiTestHost NtkMacUiTests NtkMacUiTests.xcodeproj \
  | vm_ssh "tar -xf - -C \"$RD/ui\""
vm_unregister_outside | sed 's/^/  /'
vm_prepare_notifications | sed 's/^/  /'
VM_APP_PATH="$(vm_ssh "cd \"$RD/$PRODUCT.app\" && pwd -P")"

echo "[vm] building the helper"
vm_script '
cd "$RD/ui" && limited 900 xcodebuild -project NtkMacUiTests.xcodeproj -scheme NtkMacUiTests -destination platform=macOS \
  -derivedDataPath "$RD/dd" build-for-testing CODE_SIGN_IDENTITY=- > "$RD/helper-build.log" 2>&1 \
  && echo "NTK-VM helper built" || { grep -E "error:" "$RD/helper-build.log" | head -5; echo "NTK-VM helper build failed"; exit 1; }' \
  | sed 's/^/  /'

# V-12: the helper's guards as plain XCTests in the VM, before anything is pressed.
echo "[vm] the helper's guard tests"
vm_script '
xr="$(ls "$RD"/dd/Build/Products/*.xctestrun | head -1)"
cd "$RD/ui" && limited 300 xcodebuild test-without-building -xctestrun "$xr" -destination platform=macOS \
  -only-testing:NtkMacUiTests/GuardTests > "$RD/guard.log" 2>&1
grep -aE "Executed [0-9]+ tests?, with|error:" "$RD/guard.log" | sort -u | head -5' | sed 's/^/  /' | tee "$OUT/guard-tests.txt"
grep -qE 'Executed 4 tests, with 0 failures' "$OUT/guard-tests.txt" || fail "the helper's guard tests did not pass"

# One pass: a new run id and port, the same .app (HM-7: the runs before and after the permission use the same copy;
# review v1, Codex C-2), the helper started first, then the player; the gate on its results. $1 index, $2 steps,
# $3 "normal" or "wrong-copy" (V-10: a second copy at another path is opened; the helper must refuse it).
run_pass() {
  local index="$1" steps="$2" mode="$3" run port reset=0 open_path ready i
  run="$(H new-id)"; port=$((47000 + RANDOM % 900))
  PASS_OUT="$OUT/pass-$index"; mkdir -p "$PASS_OUT"
  echo "[pass $index] $mode steps=$steps"
  # The runs before the permission (HM-7): the stage 2 steps, and the Notification table's MN-1/1b/2 (stage 3-R).
  case ",$steps," in *:permission-before-*|*,1:mn-1,*|*,1:mn-1b,*|*,1:mn-2,*) reset=1 ;; esac
  vm_script '
stop_player || true
rm -rf "$HARNESS_DIR" "$CONTAINER/Logs/ntk-player.log"
rm -f "$HOME/Library/Logs/DiagnosticReports/$PRODUCT"* 2>/dev/null
echo "NTK-VM pass prepared"' | sed 's/^/  /'
  [ "$reset" = 0 ] || vm_reset_permission | sed 's/^/  /'
  # The panel fixture (the helper's SystemUI.PanelFixture; the Dialog item table, section 2): made anew per pass,
  # by the host, because the sandboxed helper cannot (design v3, HM-5).
  fixture="/private/tmp/ntk-uitest-$run"
  vm_script '
fx="'"$fixture"'"
rm -rf /private/tmp/ntk-uitest-* 2>/dev/null
mkdir -p "$fx/dirA" "$fx/dirB" && printf "a\n" > "$fx/a.txt" && printf "b\n" > "$fx/b.txt" && printf "# n\n" > "$fx/note.md" \
  && printf "d\n" > "$fx/default.txt" \
  && printf "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==" | /usr/bin/base64 -D > "$fx/pic.png" \
  && echo "NTK-VM fixture made" || { echo "NTK-VM fixture failed"; exit 1; }' | sed 's/^/  /'
  open_path="$RD/$PRODUCT.app"
  if [ "$mode" = wrong-copy ]; then
    vm_ssh "rm -rf \"$RD/other\" && mkdir -p \"$RD/other\" && cp -R \"$RD/$PRODUCT.app\" \"$RD/other/\""
    open_path="$RD/other/$PRODUCT.app"
  fi

  vm_script '
xr="$(ls "$RD"/dd/Build/Products/*.xctestrun | head -1)"
cat > "$RD/helper-'"$index"'.sh" <<SH
cd "$RD/ui"
TEST_RUNNER_NTK_PORT='"$port"' TEST_RUNNER_NTK_RUN='"$run"' TEST_RUNNER_NTK_BUNDLE='"$BUNDLE"' \
TEST_RUNNER_NTK_APP_PATH='"$VM_APP_PATH"' TEST_RUNNER_NTK_TOKEN='"$TOKEN"' TEST_RUNNER_NTK_APP_NAME='"$APP_NAME"' \
TEST_RUNNER_NTK_LIMIT='"$((RUN_LIMIT + 300))"' \
xcodebuild test-without-building -xctestrun "$xr" -destination platform=macOS \
  -only-testing:NtkMacUiTests/DriverUITests/test_drive -test-timeouts-enabled NO \
  -resultBundlePath "$RD/helper-'"$index"'.xcresult" > "$RD/helper-'"$index"'.log" 2>&1
echo \$? > "$RD/helper-'"$index"'.exit"
SH
nohup /bin/bash "$RD/helper-'"$index"'.sh" > /dev/null 2>&1 < /dev/null &
echo $! > "$RD/helper-'"$index"'.pid"
echo "NTK-VM helper started"' | sed 's/^/  /'

  ready=0
  for i in $(seq 1 90); do
    if vm_ssh "grep -aq '^\[NTK-MAC-UI\] ready $port\$' \"$RD/helper-$index.log\" 2>/dev/null"; then ready=1; break; fi
    vm_ssh "test -f \"$RD/helper-$index.exit\"" && break
    sleep 2
  done
  [ "$ready" = 1 ] || { vm_ssh "grep -a 'NTK-MAC-UI\|error' \"$RD/helper-$index.log\" | tail -5" || true; fail "the helper did not say ready"; }
  echo "  helper ready; opening the player"
  # The sandboxed player writes no Player.log of its own where the host looks: -logFile puts it in the container
  # (a cold-started generation gets no arguments and logs nowhere).
  vm_ssh "open -n \"$open_path\" --args -ntkRun $run -ntkPort $port -ntkSteps '$steps' -ntkToken $TOKEN \
-ntkFixture $fixture -logFile \"$CONTAINER/Logs/ntk-player.log\""

  # The pass ends at done, at the helper's end, at the run limit (a failure whatever comes later; review v1,
  # Codex C-1), or when no player has run for 60 s (it ended without results, R-7; a cold start leaves seconds).
  local start state s_done s_helper s_player gone_since="" problem=""
  start=$(date +%s)
  while true; do
    state="$(vm_ssh "f=\"$HARNESS_DIR/results-$run.json\"; d=no; [ -f \"\$f\" ] && grep -q '\"done\":true' \"\$f\" && d=done; \
h=no; [ -f \"$RD/helper-$index.exit\" ] && h=exited; p=gone; pgrep -x $PRODUCT >/dev/null && p=running; echo \"\$d \$h \$p\"")"
    read -r s_done s_helper s_player <<< "$state"
    [ "$s_done" == done ] && break
    [ "$s_helper" == exited ] && { problem="the helper ended before the player was done"; break; }
    [ $(($(date +%s) - start)) -lt "$RUN_LIMIT" ] || { problem="the run limit ($RUN_LIMIT s) passed"; break; }
    if [ "$s_player" == running ]; then gone_since=""
    elif [ -z "$gone_since" ]; then gone_since=$(date +%s)
    elif [ $(($(date +%s) - gone_since)) -ge 60 ]; then problem="no player ran for 60 s before done"; break; fi
    sleep 5
  done
  [ -z "$problem" ] || echo "  $problem"
  for i in $(seq 1 30); do vm_ssh "test -f \"$RD/helper-$index.exit\"" && break; sleep 2; done
  vm_script 'stop_player || true' > /dev/null

  vm_ssh "cat \"$HARNESS_DIR/results-$run.json\" 2>/dev/null" > "$PASS_OUT/results-$run.json" || true
  vm_ssh "cat \"$RD/helper-$index.log\" 2>/dev/null" > "$PRIVATE/helper-$index.log" || true
  local helper_exit
  helper_exit="$(vm_ssh "cat \"$RD/helper-$index.exit\" 2>/dev/null" || echo none)"
  # The VM's own paths only (no label of Notification Center is printed by the helper; design v3, privacy).
  grep -aE '^\[NTK-MAC-UI\]|Test Case|Executed [0-9]+ test|TEST EXECUTE|error:|failed|Failure|Assertion' \
    "$PRIVATE/helper-$index.log" > "$PASS_OUT/helper-lines.txt" || true
  vm_ssh "cat \"$CONTAINER/Logs/ntk-player.log\" 2>/dev/null" > "$PASS_OUT/player.log" || true
  [ -s "$PASS_OUT/player.log" ] || echo "  (no player log in the container)"
  vm_ssh "for f in \$(ls -t \"\$HOME/Library/Logs/DiagnosticReports/\" 2>/dev/null | grep '^$PRODUCT' | head -3); do \
echo \"== \$f\"; cat \"\$HOME/Library/Logs/DiagnosticReports/\$f\"; done" > "$PASS_OUT/crash-reports.txt" || true
  [ -s "$PASS_OUT/crash-reports.txt" ] && echo "  the player crashed: crash-reports.txt" || rm -f "$PASS_OUT/crash-reports.txt"

  echo "  [gate]"
  if [ "$mode" = wrong-copy ]; then
    # V-10: the helper refuses the other copy before READY: its test fails with "copy wrong-app" and nothing passes.
    if [ "$helper_exit" != 0 ] && grep -q 'copy wrong-app' "$PRIVATE/helper-$index.log" \
       && ! grep -q '"outcome":"pass"' "$PASS_OUT/results-$run.json" 2>/dev/null; then
      echo "  gate: passed (the helper refused the copy at another path)" | tee "$PASS_OUT/gate.txt"
    else
      echo "  gate: FAILED (the copy at another path was not refused)" | tee "$PASS_OUT/gate.txt"
      CODE=1
    fi
    return 0
  fi
  H gate --results "$PASS_OUT/results-$run.json" --run "$run" --steps "$steps" --helper-log "$PRIVATE/helper-$index.log" \
    --helper-exit "$helper_exit" | sed 's/^/  /' | tee "$PASS_OUT/gate.txt" || CODE=1
  if [ -n "$problem" ]; then
    echo "  GATE: $problem" | tee -a "$PASS_OUT/gate.txt"
    CODE=1
  fi
}

CODE=0
if [ "$WRONG_COPY" = 1 ]; then
  run_pass 1 "1:ping" wrong-copy
else
  i=0
  for steps in "${PASSES[@]}"; do
    i=$((i + 1))
    run_pass "$i" "$steps" normal
  done
fi
vm_finish
echo "[result] $([ "$CODE" = 0 ] && echo passed || echo FAILED)"
echo "[out] Build/verify_unity_mac/$STAMP-$WHERE/"
exit "$CODE"
