#!/usr/bin/env python3
"""Tests of scripts/mac_vm_harness.py (VM test harness design v3, V-9: the gate never passes a stale, partial or
failed run; and the qualification's refusals). Run: python3 -I -B scripts/test_mac_vm_harness.py"""

import copy
import hashlib
import os
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mac_vm_harness as h  # noqa: E402

RUN = "0123456789abcdef0123456789abcdef"
STEPS = h.parse_steps("1:ping,1:cold-arm,2:cold-landed")
GOOD = {
    "run": RUN,
    "generations": [{"gen": 1, "pid": 10, "source": "args"}, {"gen": 2, "pid": 11, "source": "file"}],
    "items": [
        {"id": "ping", "gen": 1, "outcome": "pass", "detail": ""},
        {"id": "cold-arm", "gen": 1, "outcome": "pass", "detail": ""},
        {"id": "cold-landed", "gen": 2, "outcome": "pass", "detail": ""},
    ],
    "done": True,
}
LOG = ("Test Case '-[NtkMacUiTests.DriverUITests test_drive]' started.\n"
       "[NTK-MAC-UI] bye gen=2 connections=2 handled=2\n"
       "Test Case '-[NtkMacUiTests.DriverUITests test_drive]' passed (3.1 seconds).\n"
       "\t Executed 1 test, with 0 failures (0 unexpected) in 3.1 (3.1) seconds\n")


def results(**change):
    r = copy.deepcopy(GOOD)
    r.update(change)
    return r


class Gate(unittest.TestCase):
    def test_a_complete_run_passes(self):
        self.assertEqual([], h.gate(GOOD, RUN, STEPS, LOG, "0"))

    def test_a_stale_file_of_another_run_fails(self):
        self.assertIn("the results are of another run", h.gate(results(run="f" * 32), RUN, STEPS, LOG, "0"))

    def test_no_file_fails(self):
        self.assertEqual(["no results file"], h.gate(None, RUN, STEPS, LOG, "0"))

    def test_a_run_stopped_midway_fails(self):
        partial = results(done=False, generations=GOOD["generations"][:1], items=GOOD["items"][:2])
        problems = h.gate(partial, RUN, STEPS, LOG, "0")
        self.assertIn("the results are not done", problems)
        self.assertIn("missing: 2:cold-landed", problems)
        self.assertTrue(any(p.startswith("generations") for p in problems))

    def test_a_skip_or_fail_fails(self):
        for outcome in ("skip", "fail"):
            items = copy.deepcopy(GOOD["items"])
            items[0]["outcome"] = outcome
            self.assertTrue(any(p.startswith(f"{outcome}: 1:ping") for p in h.gate(results(items=items), RUN, STEPS, LOG, "0")))

    def test_an_item_in_the_wrong_generation_fails(self):
        items = copy.deepcopy(GOOD["items"])
        items[2]["gen"] = 1
        problems = h.gate(results(items=items), RUN, STEPS, LOG, "0")
        self.assertIn("missing: 2:cold-landed", problems)
        self.assertTrue(any(p.startswith("unexpected item 1:cold-landed") for p in problems))

    def test_a_duplicate_item_fails(self):
        items = copy.deepcopy(GOOD["items"]) + [copy.deepcopy(GOOD["items"][0])]
        self.assertTrue(any("appears twice" in p for p in h.gate(results(items=items), RUN, STEPS, LOG, "0")))

    def test_a_failed_helper_fails_even_with_all_items_passed(self):
        self.assertIn("the helper's xcodebuild exited 65", h.gate(GOOD, RUN, STEPS, LOG, "65"))
        self.assertIn("the helper's xcodebuild exited none", h.gate(GOOD, RUN, STEPS, LOG, "none"))
        failed = LOG.replace("passed (3.1", "failed (3.1").replace("0 failures", "1 failure")
        problems = h.gate(GOOD, RUN, STEPS, failed, "0")
        self.assertIn("test_drive did not pass", problems)
        self.assertIn("the helper did not pass exactly one test", problems)

    def test_no_bye_fails(self):
        self.assertIn("the helper did not get BYE", h.gate(GOOD, RUN, STEPS, LOG.replace("[NTK-MAC-UI] bye", "x"), "0"))


class Steps(unittest.TestCase):
    def test_bad_lists_are_refused(self):
        for bad in ("2:a", "1:a,3:b", "1:a,2:b,1:c", "1:a,1:a", "1:A", "a", "0:a"):
            with self.assertRaises(ValueError, msg=bad):
                h.parse_steps(bad)


class Qualification(unittest.TestCase):
    UUID = "00000000-0000-0000-0000-000000000001"

    def facts(self, **change):
        profile = dict(h.VM_PROFILES["vm"], uuidSha256=hashlib.sha256(self.UUID.encode()).hexdigest())
        facts = {
            "tartProblems": [], "hvVmmPresent": "1", "hwModel": "VirtualMac2,1", "osVersion": profile["os"][0],
            "osBuild": profile["os"][1], "mobileMeAccounts": "absent",
            "accounts": [{"type": "com.apple.account.OnMyDevice", "authenticated": "0"}],
            "virtiofsMounts": "0", "macAddress": "aa:bb:cc:dd:ee:ff", "tartMacAddress": "AA:BB:CC:DD:EE:FF",
            "xcodeVersion": profile["xcode"][0], "xcodeBuild": profile["xcode"][1], "language": "en-US",
            "platformUUID": self.UUID, "vmBoottime": "1764600000",
            "bootSession": "00000000-0000-0000-0000-0000000000AA",
        }
        facts.update(change)
        return facts, profile

    def failed(self, **change):
        facts, profile = self.facts(**change)
        saved = h.VM_PROFILES["vm"]
        h.VM_PROFILES["vm"] = profile
        try:
            return [name for name, ok in h.qualification(facts, "vm") if not ok]
        finally:
            h.VM_PROFILES["vm"] = saved

    def test_a_qualified_vm_passes(self):
        self.assertEqual([], self.failed())

    def test_this_mac_is_refused(self):
        self.assertIn("hvVmmPresent", self.failed(hvVmmPresent="0"))
        self.assertIn("hwModelVirtualMac", self.failed(hwModel="Mac15,3"))

    def test_another_vm_is_refused(self):
        self.assertIn("pinnedUUID", self.failed(platformUUID="00000000-0000-0000-0000-000000000002"))

    def test_shared_folder_clipboard_and_accounts_are_refused(self):
        self.assertIn("noSharedFolder", self.failed(virtiofsMounts="1"))
        self.assertIn("tartRunArgs", self.failed(tartProblems=["tart run lacks --no-clipboard"]))
        self.assertIn("noAppleAccount", self.failed(mobileMeAccounts="present"))
        self.assertIn("accountsOnlySystem", self.failed(accounts=[{"type": "com.apple.account.IMAP", "authenticated": "1"}]))

    def test_tart_run_arguments(self):
        ps = "/opt/homebrew/bin/tart run ntk-macos-15-new --no-graphics --no-clipboard\n"
        self.assertEqual([], h.tart_run_problems(ps, "ntk-macos-15-new"))
        self.assertTrue(h.tart_run_problems(ps.replace(" --no-clipboard", ""), "ntk-macos-15-new"))
        self.assertTrue(h.tart_run_problems(ps.replace("\n", " --dir=x:/tmp\n"), "ntk-macos-15-new"))
        self.assertTrue(h.tart_run_problems(ps + ps, "ntk-macos-15-new"))


if __name__ == "__main__":
    unittest.main()
