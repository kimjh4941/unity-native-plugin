#!/usr/bin/env python3
"""The one lock of the shared tart VMs on this Mac (ntk-macos-15-new, ntk-macos-26).

Two repositories drive the same VMs: native-toolkit (scripts/test_mac.sh) and unity-native-plugin
(verify_unity_mac.sh). A run logs in with `tart ip`, stops the VM's xcodebuild with pkill and clears
other apps' notification records, so two runs at once break each other. Whoever starts, boots, logs
into or stops one of the VMs holds this lock for the whole time, and nobody else touches a VM then.

The lock (the specification: macos-c-abi stage 2 working notes, 16.11; scripts/README.md):

  file      ~/.tart/ntk-vm.lock, ~ the home of the account (pwd), not $HOME. --lock (or, for
            the Python API, path=) names another file, for the self-tests only.
  lock      flock(2) LOCK_EX | LOCK_NB on that file, held by a process for as long as it uses a VM.
            The kernel releases it when that process ends in any way (exit, a signal, kill -9), so a
            holder that died leaves no lock behind: the next one simply takes it. macOS has no
            flock(1); Python's fcntl.flock and Perl's flock are flock(2).
  contents  one JSON object and a newline, written by the holder once it holds the lock:
            {"version": 1, "repo": "native-toolkit", "runId": "...", "pid": 123,
             "started": "2026-12-01T14:00:00Z"}
            repo is a name (letters, digits, . _ -), never a path. The contents only say who holds
            it; the flock alone decides. Stale contents (a holder killed with -9) mean nothing.

Usage (a shell, bash 3.2 included):
    python3 scripts/ntk_vm_lock.py hold --repo <name> --run-id <id> --pid <pid> --answer <file> --stop <file>
                                        [--lock <file>]
        Takes the lock and writes "held" to the answer file (whole, by a rename), then holds the
        lock until the stop file exists, the process <pid> (the caller's shell) is gone, its own
        parent changes, or it gets TERM, INT or HUP. Refused: writes "busy" there, the holder on
        stderr, and exits 75 at once. Start it in the background with --pid $$, wait for the answer
        file, and in the EXIT trap create the stop file and `wait` for it: no signal by number is
        needed (scripts/test_mac.sh never sends one on this Mac).
    python3 scripts/ntk_vm_lock.py status [--lock <file>]
        Exit 0 and "free", or 75 and the holder's contents.

Python: `with ntk_vm_lock.held("unity-native-plugin", run_id): ...` raises Busy (its .owner is the
holder's contents) when another holds the lock.
"""

import argparse
import datetime
import errno
import fcntl
import json
import os
import pwd
import re
import signal
import sys
import time
from contextlib import contextmanager

BUSY = 75  # EX_TEMPFAIL
NAME = re.compile(r"[A-Za-z0-9._-]{1,64}")
RUN_ID = re.compile(r"[A-Za-z0-9._:-]{1,80}")
POLL_SECONDS = 0.5


def default_path():
    """~/.tart/ntk-vm.lock of the account, whatever $HOME says."""
    return os.path.join(pwd.getpwuid(os.getuid()).pw_dir, ".tart", "ntk-vm.lock")


class Busy(Exception):
    def __init__(self, owner):
        super().__init__(f"the VMs are in use: {describe(owner)}")
        self.owner = owner


def describe(owner):
    if not isinstance(owner, dict):
        return "a holder that wrote nothing yet"
    return (f"repo {owner.get('repo', '?')}, run {owner.get('runId', '?')}, pid {owner.get('pid', '?')}, "
            f"since {owner.get('started', '?')}")


def _read_owner(fd):
    try:
        os.lseek(fd, 0, os.SEEK_SET)
        data = os.read(fd, 4096)
        owner = json.loads(data.decode("utf-8")) if data.strip() else None
        return owner if isinstance(owner, dict) else None
    except (OSError, ValueError, UnicodeDecodeError):
        return None


def _open(path):
    os.makedirs(os.path.dirname(path) or ".", mode=0o700, exist_ok=True)
    return os.open(path, os.O_RDWR | os.O_CREAT, 0o600)


def acquire(repo, run_id, pid=None, path=None):
    """The file descriptor that holds the lock, its contents written. Busy when another holds it."""
    if not NAME.fullmatch(repo or ""):
        raise ValueError("repo is a name of letters, digits, . _ - (never a path)")
    if not RUN_ID.fullmatch(run_id or ""):
        raise ValueError("malformed run id")
    fd = _open(path or default_path())
    try:
        fcntl.flock(fd, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except OSError as error:
        owner = _read_owner(fd)
        os.close(fd)
        if error.errno in (errno.EWOULDBLOCK, errno.EAGAIN):
            raise Busy(owner) from None
        raise
    owner = {"version": 1, "repo": repo, "runId": run_id, "pid": int(pid if pid is not None else os.getpid()),
             "started": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")}
    os.ftruncate(fd, 0)
    os.lseek(fd, 0, os.SEEK_SET)
    os.write(fd, (json.dumps(owner, sort_keys=True) + "\n").encode("utf-8"))
    os.fsync(fd)
    return fd


def release(fd):
    """Clears the contents and lets the lock go (closing would let it go too)."""
    try:
        os.ftruncate(fd, 0)
    except OSError:
        pass
    try:
        fcntl.flock(fd, fcntl.LOCK_UN)
    finally:
        os.close(fd)


@contextmanager
def held(repo, run_id, path=None):
    fd = acquire(repo, run_id, path=path)
    try:
        yield
    finally:
        release(fd)


def status(path=None):
    """(True, None) when free, (False, owner) when held."""
    fd = _open(path or default_path())
    try:
        try:
            fcntl.flock(fd, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError:
            return False, _read_owner(fd)
        fcntl.flock(fd, fcntl.LOCK_UN)
        return True, None
    finally:
        os.close(fd)


def _alive(pid):
    try:
        os.kill(pid, 0)
    except ProcessLookupError:
        return False
    except PermissionError:
        return True
    return True


def _answer(path, word):
    """The answer file, whole: written aside, then renamed into place."""
    if path:
        aside = f"{path}.{os.getpid()}"
        with open(aside, "w", encoding="utf-8") as answer:
            answer.write(word + "\n")
        os.replace(aside, path)


def hold(args):
    try:
        fd = acquire(args.repo, args.run_id, pid=args.pid, path=args.lock)
    except Busy as busy:
        print(f"Error: {busy}; nothing was started or logged into", file=sys.stderr)
        _answer(args.answer, "busy")
        return BUSY
    except (ValueError, OSError) as error:
        print(f"Error: {error}", file=sys.stderr)
        _answer(args.answer, "error")
        return 2
    stop = []
    for number in (signal.SIGTERM, signal.SIGINT, signal.SIGHUP):
        signal.signal(number, lambda *_: stop.append(1))
    parent = os.getppid()
    try:
        _answer(args.answer, "held")
        while (not stop and _alive(args.pid) and os.getppid() == parent
               and not (args.stop and os.path.exists(args.stop))):
            time.sleep(POLL_SECONDS)
    finally:
        release(fd)
    return 0


def main(argv):
    parser = argparse.ArgumentParser(description="The lock of the shared tart VMs (see the docstring).")
    commands = parser.add_subparsers(dest="command", required=True)
    take = commands.add_parser("hold")
    take.add_argument("--repo", required=True)
    take.add_argument("--run-id", required=True)
    take.add_argument("--pid", type=int, required=True)
    take.add_argument("--answer")
    take.add_argument("--stop")
    take.add_argument("--lock")
    look = commands.add_parser("status")
    look.add_argument("--lock")
    args = parser.parse_args(argv[1:])
    if args.command == "hold":
        return hold(args)
    free, owner = status(args.lock)
    print("free" if free else json.dumps(owner, sort_keys=True))
    return 0 if free else BUSY


if __name__ == "__main__":
    sys.exit(main(sys.argv))
