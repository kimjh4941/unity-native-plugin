import AppKit
import Darwin
import XCTest

/// The macOS UI helper in the VM (artifact/topics/macos-c-abi-2, VM test harness design v3): connects to the Unity
/// test player on 127.0.0.1 (the player listens, HM-1), checks that it is the host's copy (HM-3), and presses the
/// system screens the player asks for (HM-5) through `SystemUI`. scripts/verify_unity_mac.sh starts it in the VM
/// with -only-testing:NtkMacUiTests/DriverUITests/test_drive before it opens the player.
///
/// Environment (xcodebuild passes TEST_RUNNER_<name> as <name>):
/// - NTK_PORT: the port the player listens on.
/// - NTK_RUN: the run id (32 lower-case hex digits). A HELLO of another run fails the test.
/// - NTK_BUNDLE: the player's bundle id.
/// - NTK_APP_PATH, NTK_TOKEN: the .app the host put in the VM for this run and its build token (HM-3).
/// - NTK_APP_NAME: the player's name in Notification Center (default NtkMacTest).
/// - NTK_LIMIT: seconds to wait for BYE (default 1800; the host's run limit is shorter).
///
/// Lines: `HELLO <run> <gen> <bundle> <pid> <Base64 path> <token>` → `READY <run> <gen>`; `<gen>:<n> <cmd> …` →
/// `<gen>:<n> ok …|fail <reason>`; `BYE <run>` → `BYE ok`. Answers are kept by (generation, number): a request sent
/// again after a dropped connection is answered from memory, never pressed again. A HELLO of an older generation,
/// or of the same generation with another pid, is refused (HM-1).
///
/// Test-only commands: `ping` (→ ok pong), `fault drop-next` (V-7: the next request is handled, then the connection
/// is dropped once before its answer).
///
/// Privacy: nothing read from a screen is printed; failures are fixed words, and `SystemUI.lastDetail` names
/// counts and steps only.
final class DriverUITests: XCTestCase {
    private func log(_ text: String) {
        FileHandle.standardError.write(Data("[NTK-MAC-UI] \(text)\n".utf8))
    }

    /// For lines the host waits for: both streams, unbuffered (print may hold a line until the test ends).
    private func announce(_ text: String) {
        log(text)
        FileHandle.standardOutput.write(Data("[NTK-MAC-UI] \(text)\n".utf8))
    }

    override func setUp() {
        super.setUp()
        continueAfterFailure = false
    }

    private struct Banner {
        let title: String
        let subtitle: String?
        let body: String
        let previousPid: pid_t
        let armedAt: Date
    }

    func test_drive() throws {
        // HM-8: the VM first; nothing is read from the player or pressed elsewhere.
        guard case .ok = SystemUI.gate() else {
            XCTFail("not-vm")
            return
        }
        let env = ProcessInfo.processInfo.environment
        guard let portText = env["NTK_PORT"], let port = UInt16(portText), port >= 1024,
              let run = env["NTK_RUN"], Self.isHex32(run),
              let bundle = env["NTK_BUNDLE"], !bundle.isEmpty,
              let expectedPath = env["NTK_APP_PATH"], !expectedPath.isEmpty,
              let expectedToken = env["NTK_TOKEN"], Self.isHex32(expectedToken) else {
            XCTFail("bad-environment (scripts/verify_unity_mac.sh starts this test)")
            return
        }
        let appName = env["NTK_APP_NAME"].flatMap { $0.isEmpty ? nil : $0 } ?? "NtkMacTest"
        let limit = TimeInterval(env["NTK_LIMIT"] ?? "") ?? 1800
        let deadline = Date().addingTimeInterval(limit)
        announce("ready \(port)")

        var generation = 0
        var playerPid: pid_t = 0
        var answers: [String: String] = [:]
        var handled = 0
        var connections = 0
        var dropNext = false
        var banner: Banner?
        // XCUIApplication(bundleIdentifier:) throws "could not be found" for an app LaunchServices does not know yet:
        // the guard goes in once the player has said HELLO (the first VM run, 2026-12-02).
        var guarded = false

        while Date() < deadline {
            if let pending = banner {
                // HM-1: the click comes after the previous generation is gone (CApiApp.swift:207-211). While that
                // process still runs it may not have read "ok armed" (the write can fail): keep connecting, so it
                // sends the request again and gets the remembered answer (implementation review v1, Codex C-4).
                if Self.isRunning(pending.previousPid, bundle: bundle) {
                    guard Date() < pending.armedAt.addingTimeInterval(60) else {
                        XCTFail("the previous generation did not end")
                        return
                    }
                } else {
                    banner = nil
                    let result = SystemUI.bannerClick(
                        app: XCUIApplication(bundleIdentifier: bundle), bundleId: bundle, appIs: .notRunning,
                        appName: appName, title: pending.title, subtitle: pending.subtitle, body: pending.body, timeout: 60)
                    log("banner-click after gen \(generation) -> \(Self.word(result))")
                    guard case .ok = result else {
                        log("detail: \(SystemUI.lastDetail ?? "")")
                        XCTFail("banner-click \(Self.word(result))")
                        return
                    }
                }
            }
            guard let connection = LoopbackClient.connect(port: port, timeout: 1) else {
                Thread.sleep(forTimeInterval: 1)
                continue
            }
            defer { connection.close() }
            guard let hello = connection.readLine(until: Date().addingTimeInterval(10)) else { continue }
            let parts = hello.split(separator: " ", omittingEmptySubsequences: false).map(String.init)
            guard parts.count == 7, parts[0] == "HELLO", let gen = Int(parts[2]), gen >= 1, let pid = pid_t(parts[4]), pid > 0,
                  let pathData = Data(base64Encoded: parts[5]), let path = String(data: pathData, encoding: .utf8),
                  Self.isHex32(parts[6]) else {
                log("refused a line that is not HELLO")
                continue
            }
            guard parts[1] == run else {
                XCTFail("another-run")
                return
            }
            guard parts[3] == bundle else {
                XCTFail("another-bundle")
                return
            }
            if gen < generation || (gen == generation && pid != playerPid) {
                log("refused gen \(gen) (current \(generation))")
                // Not at once again: the refused side may still be listening (implementation review v1, R-15).
                Thread.sleep(forTimeInterval: 1)
                continue
            }
            // HM-3: exactly one process, HELLO's pid and path, and the host's path and token.
            let copy = SystemUI.copyCheck(bundleId: bundle, helloPid: pid, helloPath: path, helloToken: parts[6],
                                          expectedPath: expectedPath, expectedToken: expectedToken)
            guard case .ok = copy else {
                log("detail: \(SystemUI.lastDetail ?? "")")
                XCTFail("copy \(Self.word(copy))")
                return
            }
            if !guarded {
                SystemUI.installInterruptionGuard(on: self, player: XCUIApplication(bundleIdentifier: bundle))
                guarded = true
            }
            if gen > generation { log("gen \(gen) pid \(pid)") }
            generation = gen
            playerPid = pid
            connections += 1
            guard connection.write("READY \(run) \(gen)") else { continue }
            let player = SystemUI.Player(bundleId: bundle, pid: pid)

            while let line = connection.readLine(until: deadline) {
                if line == "BYE \(run)" {
                    _ = connection.write("BYE ok")
                    announce("bye gen=\(generation) connections=\(connections) handled=\(handled)")
                    return
                }
                let words = line.split(separator: " ").map(String.init)
                guard words.count >= 2, let key = Self.key(words[0], generation: generation) else {
                    log("ignored a line that is not a request of gen \(generation)")
                    continue
                }
                let answer: String
                var drop = false
                if let remembered = answers[key] {
                    answer = remembered
                    log("\(key) answered from memory")
                } else if words[1] == "fault" && words.count == 3 && words[2] == "drop-next" {
                    dropNext = true
                    answer = "ok"
                    answers[key] = answer
                } else if words[1] == "banner-click" {
                    // Armed now, clicked after this process is gone (the player quits on this answer).
                    let args = Array(words.dropFirst(2))
                    if args.count == 3, let title = Self.decode(args[0]), let subtitle = Self.decode(args[1]),
                       let body = Self.decode(args[2]), !title.isEmpty {
                        banner = Banner(title: title, subtitle: subtitle.isEmpty ? nil : subtitle, body: body, previousPid: pid,
                                        armedAt: Date())
                        answer = "ok armed"
                    } else {
                        answer = "fail bad-argument"
                    }
                    answers[key] = answer
                    handled += 1
                } else {
                    answer = handle(words[1], Array(words.dropFirst(2)), player: player, appName: appName)
                    answers[key] = answer
                    handled += 1
                    log("\(key) \(words[1]) -> \(answer)")
                    if answer.hasPrefix("fail") {
                        log("detail: \(SystemUI.lastDetail ?? "")")
                        // A panel a failed command leaves open would hold the next item (the first stage 3-R run:
                        // MD-15's panel stayed at dirA and MD-16 failed after it). Cancel it; the answer stays the failure.
                        if words[1].hasPrefix("panel-") {
                            _ = SystemUI.panelCancel(app: player, timeout: 2)
                        }
                    }
                    drop = dropNext
                    dropNext = false
                }
                if drop {
                    log("dropping the connection before answering \(key)")
                    break
                }
                guard connection.write("\(key) \(answer)") else { break }
            }
        }
        XCTFail("no BYE within \(Int(limit)) s (gen=\(generation), connections=\(connections), handled=\(handled))")
    }

    // MARK: Commands (design v3, HM-5)

    private func handle(_ command: String, _ args: [String], player: SystemUI.Player, appName: String) -> String {
        switch command {
        case "ping":
            return args.isEmpty ? "ok pong" : "fail bad-argument"
        case "alert-tap":
            guard args.count == 2, let text = Self.decode(args[0]), let title = Self.decode(args[1]) else { return "fail bad-argument" }
            return Self.answer(SystemUI.alertTap(app: player, text: text, button: .title(title), timeout: 60))
        case "alert-absent":
            guard (1...2).contains(args.count), let ms = Int(args[0]), (500...30000).contains(ms) else { return "fail bad-argument" }
            let text = args.count == 2 ? Self.decode(args[1]) : nil
            if args.count == 2 && text == nil { return "fail bad-argument" }
            return Self.answer(SystemUI.alertAbsent(app: player.app, text: text, timeout: TimeInterval(ms) / 1000))
        case "panel-cancel":
            guard args.isEmpty else { return "fail bad-argument" }
            return Self.answer(SystemUI.panelCancel(app: player, timeout: 60))
        case "panel-choose":
            guard args.count == 2, let fixture = Self.decode(args[0]), let item = Self.decode(args[1]) else { return "fail bad-argument" }
            return Self.answer(SystemUI.panelChoose(app: player, fixture: fixture, item: item, timeout: 60))
        case "picker-escape":
            guard args.isEmpty else { return "fail bad-argument" }
            return Self.answer(SystemUI.pickerEscape(app: player, timeout: 60))
        case "picker-absent":
            guard args.isEmpty else { return "fail bad-argument" }
            return Self.answer(SystemUI.pickerAbsent(app: player.app, timeout: 30))
        case "permission-answer":
            // `allow|deny [<ms>]`: the optional raw wait (0-30000 ms) once the prompt is found (Notification v3 MN-1b).
            guard (1...2).contains(args.count), ["allow", "deny"].contains(args[0]) else { return "fail bad-argument" }
            var delay = 0
            if args.count == 2 {
                guard let ms = Int(args[1]), (0...30000).contains(ms) else { return "fail bad-argument" }
                delay = ms
            }
            return Self.answer(SystemUI.permissionAnswer(appName: appName, allow: args[0] == "allow",
                                                         delay: TimeInterval(delay) / 1000, timeout: 60))
        case "permission-absent":
            guard args.count == 1, let ms = Int(args[0]), (500...30000).contains(ms) else { return "fail bad-argument" }
            return Self.answer(SystemUI.permissionAbsent(appName: appName, duration: TimeInterval(ms) / 1000))
        case "alert-key":
            guard args.count == 2, let text = Self.decode(args[0]) else { return "fail bad-argument" }
            let key: SystemUI.AlertKey
            switch args[1] {
            case "escape": key = .escape
            case "return": key = .return
            default: return "fail bad-argument"
            }
            return Self.answer(SystemUI.alertKey(app: player, text: text, key: key, timeout: 60))
        case "alert-check":
            guard args.count == 2, let text = Self.decode(args[0]), let title = Self.decode(args[1]), !title.isEmpty else {
                return "fail bad-argument"
            }
            return Self.answer(SystemUI.alertCheck(app: player, text: text, title: title, timeout: 60))
        case "alert-help":
            guard args.count == 1, let text = Self.decode(args[0]) else { return "fail bad-argument" }
            return Self.answer(SystemUI.alertHelp(app: player, text: text, timeout: 60))
        case "panel-disabled":
            guard args.count == 2, let fixture = Self.decode(args[0]), let item = Self.decode(args[1]) else { return "fail bad-argument" }
            return Self.answer(SystemUI.panelDisabled(app: player, fixture: fixture, item: item, timeout: 60))
        case "panel-choose-many":
            // The items are one Base64 string, comma-joined.
            guard args.count == 2, let fixture = Self.decode(args[0]), let list = Self.decode(args[1]) else { return "fail bad-argument" }
            let items = list.split(separator: ",", omittingEmptySubsequences: false).map(String.init)
            return Self.answer(SystemUI.panelChooseMany(app: player, fixture: fixture, items: items, timeout: 60))
        case "panel-confirm":
            // An optional fixture (Base64): without it, the location's name must have the fixture's form.
            guard args.count <= 1 else { return "fail bad-argument" }
            let fixture = args.first.map { Self.decode($0) }
            if case .some(.none) = fixture { return "fail bad-argument" }
            return Self.answer(SystemUI.panelConfirm(app: player, fixture: fixture ?? nil, timeout: 60))
        case "picker-present":
            guard args.isEmpty else { return "fail bad-argument" }
            return Self.answer(SystemUI.pickerPresent(app: player.app, timeout: 10))
        case "picker-choose-copy":
            guard args.isEmpty else { return "fail bad-argument" }
            return Self.answer(SystemUI.pickerChooseCopy(app: player, timeout: 60))
        case "pasteboard-write":
            guard args.count == 1, let text = Self.decode(args[0]) else { return "fail bad-argument" }
            return Self.answer(SystemUI.pasteboardWrite(text))
        case "banner-click-live":
            guard args.count == 3, let banner = Self.bannerText(args) else { return "fail bad-argument" }
            return Self.answer(SystemUI.bannerClickLive(app: player, appName: appName, title: banner.title,
                                                        subtitle: banner.subtitle, body: banner.body, timeout: 60))
        case "banner-action", "banner-action-absent":
            guard args.count == 4, let banner = Self.bannerText(args), let action = Self.decode(args[3]), !action.isEmpty else {
                return "fail bad-argument"
            }
            if command == "banner-action" {
                return Self.answer(SystemUI.bannerAction(app: player, appName: appName, title: banner.title, subtitle: banner.subtitle,
                                                         body: banner.body, action: action, timeout: 60))
            }
            return Self.answer(SystemUI.bannerActionAbsent(app: player, appName: appName, title: banner.title, subtitle: banner.subtitle,
                                                           body: banner.body, action: action, timeout: 60))
        case "banner-reply":
            // `<title> <subtitle|empty> <body> [<action title>] <text>`: the text input action is found in Options by its
            // title, "Reply" when it is not given (the player's category and native-toolkit's CApiNotification.replyTitle).
            guard (4...5).contains(args.count), let banner = Self.bannerText(args),
                  let action = args.count == 5 ? Self.decode(args[3]) : "Reply", !action.isEmpty,
                  let text = Self.decode(args[args.count - 1]), !text.isEmpty else {
                return "fail bad-argument"
            }
            return Self.answer(SystemUI.bannerReply(app: player, appName: appName, title: banner.title, subtitle: banner.subtitle,
                                                    body: banner.body, action: action, text: text, timeout: 60))
        case "background":
            guard args.isEmpty else { return "fail bad-argument" }
            return Self.answer(SystemUI.background(bundleId: player.bundleId, timeout: 10))
        case "front":
            guard args.isEmpty else { return "fail bad-argument" }
            return Self.answer(SystemUI.front(app: player, timeout: 10))
        default:
            return "fail bad-argument"
        }
    }

    /// Whether `pid` is still a running process of the bundle id (AppKit's list, refreshed by a run loop turn).
    private static func isRunning(_ pid: pid_t, bundle: String) -> Bool {
        RunLoop.current.run(until: Date().addingTimeInterval(0.05))
        return NSRunningApplication.runningApplications(withBundleIdentifier: bundle)
            .contains { $0.processIdentifier == pid && !$0.isTerminated }
    }

    private static func answer(_ result: SystemUIResult) -> String {
        switch result {
        case .ok(let value):
            guard let value, !value.isEmpty else { return "ok" }
            return "ok \(value.replacingOccurrences(of: " ", with: "-").replacingOccurrences(of: "\n", with: "-"))"
        case .fail(let reason):
            return "fail \(reason)"
        }
    }

    private static func word(_ result: SystemUIResult) -> String {
        switch result {
        case .ok: return "ok"
        case .fail(let reason): return reason
        }
    }

    /// "<gen>:<n>" of the current generation, or nil.
    static func key(_ text: String, generation: Int) -> String? {
        let pieces = text.split(separator: ":", omittingEmptySubsequences: false)
        guard pieces.count == 2, let gen = Int(pieces[0]), gen == generation, let number = Int(pieces[1]), number >= 1,
              String(gen) == pieces[0], String(number) == pieces[1] else { return nil }
        return text
    }

    static func isHex32(_ text: String) -> Bool {
        text.count == 32 && text.allSatisfy { ("0"..."9").contains($0) || ("a"..."f").contains($0) }
    }

    private static func decode(_ base64: String) -> String? {
        guard let data = Data(base64Encoded: base64) else { return nil }
        return String(data: data, encoding: .utf8)
    }

    /// The banner's `<title> <subtitle|empty> <body>` at the start of `args`: Base64 each, the title not empty. The
    /// subtitle may be the raw word `empty` for none (an argument is never empty on the wire, and `empty` is never
    /// Base64: its length is not a multiple of 4).
    private static func bannerText(_ args: [String]) -> (title: String, subtitle: String?, body: String)? {
        guard args.count >= 3, let title = decode(args[0]), !title.isEmpty, let body = decode(args[2]) else { return nil }
        if args[1] == "empty" {
            return (title, nil, body)
        }
        guard let subtitle = decode(args[1]) else { return nil }
        return (title, subtitle.isEmpty ? nil : subtitle, body)
    }
}

/// A TCP connection to 127.0.0.1 (the runner may connect: the sandbox gives it network.client; V-1).
private final class LoopbackClient {
    private let fd: Int32
    private var buffer = Data()

    private init(fd: Int32) {
        self.fd = fd
    }

    /// Connects within `timeout` seconds, or nil.
    static func connect(port: UInt16, timeout: TimeInterval) -> LoopbackClient? {
        let fd = socket(AF_INET, SOCK_STREAM, 0)
        guard fd >= 0 else { return nil }
        var on: Int32 = 1
        setsockopt(fd, SOL_SOCKET, SO_NOSIGPIPE, &on, socklen_t(MemoryLayout<Int32>.size))
        let flags = fcntl(fd, F_GETFL)
        _ = fcntl(fd, F_SETFL, flags | O_NONBLOCK)
        var address = sockaddr_in()
        address.sin_len = UInt8(MemoryLayout<sockaddr_in>.size)
        address.sin_family = sa_family_t(AF_INET)
        address.sin_port = port.bigEndian
        address.sin_addr.s_addr = inet_addr("127.0.0.1")
        let result = withUnsafePointer(to: &address) {
            $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { Darwin.connect(fd, $0, socklen_t(MemoryLayout<sockaddr_in>.size)) }
        }
        if result != 0 {
            guard errno == EINPROGRESS else { Darwin.close(fd); return nil }
            var p = pollfd(fd: fd, events: Int16(POLLOUT), revents: 0)
            guard poll(&p, 1, Int32(timeout * 1000)) == 1 else { Darwin.close(fd); return nil }
            var error: Int32 = 0
            var size = socklen_t(MemoryLayout<Int32>.size)
            guard getsockopt(fd, SOL_SOCKET, SO_ERROR, &error, &size) == 0, error == 0 else { Darwin.close(fd); return nil }
        }
        _ = fcntl(fd, F_SETFL, flags & ~O_NONBLOCK)
        return LoopbackClient(fd: fd)
    }

    /// One line without its newline, or nil on a closed connection, a line over 4096 bytes, or the deadline.
    func readLine(until deadline: Date) -> String? {
        while true {
            if let end = buffer.firstIndex(of: 0x0A) {
                let line = buffer[buffer.startIndex..<end]
                buffer.removeSubrange(buffer.startIndex...end)
                var text = String(decoding: line, as: UTF8.self)
                if text.hasSuffix("\r") { text.removeLast() }
                return text
            }
            if buffer.count > 4096 { return nil }
            let left = deadline.timeIntervalSinceNow
            guard left > 0 else { return nil }
            var p = pollfd(fd: fd, events: Int16(POLLIN), revents: 0)
            let ready = poll(&p, 1, Int32(min(left, 1) * 1000))
            if ready < 0 && errno != EINTR { return nil }
            if ready <= 0 { continue }
            var chunk = [UInt8](repeating: 0, count: 4096)
            let n = Darwin.read(fd, &chunk, chunk.count)
            if n <= 0 { return nil }
            buffer.append(contentsOf: chunk[0..<n])
        }
    }

    func write(_ line: String) -> Bool {
        let bytes = Array((line + "\n").utf8)
        var sent = 0
        while sent < bytes.count {
            let n = bytes[sent...].withUnsafeBufferPointer { Darwin.write(fd, $0.baseAddress, $0.count) }
            if n <= 0 { return false }
            sent += n
        }
        return true
    }

    func close() {
        Darwin.close(fd)
    }
}
