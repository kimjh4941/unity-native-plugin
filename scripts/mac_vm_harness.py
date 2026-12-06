#!/usr/bin/env python3
"""The Python half of scripts/verify_unity_mac.sh (artifact/topics/macos-c-abi-2, VM test harness design v3).

  new-id                                   32 lower-case hex digits (a run id or a build token)
  tart-check --vm <name>                   ps -axo args= on stdin: exactly one `tart run <name>` with --no-clipboard,
                                           without --dir or --net-bridged (exit 1 and the problems otherwise)
  qualify --facts <file> --vm <name> --where vm|vm26 --tart-config <file> --id-out <file>
                                           the VM's facts (key=value lines, `account=type|authenticated`) against
                                           the VM's profile; prints item names and ok/FAILED only (no raw values),
                                           writes "<uuid>\\t<boottime>\\t<session>" to --id-out, exit 1 on a failure
  expected --steps <steps>                 the items the gate expects, "<gen> <id>" a line
  gate --results <json> --run <id> --steps <steps> --helper-log <file> --helper-exit <code>
                                           HM-4: every expected item passed in its generation, done, the run's own
                                           file, the helper's one test passed, exit 0, BYE; exit 1 otherwise

Ported from native-toolkit 88d5b87e scripts/mac_ui_runner.py (tart_run_problems, vm_qualification, VM_PROFILES:
1730-1790, 249-270). The raw facts never leave the private folder the shell made; only item names are printed.
"""

import argparse
import hashlib
import json
import re
import secrets
import sys

# native-toolkit 88d5b87e scripts/mac_ui_runner.py:249-270 (the SHA-256 of each VM's IOPlatformUUID; the raw value
# never goes into a repository).
VM_PROFILES = {
    "vm": {"name": "ntk-macos-15-new",
           "uuidSha256": "312580403526421032b40fadb9abc1de8ec6989094f6ec1d423240d1c7257d8e",
           "os": ("15.8.3", "24H241"), "xcode": ("26.3", "17C529")},
    "vm26": {"name": "ntk-macos-26",
             "uuidSha256": "98f721491be2debd258564157fd5ae2b386d5919969164f17af755e508a3a7f9",
             "os": ("26.6.2", "25G83"), "xcode": ("26.6", "17F113")},
}
ALLOWED_ACCOUNT_TYPES = {"com.apple.account.HolidayCalendar": True, "com.apple.account.OnMyDevice": False,
                         "com.apple.account.iTunesStore": False}
HEX32 = re.compile(r"[0-9a-f]{32}")
UUID = re.compile(r"[0-9A-F]{8}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{12}")
STEP = re.compile(r"([1-9][0-9]*):([a-z0-9]+(?:-[a-z0-9]+)*)")


def tart_run_problems(ps_lines, vm):
    runs = []
    for line in ps_lines.splitlines():
        args = line.split()
        if len(args) < 3:
            continue
        exe = args[0]
        if not (exe.endswith("/tart") or exe == "tart" or exe.endswith("/tart.app/Contents/MacOS/tart")):
            continue
        if args[1] == "run" and args[2] == vm:
            runs.append(args)
    if len(runs) != 1:
        return [f"expected exactly one `tart run {vm}` process, found {len(runs)}"]
    args = runs[0]
    problems = []
    if "--no-clipboard" not in args:
        problems.append("tart run lacks --no-clipboard")
    for flag in ("--dir", "--net-bridged"):
        if any(a == flag or a.startswith(flag + "=") for a in args):
            problems.append(f"tart run has {flag}")
    return problems


def read_facts(path):
    facts = {"accounts": []}
    with open(path, encoding="utf-8") as f:
        for line in f:
            key, _, value = line.rstrip("\n").partition("=")
            if key == "account":
                kind, _, authenticated = value.partition("|")
                facts["accounts"].append({"type": kind, "authenticated": authenticated})
            elif key:
                facts[key] = value
    return facts


def qualification(facts, where):
    profile = VM_PROFILES[where]
    get = facts.get
    accounts = get("accounts")
    accounts_ok = isinstance(accounts, list) and bool(accounts)
    for entry in accounts or []:
        kind = entry.get("type")
        if kind not in ALLOWED_ACCOUNT_TYPES or entry.get("authenticated") not in ("0", "1") or \
                (entry.get("authenticated") == "1" and not ALLOWED_ACCOUNT_TYPES[kind]):
            accounts_ok = False
    mac = (get("macAddress") or "").lower()
    return [
        ("tartRunArgs", get("tartProblems") == []),
        ("hvVmmPresent", get("hvVmmPresent") == "1"),
        ("hwModelVirtualMac", (get("hwModel") or "").startswith("VirtualMac")),
        ("osVersion", (get("osVersion"), get("osBuild")) == profile["os"]),
        ("noAppleAccount", get("mobileMeAccounts") == "absent"),
        ("accountsOnlySystem", accounts_ok),
        ("noSharedFolder", get("virtiofsMounts") == "0"),
        ("tartIsThePeer", re.fullmatch(r"[0-9a-f]{2}(:[0-9a-f]{2}){5}", mac) is not None and
         (get("tartMacAddress") or "").lower() == mac),
        ("xcode", (get("xcodeVersion"), get("xcodeBuild")) == profile["xcode"]),
        # The helper reads English labels only (the permission prompt, Notification Center's Options).
        ("language", get("language") == "en-US"),
        ("identity", UUID.fullmatch(get("platformUUID") or "") is not None and
         re.fullmatch(r"[1-9][0-9]{8,11}", get("vmBoottime") or "") is not None and
         UUID.fullmatch(get("bootSession") or "") is not None),
        ("pinnedUUID", hashlib.sha256((get("platformUUID") or "").encode()).hexdigest() == profile["uuidSha256"]),
    ]


def parse_steps(text):
    steps = []
    previous = 1
    for part in text.split(","):
        m = STEP.fullmatch(part)
        if not m:
            raise ValueError(f"not a step: {part!r}")
        gen = int(m.group(1))
        if (not steps and gen != 1) or gen < previous or gen > previous + 1 or (gen, m.group(2)) in steps:
            raise ValueError(f"bad step order at {part!r}")
        previous = gen
        steps.append((gen, m.group(2)))
    return steps


def gate(results, run, steps, helper_log, helper_exit):
    """The problems of HM-4's gate; an empty list passes."""
    problems = []
    if not isinstance(results, dict):
        return ["no results file"]
    if results.get("run") != run:
        problems.append("the results are of another run")
    if results.get("done") is not True:
        problems.append("the results are not done")
    last = max(g for g, _ in steps)
    gens = [g.get("gen") for g in results.get("generations", []) if isinstance(g, dict)]
    if gens != list(range(1, last + 1)):
        problems.append(f"generations {gens}, expected 1..{last}")
    items = [i for i in results.get("items", []) if isinstance(i, dict)]
    seen = {}
    for item in items:
        key = (item.get("gen"), item.get("id"))
        if key in seen:
            problems.append(f"item {key[1]} of gen {key[0]} appears twice")
        seen[key] = item
    for gen, name in steps:
        item = seen.get((gen, name))
        if item is None:
            problems.append(f"missing: {gen}:{name}")
        elif item.get("outcome") != "pass":
            problems.append(f"{item.get('outcome')}: {gen}:{name} ({item.get('detail', '')})")
    for (gen, name), item in seen.items():
        if (gen, name) not in steps:
            problems.append(f"unexpected item {gen}:{name} {item.get('outcome')} ({item.get('detail', '')})")
    if not items:
        problems.append("no items")
    if helper_exit != "0":
        problems.append(f"the helper's xcodebuild exited {helper_exit}")
    log = helper_log
    if not re.search(r"Executed 1 test, with 0 failures", log):
        problems.append("the helper did not pass exactly one test")
    if "Test Case '-[NtkMacUiTests.DriverUITests test_drive]' passed" not in log:
        problems.append("test_drive did not pass")
    if not re.search(r"^\[NTK-MAC-UI\] bye ", log, re.M):
        problems.append("the helper did not get BYE")
    return problems


def main(argv):
    parser = argparse.ArgumentParser()
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("new-id")
    tc = sub.add_parser("tart-check")
    tc.add_argument("--vm", required=True)
    q = sub.add_parser("qualify")
    q.add_argument("--facts", required=True)
    q.add_argument("--vm", required=True)
    q.add_argument("--where", required=True, choices=sorted(VM_PROFILES))
    q.add_argument("--tart-config", required=True)
    q.add_argument("--ps", required=True)
    q.add_argument("--id-out", required=True)
    e = sub.add_parser("expected")
    e.add_argument("--steps", required=True)
    g = sub.add_parser("gate")
    g.add_argument("--results", required=True)
    g.add_argument("--run", required=True)
    g.add_argument("--steps", required=True)
    g.add_argument("--helper-log", required=True)
    g.add_argument("--helper-exit", required=True)
    args = parser.parse_args(argv)

    if args.command == "new-id":
        print(secrets.token_hex(16))
        return 0
    if args.command == "tart-check":
        problems = tart_run_problems(sys.stdin.read(), args.vm)
        for p in problems:
            print(f"tart: {p}", file=sys.stderr)
        return 1 if problems else 0
    if args.command == "qualify":
        facts = read_facts(args.facts)
        with open(args.ps, encoding="utf-8") as f:
            facts["tartProblems"] = tart_run_problems(f.read(), args.vm)
        try:
            with open(args.tart_config, encoding="utf-8") as f:
                facts["tartMacAddress"] = json.load(f).get("macAddress", "")
        except (OSError, ValueError):
            facts["tartMacAddress"] = ""
        items = qualification(facts, args.where)
        for name, ok in items:
            print(f"  {name}: {'ok' if ok else 'FAILED'}")
        if not all(ok for _, ok in items):
            return 1
        with open(args.id_out, "w", encoding="utf-8") as f:
            f.write(f"{facts['platformUUID']}\t{facts['vmBoottime']}\t{facts['bootSession']}\n")
        return 0
    if args.command == "expected":
        for gen, name in parse_steps(args.steps):
            print(gen, name)
        return 0
    if args.command == "gate":
        try:
            with open(args.results, encoding="utf-8") as f:
                results = json.load(f)
        except (OSError, ValueError):
            results = None
        try:
            with open(args.helper_log, encoding="utf-8", errors="replace") as f:
                log = f.read()
        except OSError:
            log = ""
        problems = gate(results, args.run, parse_steps(args.steps), log, args.helper_exit)
        for item in (results or {}).get("items", []) if isinstance(results, dict) else []:
            print(f"  {item.get('gen')}:{item.get('id')} {item.get('outcome')} {item.get('detail', '')}".rstrip())
        for p in problems:
            print(f"  GATE: {p}")
        print("  gate: " + ("passed" if not problems else "FAILED"))
        return 0 if not problems else 1
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
