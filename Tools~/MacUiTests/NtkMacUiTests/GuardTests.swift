import XCTest

/// V-12 (VM test harness design v3): the helper's guards as pure functions, without any UI. scripts/verify_unity_mac.sh
/// runs this class in the VM (-only-testing:NtkMacUiTests/GuardTests) before it starts test_drive; a UI test bundle
/// never runs on the development Mac.
final class GuardTests: XCTestCase {
    func test_vm_needs_both_facts() {
        XCTAssertTrue(SystemUI.isVM(hvVmmPresent: 1, hwModel: "VirtualMac2,1"))
        XCTAssertFalse(SystemUI.isVM(hvVmmPresent: 0, hwModel: "VirtualMac2,1"))
        XCTAssertFalse(SystemUI.isVM(hvVmmPresent: 1, hwModel: "Mac15,3"))
        XCTAssertFalse(SystemUI.isVM(hvVmmPresent: nil, hwModel: "VirtualMac2,1"))
        XCTAssertFalse(SystemUI.isVM(hvVmmPresent: 1, hwModel: nil))
    }

    func test_this_machine_is_the_vm() {
        // The class runs only in the VM: the live facts must say so (they would say no on the development Mac).
        XCTAssertTrue(SystemUI.isVM())
    }

    func test_same_copy_needs_hello_and_the_hosts_values() {
        let running: (pid: pid_t, path: String) = (pid: 42, path: "/runs/a/NtkMacTest.app")
        let token = String(repeating: "a", count: 32)
        XCTAssertTrue(SystemUI.isSameCopy(running: running, helloPid: 42, helloPath: running.path, helloToken: token,
                                          expectedPath: running.path, expectedToken: token))
        // Another pid, another path (V-10), another token, or no expected value: refused.
        XCTAssertFalse(SystemUI.isSameCopy(running: running, helloPid: 43, helloPath: running.path, helloToken: token,
                                           expectedPath: running.path, expectedToken: token))
        XCTAssertFalse(SystemUI.isSameCopy(running: (pid: 42, path: "/runs/b/NtkMacTest.app"), helloPid: 42,
                                           helloPath: "/runs/b/NtkMacTest.app", helloToken: token,
                                           expectedPath: running.path, expectedToken: token))
        XCTAssertFalse(SystemUI.isSameCopy(running: running, helloPid: 42, helloPath: running.path,
                                           helloToken: String(repeating: "b", count: 32),
                                           expectedPath: running.path, expectedToken: token))
        XCTAssertFalse(SystemUI.isSameCopy(running: running, helloPid: 42, helloPath: running.path, helloToken: token,
                                           expectedPath: "", expectedToken: token))
    }

    func test_run_ids_and_request_keys() {
        XCTAssertTrue(DriverUITests.isHex32("0123456789abcdef0123456789abcdef"))
        XCTAssertFalse(DriverUITests.isHex32("0123456789ABCDEF0123456789ABCDEF"))
        XCTAssertFalse(DriverUITests.isHex32("0123"))
        XCTAssertEqual(DriverUITests.key("2:7", generation: 2), "2:7")
        XCTAssertNil(DriverUITests.key("1:7", generation: 2))
        XCTAssertNil(DriverUITests.key("2:0", generation: 2))
        XCTAssertNil(DriverUITests.key("02:7", generation: 2))
        XCTAssertNil(DriverUITests.key("2:7:1", generation: 2))
    }
}
