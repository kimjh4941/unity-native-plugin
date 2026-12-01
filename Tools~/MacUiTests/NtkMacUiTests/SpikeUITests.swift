// Stage 2 spike (V-1, V-2): run once in the VM. Not the helper yet.
//  1. Can this sandboxed runner listen on 127.0.0.1? (expected: no; it has network.client only)
//  2. Can it connect to the Unity player listening on TEST_RUNNER_NTK_PORT, and exchange one line?
//  3. Can it see the running player by bundle id (XCUIApplication and NSRunningApplication)?
import AppKit
import XCTest

final class SpikeUITests: XCTestCase {
    func test_spike() throws {
        let env = ProcessInfo.processInfo.environment
        let bundle = env["NTK_BUNDLE"] ?? "com.jonghyunkim.nativetoolkit.mactest"
        let port = UInt16(env["NTK_PORT"] ?? "0") ?? 0
        print("[NTK-SPIKE] listen: \(tryListen())")
        print("[NTK-SPIKE] connect: \(tryConnect(port: port))")
        let running = NSRunningApplication.runningApplications(withBundleIdentifier: bundle)
        print("[NTK-SPIKE] running: \(running.count) \(running.map { "pid=\($0.processIdentifier) url=\($0.bundleURL?.path ?? "nil")" })")
        let app = XCUIApplication(bundleIdentifier: bundle)
        print("[NTK-SPIKE] xcui state: \(app.state.rawValue) windows: \(app.windows.count)")
    }

    private func tryListen() -> String {
        let fd = socket(AF_INET, SOCK_STREAM, 0)
        guard fd >= 0 else { return "socket errno=\(errno)" }
        defer { close(fd) }
        var addr = sockaddr_in()
        addr.sin_family = sa_family_t(AF_INET)
        addr.sin_addr.s_addr = inet_addr("127.0.0.1")
        addr.sin_port = 0
        let b = withUnsafePointer(to: &addr) { $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { Darwin.bind(fd, $0, socklen_t(MemoryLayout<sockaddr_in>.size)) } }
        if b != 0 { return "bind errno=\(errno)" }
        if Darwin.listen(fd, 1) != 0 { return "listen errno=\(errno)" }
        return "ok"
    }

    private func tryConnect(port: UInt16) -> String {
        guard port != 0 else { return "no port" }
        let fd = socket(AF_INET, SOCK_STREAM, 0)
        guard fd >= 0 else { return "socket errno=\(errno)" }
        defer { close(fd) }
        var addr = sockaddr_in()
        addr.sin_family = sa_family_t(AF_INET)
        addr.sin_addr.s_addr = inet_addr("127.0.0.1")
        addr.sin_port = port.bigEndian
        var last: Int32 = 0
        for _ in 0..<30 {
            let c = withUnsafePointer(to: &addr) { $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { Darwin.connect(fd, $0, socklen_t(MemoryLayout<sockaddr_in>.size)) } }
            if c == 0 {
                let hello = "HELLO-FROM-RUNNER\n"
                _ = hello.withCString { write(fd, $0, strlen($0)) }
                var buf = [UInt8](repeating: 0, count: 256)
                let n = read(fd, &buf, 255)
                return n > 0 ? "ok reply=\(String(decoding: buf[0..<n], as: UTF8.self).trimmingCharacters(in: .whitespacesAndNewlines))" : "ok no reply (\(n))"
            }
            last = errno
            Thread.sleep(forTimeInterval: 1)
        }
        return "connect errno=\(last)"
    }
}
