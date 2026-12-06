//
//  SystemUI.swift
//  NtkMacUiTests
//
//  The presses of macOS system UI for the Unity macOS player tests (design v3, HM-2, HM-3, HM-5, HM-8), PORTED from
//  native-toolkit (read only, never referenced directly). Source commit: native-toolkit 5b6b43ff.
//  Source ranges (file:line at that commit; paths under native-toolkit/):
//    mac/MacLibraryCApiUITests/Support/CApiApp.swift
//      83-94     limits (launch, element, system UI, overlay, Notification Center overlay)
//      185-195   activate() -> front
//      205-211   cold start: the app is not running (-> AppState.notRunning before a banner press)
//      221-250   checkLaunchCopy / adoptWokenProcess -> runningCopy, copyCheck, adoptWoken
//      297-298   dialogCount -> alertAbsent without a text
//      316-458   exactlyOne, waitForExactlyOne, waitSettled, waitUntil, PressTarget, appPID, guardedClick,
//                checkBeforePress, scrollPanelColumnIntoView (the macOS 26 sideways scroll), overlayVerdict
//      461-505   CApiAlert: the alert found by its static text, settled(), press(button:), press(titled:)
//      599-710   CApiPanel: waitShown, isAtFixture, requireFixture, choose, fixtureItem, confirm, cancel
//      712-748   CApiSharePicker: waitShown, waitGone, escape (Copy, 731-786, not ported: 26 only, 15 has none)
//    mac/MacLibraryCApiUITests/Support/CApiOverlay.swift
//      18-55     CApiSystemLabels (the subset used here) -> Labels
//      73-199    ScreenWindow, OverlayVerdict, OverlayRule, OverlayCheck
//      203-225   PanelFixture
//    mac/MacLibraryCApiUITests/Support/CApiNotificationCenter.swift
//      21-104    NotificationCenterRead (permission prompt predicate, groups, read, openMenuFrames)
//      108-176   NotificationRoot, AppStateAtPress (appIsBehind, appIsInFront, waitForAppInFront, noteDisagreement)
//      186-192, 201-274, 289-291, 324-335   limits, roots, clickBody, Options query, waitForOneOpenMenu
//      436-514   permission prompt: waitForPermissionPrompt, promptElement, answerPermissionPrompt
//      516-611   pressInCenter, checkBeforePress (Notification Center)
//    mac/MacLibraryCApiUITests/Support/CApiNotificationRules.swift
//      21-35     BannerAnchor (label shape)
//      149-195   NotificationPressKind, NotificationOverlayRule
//      197-614   CenterGroup, CenterPressVerdict, CenterRead, CenterPressContext, CenterLayoutRule (unchanged)
//    mac/MacLibraryCApiUITestApp/VMGate.swift 49-55 (readHypervisorPresent); scripts/mac_ui_runner.py 1776-1777
//      (hw.model starts with "VirtualMac"); mac/MacLibraryCApiUITests/Support/CApiUITestCase.swift 269-271
//      (osMajorVersion), 297-319 (the gate before anything); .../Support/UnexpectedInterruptionGuard.swift 17-32
//    mac/MacLibraryExample/MacLibraryExampleUITests/Support/OtherApps.swift 47-86 (FinderFront -> background)
//
//  The commands of the stage 3-R item tables (Dialog v3 5, Share v4 4, Clipboard v4 6, Notification v3 7), PORTED
//  from native-toolkit d600b523 (the Support files above are the same at 5b6b43ff and d600b523, so the ranges above
//  still hold). Source ranges (file:line at d600b523; paths under native-toolkit/):
//    mac/MacLibraryCApiUITests/Support/CApiApp.swift
//      181-183   hasKeyboardFocus (the reply field)
//      507-538   CApiAlert.checkSuppression, checkboxValue -> alertCheck (the box also matched by its title)
//      540-544   CApiAlert.pressHelp -> alertHelp
//      693-701   CApiPanel.confirm -> panelConfirm, and the confirm of panelChooseMany
//      719-722   CApiSharePicker.waitShown -> pickerPresent (read only)
//      750-769   CApiSharePicker.copy -> pickerChooseCopy (buttonsSeen, 771-785, not ported: the detail gives a count)
//    mac/MacLibraryCApiUITests/Support/CApiOverlay.swift
//      38-39, 56-57   help, alertSuppressionCheckbox, copy -> Labels
//    mac/MacLibraryCApiUITests/Support/CApiNotificationCenter.swift
//      259-287   clickBody, hover -> bannerClickLive, openOptions
//      289-335   optionsQuery, openOptions, waitForOneOpenMenu -> openOptions
//      337-370   menuItem, menuItemCount, choose -> centerMenuItems, pressMenuItem, bannerAction, bannerActionAbsent
//      372-387   escapeMenu -> escapeMenu (checks the one open menu, not an item known to be in it)
//      389-422   replyField, reply -> bannerReply (the placeholder is not compared: it is the player's)
//      424-432, 621-633   expectNoPermissionPrompt, QuietWatch -> permissionAbsent
//      613-618   checkCenterInFront
//    mac/MacLibraryExample/MacLibraryExampleUITests/Support/Panels.swift
//      23, 130-147   PanelFixture.folders, choose(adding:) -> panelChooseMany (Cmd held from the second item)
//    mac/MacLibraryExample/MacLibraryExampleUITests/Support/SampleApp.swift
//      925-949   guardedClick(modifiers:) -> guardedClick's modifiers
//      950-984   guardedTypeKey, checkBeforeKey (focused nil) -> checkBeforeKey
//      1223-1228 SampleAlert.typeKey -> alertKey
//    mac/MacLibraryExample/MacLibraryExampleUITests/Support/RunnerPasteboard.swift 22-30 (write) -> pasteboardWrite
//    mac/MacLibraryExample/MacLibraryExampleUITests/DialogUITests.swift 106-123 (Return and Escape to the alert);
//      149 (on the VM a row the panel would not let be chosen read enabled: see panelDisabled)
//  Written here with the same checks (native-toolkit has none): alert-key's 3 s look for the close, panel-disabled's
//  read of isEnabled, the no-fixture form of panel-confirm, permission-answer's wait before answering.
//
//  What changed in the port: the errors of the source (CApiUITestError and its StepCode) became `SystemUIResult`
//  with one word of `SystemUI.Reason`; the session's interruption mark is a static of this file; the app is the
//  Unity player taken with `XCUIApplication(bundleIdentifier:)` (never `launch()`), and its process is the pid
//  the player sent in HELLO (`SystemUI.Player`). The tokens of the source (NotificationToken, PanelsToken, ...) are
//  left out: the driver decides what may run. Labels of Notification Center are compared, never kept or reported
//  (CApiNotificationCenter.swift:53-55, settle review v1 B-1): `lastDetail` names counts and steps only.
//
//  The checks before pressing that are kept (each is marked "Rule:" where it is applied):
//    R1  VM only: kern.hv_vmm_present == 1 and hw.model starts with VirtualMac, before every press (HM-8)
//    R2  exactly one element: 0 is not-found, 2 or more is ambiguous; nothing is pressed (CApiApp.swift:316-323)
//    R3  settled: same frame (and image) in two reads in a row before a press (CApiApp.swift:330-357)
//    R4  the app in front (XCUITest runningForeground) before a press into its windows (CApiApp.swift:444-446)
//    R5  exactly one process of the bundle id, and it is the player's pid (CApiApp.swift:382-389)
//    R6  overlay: the frontmost window that takes the click at the element's centre is the app's (or, for a
//        panel, the panel service's), and no Notification Center window or banner list is over it
//        (CApiApp.swift:391-420, 443-458; CApiOverlay.swift:94-130)
//    R7  panels: only while the location pop-up shows the fixture, only from the one column listing exactly the
//        fixture's items, scrolled into the panel first (macOS 26) (CApiApp.swift:627-691). While adding an item
//        with Cmd, and before confirming several, the location may also name one of the fixture's folders (choosing a
//        folder moves into it; Panels.swift:136-140). panel-confirm without a fixture: the location's name has the
//        fixture's form `ntk-uitest-<id>`
//    R8  keys into the app (the picker's Escape, an alert's Escape or Return): the app runningForeground and the
//        frontmost app for AppKit by pid (CApiApp.swift:734-748; SampleApp.swift:950-984)
//    R9  front/behind by AppKit values, not XCUITest's state (CApiNotificationCenter.swift:130-166; OtherApps.swift)
//    R10 front never launches: the app must already run as the player's pid (CApiApp.swift:186-189)
//    R11 banner: found by its whole label (never another app's or a personal notification), the same group
//        identifier at every step, pressed 1 s after it appeared (CApiNotificationCenter.swift:201-274)
//    R12 Notification Center overlay: the point is on the one Notification Center window that holds the whole
//        root (CApiNotificationRules.swift:160-195)
//    R13 Notification Center read before and right before the click (nothing pressed if it changed) and after it
//        until the reads settle (another notification arrived or the reads cannot tell -> fail), with the 15/26
//        exceptions seen in the VM (CApiNotificationCenter.swift:516-580; CApiNotificationRules.swift:197-614)
//    R14 menus: no menu of Notification Center open before Options; exactly one open after; the item exactly once
//        inside that menu (CApiNotificationCenter.swift:306-351, 470-514)
//    R15 the app's state at a banner press is the one the step needs; behind is AppKit's view; not running also
//        means no process of the bundle id in AppKit (HM-1 banner-click after the old generation is gone)
//    R16 the copy: exactly one process, its pid and the real path of its bundle are HELLO's, and the path and the
//        build token are the host's expected values (HM-3; CApiApp.swift:221-250)
//    R17 an unexpected interruption: the monitor presses nothing and reads no label; it terminates the app and
//        every later operation fails (UnexpectedInterruptionGuard.swift)
//    R18 keys into Notification Center (a menu's Escape, the reply's text and Return): Notification Center is the
//        frontmost app; the reply field is the one text view inside the root and has the keyboard focus, and is
//        found again before Return (CApiNotificationCenter.swift:372-422, 613-618)
//    R19 the suppression checkbox: found once, off before its press, read on within 5 s after it (CApiApp.swift:507-538)
//
//  UI tests never run on the development Mac (D-21): this file only compiles there.
//

import AppKit
import Darwin
import Foundation
import XCTest

/// The answer of every operation: `ok` with an optional value, or `fail` with one word of `SystemUI.Reason`.
enum SystemUIResult: Equatable {
    case ok(value: String?)
    case fail(reason: String)

    static let ok = SystemUIResult.ok(value: nil)
}

enum SystemUI {

    // MARK: - Reasons

    /// The fixed words of a failure.
    enum Reason: String, CaseIterable {
        /// What was waited for did not happen within the timeout.
        case timeout
        /// The element is not there (or has no frame).
        case notFound = "not-found"
        /// Two or more elements match where exactly one must.
        case ambiguous
        /// The app is not in front (XCUITest or AppKit).
        case notFront = "not-front"
        /// Not exactly one process of the bundle id, or not the expected pid, path or token.
        case wrongApp = "wrong-app"
        /// The app does not run (front refuses to launch it).
        case notRunning = "not-running"
        /// Not the qualified VM (HM-8).
        case notVM = "not-vm"
        /// Another owner's window or Notification Center is over the element.
        case covered
        /// Notification Center changed around the press in a way the reads cannot tell apart.
        case changed
        /// A notification arrived while pressing.
        case arrived
        /// The element did not settle.
        case notSettled = "not-settled"
        /// The panel does not show the fixture folder.
        case wrongFolder = "wrong-folder"
        /// The app's state is not the one the step needs.
        case wrongState = "wrong-state"
        /// An argument is not of its form (fixture path, item, button index).
        case badArgument = "bad-argument"
        /// A tree or the window list could not be read.
        case unreadable
        /// The interruption monitor ran (R17).
        case interrupted
    }

    struct Failure: Error {
        let reason: Reason
        let detail: String

        init(_ reason: Reason, _ detail: String) {
            self.reason = reason
            self.detail = detail
        }
    }

    /// The detail of the last failure, for the helper's log. Never a label of Notification Center.
    private(set) static var lastDetail: String?

    /// The Unity player as the helper sees it: taken by bundle id (never launched) and the pid it sent in HELLO.
    struct Player {
        let app: XCUIApplication
        let bundleId: String
        let pid: pid_t

        init(bundleId: String, pid: pid_t) {
            self.app = XCUIApplication(bundleIdentifier: bundleId)
            self.bundleId = bundleId
            self.pid = pid
        }
    }

    // MARK: - Limits (CApiApp.swift:83-94, 330-332; CApiNotificationCenter.swift:186-190)

    static let launchTimeout: TimeInterval = 10
    static let elementTimeout: TimeInterval = 10
    static let systemUITimeout: TimeInterval = 5
    static let overlayTimeout: TimeInterval = 5
    static let notificationOverlayTimeout: TimeInterval = 10
    static let settleTimeout: TimeInterval = 5
    static let settleInterval: TimeInterval = 0.1
    /// Wait before pressing a banner after it appeared (U-14 (b)).
    static let settleAfterAppear: TimeInterval = 1
    static let menuTimeout: TimeInterval = 5
    /// How long the suppression checkbox may take to read on after its press (CApiApp.swift:507-508).
    static let suppressionTimeout: TimeInterval = 5
    /// How long the picker may take to list Copy (CApiApp.swift:752-753).
    static let copyTimeout: TimeInterval = 5
    /// How long alert-key looks for the alert to close after the key (Dialog v3 MD-4b, MD-4c).
    static let alertKeyCloseWait: TimeInterval = 3

    // MARK: - Runner of every operation

    /// Runs `body`, the VM check first when it presses (R1), and turns a failure into its word.
    private static func perform(presses: Bool, _ body: () throws -> String?) -> SystemUIResult {
        lastDetail = nil
        do {
            if presses {
                // Rule R1: nothing is pressed outside the qualified VM (HM-8).
                guard isVM() else {
                    throw Failure(.notVM, "kern.hv_vmm_present is not 1 or hw.model is not VirtualMac*")
                }
            }
            try checkInterruption()
            return .ok(value: try body())
        } catch let failure as Failure {
            lastDetail = "\(failure.reason.rawValue): \(failure.detail)"
            return .fail(reason: failure.reason.rawValue)
        } catch {
            lastDetail = "unreadable: \(type(of: error))"
            return .fail(reason: Reason.unreadable.rawValue)
        }
    }

    // MARK: - VM (VMGate.swift:49-55; mac_ui_runner.py:1776-1777; CApiUITestCase.swift:297-311)

    /// Whether this machine is the VM: both facts read now.
    static func isVM() -> Bool {
        isVM(hvVmmPresent: readHypervisorPresent(), hwModel: readHardwareModel())
    }

    /// The pure rule: `kern.hv_vmm_present` is 1 and `hw.model` starts with `VirtualMac`. A fact that cannot be read
    /// is never a VM (this Mac answers 0 and its own model).
    static func isVM(hvVmmPresent: Int32?, hwModel: String?) -> Bool {
        guard hvVmmPresent == 1, let hwModel else { return false }
        return hwModel.hasPrefix("VirtualMac")
    }

    /// `sysctl kern.hv_vmm_present`; nil when it cannot be read.
    static func readHypervisorPresent() -> Int32? {
        var value: Int32 = 0
        var size = MemoryLayout<Int32>.size
        guard sysctlbyname("kern.hv_vmm_present", &value, &size, nil, 0) == 0 else { return nil }
        return value
    }

    /// `sysctl hw.model`; nil when it cannot be read.
    static func readHardwareModel() -> String? {
        var size = 0
        guard sysctlbyname("hw.model", nil, &size, nil, 0) == 0, size > 0, size <= 256 else { return nil }
        var buffer = [CChar](repeating: 0, count: size)
        guard sysctlbyname("hw.model", &buffer, &size, nil, 0) == 0 else { return nil }
        return buffer.withUnsafeBufferPointer { pointer in
            pointer.baseAddress.map { String(cString: $0) }
        }
    }

    /// The gate at the start of the test (CApiUITestCase.swift:303-305), facts only: the run id is checked by the
    /// driver against HELLO (HM-8).
    static func gate() -> SystemUIResult {
        isVM() ? .ok : .fail(reason: Reason.notVM.rawValue)
    }

    // MARK: - Unexpected interruption (UnexpectedInterruptionGuard.swift:17-32)

    private static var interruption: String?

    /// Whether the monitor has run.
    static var interrupted: Bool { interruption != nil }

    /// Rule R17: the monitor presses nothing and reads no label; it terminates the player, marks the run, and returns
    /// true. Every operation after the mark fails with `interrupted`.
    @discardableResult
    static func installInterruptionGuard(on testCase: XCTestCase, player: XCUIApplication) -> NSObjectProtocol {
        testCase.addUIInterruptionMonitor(withDescription: "ntk-unexpected-interruption-guard") { element in
            interruption = "elementType=\(element.elementType.rawValue)"
            player.terminate()
            return true
        }
    }

    private static func checkInterruption() throws {
        if let interruption {
            throw Failure(.interrupted, "the interruption monitor ran (\(interruption))")
        }
    }

    // MARK: - Alerts (CApiApp.swift:297-298, 461-505)

    /// A button of an alert: by its title, or the n-th button added to the alert (1-based; `action-button-<n>`).
    enum AlertButton: Equatable {
        case title(String)
        case index(Int)
    }

    /// The alert is the one dialog of the app with a static text whose value is `text` (its title or message).
    private static func alertQuery(_ app: XCUIApplication, _ text: String) -> XCUIElementQuery {
        app.dialogs.containing(NSPredicate(format: "elementType == %d AND value == %@",
                                           XCUIElement.ElementType.staticText.rawValue, text))
    }

    /// Waits up to `timeout` for exactly one alert with `text`, lets it settle and presses `button`.
    static func alertTap(app player: Player, text: String, button: AlertButton, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let query = alertQuery(player.app, text)
            // Rule R2: exactly one alert with the text.
            _ = try waitForExactlyOne(query, "alert", timeout: timeout)
            let alert = try exactlyOne(query, "alert")
            // Rule R3: the alert has settled (the 15 VM's CD1: a press while it was appearing did nothing).
            try waitSettled(alert, name: "the alert")
            let element: XCUIElement
            let name: String
            switch button {
            case .index(let number):
                guard number >= 1 else { throw Failure(.badArgument, "a button index starts at 1") }
                name = Labels.alertButtonIdentifier(number)
                element = try exactlyOne(alert.buttons.matching(identifier: name), name)
            case .title(let title):
                name = "alert button by title"
                element = try exactlyOne(alert.buttons.matching(NSPredicate(format: "title == %@ OR label == %@", title, title)), name)
            }
            // Rules R4, R5, R6.
            try guardedClick(element, .appWindow, player: player, name: name)
            return nil
        }
    }

    /// Waits up to `timeout` until no alert with `text` is shown; without `text`, until the app shows no dialog at all
    /// (alerts and panels, the source's `dialogCount`). Reads only.
    static func alertAbsent(app: XCUIApplication, text: String?, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: false) {
            if let text {
                guard alertQuery(app, text).firstMatch.waitForNonExistence(timeout: timeout) else {
                    throw Failure(.timeout, "the alert did not close in \(timeout)s")
                }
                try checkInterruption()
            } else {
                try waitUntil("no dialog of the app", timeout: timeout) { app.dialogs.count == 0 }
            }
            return nil
        }
    }

    /// A key sent to an alert.
    enum AlertKey {
        case escape
        case `return`

        var key: String {
            switch self {
            case .escape: return XCUIKeyboardKey.escape.rawValue
            case .return: return XCUIKeyboardKey.return.rawValue
            }
        }
    }

    /// Waits up to `timeout` for exactly one alert with `text` (Rule R2) and returns it once it has settled (Rule R3;
    /// CApiApp.swift:485-490).
    private static func settledAlert(_ player: Player, _ text: String, timeout: TimeInterval) throws -> XCUIElement {
        let query = alertQuery(player.app, text)
        _ = try waitForExactlyOne(query, "alert", timeout: timeout)
        try waitSettled(try exactlyOne(query, "alert"), name: "the alert")
        return try exactlyOne(query, "alert")
    }

    /// Waits up to `timeout` for exactly one alert with `text`, lets it settle and sends `key` to it with the app in
    /// front (SampleApp.swift:1223-1228), then looks for up to 3 s whether the alert closed: `ok closed` or `ok open`.
    /// Nothing else is pressed: an alert left open is the player's to close.
    static func alertKey(app player: Player, text: String, key: AlertKey, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let alert = try settledAlert(player, text, timeout: timeout)
            // Rule R8.
            try checkBeforeKey(player, name: "the alert's key")
            alert.typeKey(key.key, modifierFlags: [])
            try checkInterruption()
            let closed = alertQuery(player.app, text).firstMatch.waitForNonExistence(timeout: alertKeyCloseWait)
            try checkInterruption()
            return closed ? "closed" : "open"
        }
    }

    /// Waits up to `timeout` for exactly one alert with `text` and ticks its suppression checkbox titled `title`
    /// (CApiApp.swift:507-538).
    static func alertCheck(app player: Player, text: String, title: String, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let alert = try settledAlert(player, text, timeout: timeout)
            // Rule R19: exactly one box with the identifier and the title, off before its press.
            let box = try exactlyOne(alert.checkBoxes.matching(NSPredicate(
                format: "identifier == %@ AND (title == %@ OR label == %@)", Labels.alertSuppressionCheckbox, title, title)),
                "suppression checkbox")
            switch checkboxValue(box) {
            case 0?:
                break
            case nil:
                throw Failure(.unreadable, "the suppression checkbox's value cannot be read before its press")
            case let value?:
                throw Failure(.wrongState, "the suppression checkbox is \(value), not 0, before its press")
            }
            // Rules R4, R5, R6.
            try guardedClick(box, .appWindow, player: player, name: "suppression checkbox")
            try waitUntil("the suppression checkbox reading on", timeout: suppressionTimeout) { checkboxValue(box) == 1 }
            return nil
        }
    }

    /// Waits up to `timeout` for exactly one alert with `text` and presses its help button (CApiApp.swift:540-544).
    /// The help button does not close the alert.
    static func alertHelp(app player: Player, text: String, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let alert = try settledAlert(player, text, timeout: timeout)
            let help = try exactlyOne(alert.buttons.matching(NSPredicate(format: "label IN %@", Labels.help)), "help button")
            // Rules R4, R5, R6.
            try guardedClick(help, .appWindow, player: player, name: "help button")
            return nil
        }
    }

    /// A checkbox's value: 0 off, 1 on, nil when it cannot be read (CApiApp.swift:531-538).
    private static func checkboxValue(_ box: XCUIElement) -> Int? {
        switch box.value {
        case let number as NSNumber: return number.intValue
        case let text as String: return Int(text)
        default: return nil
        }
    }

    // MARK: - Panels (CApiApp.swift:599-710; CApiOverlay.swift:203-225)

    /// The open or save panel of the app (either identifier; the source took the kind from the test).
    private static func panelQuery(_ app: XCUIApplication) -> XCUIElementQuery {
        app.dialogs.matching(NSPredicate(format: "identifier IN %@", [Labels.openPanel, Labels.savePanel]))
    }

    /// Waits up to `timeout` for exactly one panel, lets its Cancel settle and presses it.
    static func panelCancel(app player: Player, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let query = panelQuery(player.app)
            _ = try waitForExactlyOne(query, "panel", timeout: timeout)
            let panel = try exactlyOne(query, "panel")
            let cancel = try exactlyOne(panel.buttons.matching(identifier: Labels.cancelButton), Labels.cancelButton)
            try waitSettled(cancel, name: Labels.cancelButton)
            try guardedClick(cancel, .panel, player: player, name: Labels.cancelButton)
            return nil
        }
    }

    /// Waits up to `timeout` for exactly one panel, then, while the panel shows the fixture folder `fixture`
    /// (`/private/tmp/ntk-uitest-<id>`, made by the host over ssh, HM-5), chooses `item` (one of `PanelFixture.items`)
    /// and confirms with the default button (Open, Choose or Save). The player must open the panel in that folder.
    static func panelChoose(app player: Player, fixture path: String, item: String, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let fixture = try PanelFixture.parse(path)
            guard PanelFixture.items.contains(item) else {
                throw Failure(.badArgument, "the item is not one of the fixture's")
            }
            let query = panelQuery(player.app)
            _ = try waitForExactlyOne(query, "panel", timeout: timeout)
            // choose (CApiApp.swift:643-653). Rule R7.
            try requireFixture(query, fixture, before: "choosing")
            let panel = try exactlyOne(query, "panel")
            try scrollPanelColumnIntoView(try fixtureItem(query, item), panel: panel, player: player, name: "fixture item")
            let element = try fixtureItem(query, item)
            try waitSettled(element, name: "fixture item")
            try guardedClick(element, .panel, player: player, name: "fixture item")
            // confirm (CApiApp.swift:694-701). Rule R7 again before the default button.
            try requireFixtureOrChosen(query, fixture, chosen: [item])
            let again = try exactlyOne(query, "panel")
            let ok = try exactlyOne(again.buttons.matching(identifier: Labels.okButton), Labels.okButton)
            try waitUntil("OKButton being enabled", timeout: systemUITimeout) { ok.isEnabled }
            try waitSettled(ok, name: Labels.okButton)
            try guardedClick(ok, .panel, player: player, name: Labels.okButton)
            return nil
        }
    }

    /// Waits up to `timeout` for exactly one panel, then chooses `items` (two or more distinct items of the fixture)
    /// in that order, the first with a plain click and the rest with Cmd held (Panels.swift:130-147), and confirms with
    /// the default button. Each item is taken only from the fixture's column (Rule R7).
    static func panelChooseMany(app player: Player, fixture path: String, items: [String], timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let fixture = try PanelFixture.parse(path)
            guard items.count >= 2, Set(items).count == items.count, items.allSatisfy(PanelFixture.items.contains) else {
                throw Failure(.badArgument, "the items are not two or more distinct items of the fixture")
            }
            let query = panelQuery(player.app)
            _ = try waitForExactlyOne(query, "panel", timeout: timeout)
            for (index, item) in items.enumerated() {
                let adding = index > 0
                // Rule R7: at the fixture; while adding, also at one of its folders (Panels.swift:136-140).
                try requireLocation(query, fixture, orFolder: adding, before: "choosing")
                let panel = try exactlyOne(query, "panel")
                try scrollPanelColumnIntoView(try fixtureItem(query, item), panel: panel, player: player, name: "fixture item")
                let element = try fixtureItem(query, item)
                try waitSettled(element, name: "fixture item")
                try guardedClick(element, .panel, player: player, name: "fixture item", modifiers: adding ? .command : [])
            }
            // confirm (CApiApp.swift:694-701). Rule R7 again, with the fixture's column still there.
            try requireLocation(query, fixture, orFolder: items.contains(where: PanelFixture.folders.contains), before: "confirming")
            _ = try fixtureColumn(in: try columnSnapshot(try columnView(query)))
            try pressPanelOK(query, player: player)
            return nil
        }
    }

    /// Waits up to `timeout` for exactly one panel and presses its default button (Open, Choose or Save) without
    /// choosing anything (CApiApp.swift:693-701), while the location shows `fixture`; without a fixture, while the
    /// location's name has the fixture's form (Rule R7).
    static func panelConfirm(app player: Player, fixture path: String?, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let fixture = try path.map(PanelFixture.parse)
            let query = panelQuery(player.app)
            _ = try waitForExactlyOne(query, "panel", timeout: timeout)
            try waitUntil("the panel showing the fixture before confirming", timeout: elementTimeout, reason: .wrongFolder) {
                guard let name = try locationName(query) else { return false }
                return fixture.map { name == $0.name } ?? PanelFixture.isFixtureName(name)
            }
            try pressPanelOK(query, player: player)
            return nil
        }
    }

    /// Waits up to `timeout` for exactly one panel showing the fixture and reads whether `item` in the fixture's column
    /// is enabled: `ok enabled` or `ok disabled`. Reads only (nothing is scrolled). The item is disabled when it, or
    /// an element between it and the column, reads not enabled. On the 15 VM native-toolkit read a row the panel would
    /// not let be chosen as enabled (DialogUITests.swift:149), so `enabled` may not mean choosable.
    static func panelDisabled(app player: Player, fixture path: String, item: String, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: false) {
            let fixture = try PanelFixture.parse(path)
            guard PanelFixture.items.contains(item) else {
                throw Failure(.badArgument, "the item is not one of the fixture's")
            }
            let query = panelQuery(player.app)
            _ = try waitForExactlyOne(query, "panel", timeout: timeout)
            // Rule R7.
            try requireFixture(query, fixture, before: "reading")
            // Rule R2: the item exactly once in the fixture's column.
            _ = try fixtureItem(query, item)
            let column = try fixtureColumn(in: try columnSnapshot(try columnView(query)))
            var states: [Bool] = []
            func visit(_ node: XCUIElementSnapshot, enabled: Bool) {
                let here = enabled && node.isEnabled
                if node.elementType == .textField, (node.value as? String) == item {
                    states.append(here)
                }
                for child in node.children { visit(child, enabled: here) }
            }
            visit(column, enabled: true)
            guard states.count == 1, let enabled = states.first else {
                throw Failure(states.isEmpty ? .notFound : .ambiguous,
                              "expected exactly one item in the fixture's column, found \(states.count)")
            }
            try checkInterruption()
            return enabled ? "enabled" : "disabled"
        }
    }

    /// The default button (`OKButton`), once enabled and settled (CApiApp.swift:697-700; Rules R4, R5, R6).
    private static func pressPanelOK(_ query: XCUIElementQuery, player: Player) throws {
        let panel = try exactlyOne(query, "panel")
        let ok = try exactlyOne(panel.buttons.matching(identifier: Labels.okButton), Labels.okButton)
        try waitUntil("OKButton being enabled", timeout: systemUITimeout) { ok.isEnabled }
        try waitSettled(ok, name: Labels.okButton)
        try guardedClick(ok, .panel, player: player, name: Labels.okButton)
    }

    /// The folder name the location pop-up shows (CApiApp.swift:628-633).
    private static func locationName(_ query: XCUIElementQuery) throws -> String? {
        let panel = try exactlyOne(query, "panel")
        let popup = try exactlyOne(panel.popUpButtons.matching(identifier: Labels.wherePopup), Labels.wherePopup)
        return popup.value as? String
    }

    /// Rule R7: waits until the location is the fixture, or, with `orFolder`, one of the fixture's folders.
    private static func requireLocation(_ query: XCUIElementQuery, _ fixture: PanelFixture, orFolder: Bool,
                                        before what: String) throws {
        try waitUntil("the panel showing the fixture before \(what)", timeout: elementTimeout, reason: .wrongFolder) {
            guard let name = try locationName(query) else { return false }
            return name == fixture.name || (orFolder && PanelFixture.folders.contains(name))
        }
    }

    /// Whether the panel's location pop-up names the fixture folder (its name is unique per run).
    private static func isAtFixture(_ query: XCUIElementQuery, _ fixture: PanelFixture) throws -> Bool {
        let panel = try exactlyOne(query, "panel")
        let popup = try exactlyOne(panel.popUpButtons.matching(identifier: Labels.wherePopup), Labels.wherePopup)
        return (popup.value as? String) == fixture.name
    }

    /// Before confirming a choice: the location shows the fixture, or, when folders were chosen, one of those
    /// folders (a folder panel moves its location into the selected folder; the first VM run, 2026-12-02: MD-15/16
    /// failed with wrong-folder). The chosen folders are the fixture's own items, so Rule R7 still holds.
    private static func requireFixtureOrChosen(_ query: XCUIElementQuery, _ fixture: PanelFixture, chosen: [String]) throws {
        let folders = Set(chosen.filter { $0.hasPrefix("dir") && PanelFixture.items.contains($0) })
        try waitUntil("the panel showing the fixture or a chosen folder before confirming", timeout: elementTimeout, reason: .wrongFolder) {
            let panel = try exactlyOne(query, "panel")
            let popup = try exactlyOne(panel.popUpButtons.matching(identifier: Labels.wherePopup), Labels.wherePopup)
            guard let name = popup.value as? String else { return false }
            return name == fixture.name || folders.contains(name)
        }
    }

    private static func requireFixture(_ query: XCUIElementQuery, _ fixture: PanelFixture, before what: String) throws {
        try waitUntil("the panel showing the fixture before \(what)", timeout: elementTimeout, reason: .wrongFolder) {
            try isAtFixture(query, fixture)
        }
    }

    /// The text field of `item` in the column view, found only in the one column whose items are exactly the
    /// fixture's, so nothing of another folder can be chosen (Rule R7).
    private static func fixtureItem(_ query: XCUIElementQuery, _ item: String) throws -> XCUIElement {
        let browser = try columnView(query)
        let column = try fixtureColumn(in: try columnSnapshot(browser)).frame
        let candidates = browser.textFields.matching(NSPredicate(format: "value == %@", item)).allElementsBoundByIndex
            .filter { column.contains(CGPoint(x: $0.frame.midX, y: $0.frame.midY)) }
        guard candidates.count == 1, let element = candidates.first else {
            throw Failure(candidates.isEmpty ? .notFound : .ambiguous,
                          "expected exactly one item in the fixture's column, found \(candidates.count)")
        }
        return element
    }

    /// The panel's column view (exactly one).
    private static func columnView(_ query: XCUIElementQuery) throws -> XCUIElement {
        let panel = try exactlyOne(query, "panel")
        return try exactlyOne(panel.browsers.matching(identifier: Labels.columnView), Labels.columnView)
    }

    private static func columnSnapshot(_ browser: XCUIElement) throws -> XCUIElementSnapshot {
        do {
            return try browser.snapshot()
        } catch {
            throw Failure(.unreadable, "the panel's column view could not be read")
        }
    }

    /// The one column (a scroll view without a scroll view inside) whose items are exactly the fixture's (Rule R7).
    private static func fixtureColumn(in snapshot: XCUIElementSnapshot) throws -> XCUIElementSnapshot {
        var fixtureColumns: [XCUIElementSnapshot] = []

        func names(in node: XCUIElementSnapshot) -> [String] {
            var found: [String] = []
            if node.elementType == .textField, let value = node.value as? String { found.append(value) }
            for child in node.children { found += names(in: child) }
            return found
        }
        func visit(_ node: XCUIElementSnapshot) {
            if node.elementType == .scrollView {
                let inner = node.children.filter { $0.elementType != .scrollView }
                let listed = inner.flatMap(names(in:))
                if node.children.allSatisfy({ $0.elementType != .scrollView }),
                   Set(listed) == PanelFixture.items, listed.count == PanelFixture.items.count {
                    fixtureColumns.append(node)
                }
            }
            for child in node.children { visit(child) }
        }
        visit(snapshot)
        guard fixtureColumns.count == 1, let column = fixtureColumns.first else {
            throw Failure(fixtureColumns.isEmpty ? .wrongFolder : .ambiguous,
                          "expected exactly one column listing the fixture, found \(fixtureColumns.count)")
        }
        return column
    }

    /// The runner's fixture folder (the source's `PanelFixture`, the same rule, U-11).
    struct PanelFixture {
        /// The path without a trailing slash, as the panels report it.
        let path: String

        static let items: Set<String> = ["a.txt", "b.txt", "note.md", "pic.png", "dirA", "dirB", "default.txt"]
        /// The fixture's folders (Panels.swift:23).
        static let folders: Set<String> = ["dirA", "dirB"]
        private static let prefix = "/private/tmp/ntk-uitest-"
        private static let namePrefix = "ntk-uitest-"

        /// Whether a folder name has the fixture's form `ntk-uitest-<id>` (panel-confirm without a fixture).
        static func isFixtureName(_ name: String) -> Bool {
            name.hasPrefix(namePrefix) && name.count > namePrefix.count && !name.contains("/")
        }

        static func parse(_ raw: String) throws -> PanelFixture {
            let trimmed = raw.hasSuffix("/") ? String(raw.dropLast()) : raw
            let runID = trimmed.dropFirst(prefix.count)
            guard trimmed.hasPrefix(prefix), !runID.isEmpty, !runID.contains("/") else {
                throw Failure(.badArgument, "the fixture is not /private/tmp/ntk-uitest-<id>")
            }
            return PanelFixture(path: trimmed)
        }

        /// The folder's name, which the panel's location pop-up shows.
        var name: String { (path as NSString).lastPathComponent }
    }

    // MARK: - Share picker (CApiApp.swift:712-748)

    /// Waits up to `timeout` for exactly one picker (the one popover of the app's tree) and closes it with Escape.
    /// No service is opened and no service name is read. Copy is not pressed (26 only; 15 has none).
    static func pickerEscape(app player: Player, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let popovers = player.app.popovers
            _ = try waitForExactlyOne(popovers, "share picker", timeout: timeout)
            let picker = try exactlyOne(popovers, "share picker")
            // Rule R3, its place only: the services it lists may still be loading (CD1 of the 15 VM).
            try waitSettled(picker, name: "the share picker", drawn: false)
            // Rule R8: runningForeground for XCUITest, and the frontmost app for AppKit is the player's one process.
            guard player.app.state == .runningForeground else {
                throw Failure(.notFront, "the app is not in the foreground before the share picker's Escape")
            }
            guard OverlayCheck.frontmostPID() == (try appPID(player)) else {
                throw Failure(.notFront, "the app is not the frontmost app before the share picker's Escape")
            }
            picker.typeKey(XCUIKeyboardKey.escape.rawValue, modifierFlags: [])
            try checkInterruption()
            return nil
        }
    }

    /// Waits up to `timeout` until the app shows no picker. Reads only.
    static func pickerAbsent(app: XCUIApplication, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: false) {
            guard app.popovers.firstMatch.waitForNonExistence(timeout: timeout) else {
                throw Failure(.timeout, "the share picker did not close in \(timeout)s")
            }
            try checkInterruption()
            return nil
        }
    }

    /// `ok` once exactly one picker (the one popover of the app's tree) is shown within `timeout`, else `not-found`
    /// (CApiApp.swift:719-722). Reads only; no service name is read.
    static func pickerPresent(app: XCUIApplication, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: false) {
            do {
                try waitUntil("exactly one share picker", timeout: timeout) { app.popovers.count == 1 }
            } catch let failure as Failure where failure.reason == .timeout {
                throw Failure(.notFound, "expected exactly one share picker in \(timeout)s, found \(app.popovers.count)")
            }
            return nil
        }
    }

    /// Waits up to `timeout` for exactly one picker and presses its Copy (CApiApp.swift:750-769): macOS 26 only (15's
    /// picker has none: `not-found` without pressing). Copy is found by its title, exactly once, after up to 5 s for
    /// the picker to list it, and pressed once settled with the checks of a press into the app. The failure's detail
    /// gives the number of the picker's buttons, never their labels.
    static func pickerChooseCopy(app player: Player, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            guard ProcessInfo.processInfo.operatingSystemVersion.majorVersion >= 26 else {
                throw Failure(.notFound, "the share picker has Copy on macOS 26 only")
            }
            let popovers = player.app.popovers
            let copyTitle = NSPredicate(format: "label IN %@", Labels.copy)
            _ = try waitForExactlyOne(popovers, "share picker", timeout: timeout)
            var picker = try exactlyOne(popovers, "share picker")
            let deadline = Date(timeIntervalSinceNow: copyTimeout)
            while picker.buttons.matching(copyTitle).count == 0 {
                guard Date() < deadline else {
                    throw Failure(.notFound, "the share picker has no Copy after \(copyTimeout)s; it has \(picker.buttons.count) buttons")
                }
                Thread.sleep(forTimeInterval: 0.2)
                try checkInterruption()
                picker = try exactlyOne(popovers, "share picker")
            }
            let copy = try exactlyOne(picker.buttons.matching(copyTitle), "Copy")
            try waitSettled(copy, name: "Copy")
            // Rules R4, R5, R6.
            try guardedClick(copy, .appWindow, player: player, name: "Copy")
            return nil
        }
    }

    // MARK: - Pasteboard (RunnerPasteboard.swift:22-30)

    /// Replaces the general pasteboard with `text` as another app would (clear, then one string) and answers the
    /// change count right after. The VM only (Rule R1): it replaces what is on the pasteboard. Nothing is read.
    static func pasteboardWrite(_ text: String) -> SystemUIResult {
        perform(presses: true) {
            let board = NSPasteboard.general
            board.clearContents()
            guard board.setString(text, forType: .string) else {
                throw Failure(.unreadable, "the general pasteboard could not be written")
            }
            return "\(board.changeCount)"
        }
    }

    // MARK: - Front and behind (CApiApp.swift:185-195; CApiNotificationCenter.swift:130-176; OtherApps.swift:47-86)

    /// Brings the running player to the front and waits up to `timeout` until XCUITest reads it in the foreground
    /// and AppKit reads it active and frontmost. Never launches: `activate()` would start a stopped app, so the
    /// player must run as exactly its pid first (Rule R10). Not used during a cold start (HM-3).
    static func front(app player: Player, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            // Rule R10: refuse when the process is not running.
            guard player.app.state != .notRunning,
                  let process = NSRunningApplication(processIdentifier: player.pid), !process.isTerminated,
                  process.bundleIdentifier == player.bundleId else {
                throw Failure(.notRunning, "the app is not running")
            }
            // Rule R5.
            _ = try appPID(player)
            player.app.activate()
            guard player.app.wait(for: .runningForeground, timeout: timeout) else {
                throw Failure(.notFront, "the app did not come to the foreground")
            }
            try checkInterruption()
            // Rule R9: a stale runningForeground of XCUITest must not pass "came to the front".
            try waitForAppInFront(bundleId: player.bundleId, timeout: timeout)
            return nil
        }
    }

    /// Puts the player behind: activates Finder and waits up to `timeout` until Finder is the frontmost app and the
    /// player runs and none of its processes is active (Rule R9: AppKit's values; on the VM XCUITest's state stayed
    /// runningForeground while Finder was in front).
    static func background(bundleId: String, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let finder = XCUIApplication(bundleIdentifier: Labels.finderBundleIdentifier)
            finder.activate()
            let deadline = Date().addingTimeInterval(timeout)
            runMainLoop(for: 0.05)
            while true {
                let finders = OverlayCheck.pids(of: Labels.finderBundleIdentifier)
                let players = NSRunningApplication.runningApplications(withBundleIdentifier: bundleId)
                if let front = OverlayCheck.frontmostPID(), finders.contains(front), !players.isEmpty,
                   players.allSatisfy({ !$0.isActive && $0.processIdentifier != front }) {
                    break
                }
                guard Date() < deadline else {
                    throw Failure(players.isEmpty ? .notRunning : .timeout,
                                  "Finder did not come to the front with the app behind in \(timeout)s")
                }
                runMainLoop(for: 0.1)
            }
            try checkInterruption()
            return nil
        }
    }

    /// Whether the app runs behind, as AppKit sees it: it runs, none of its processes is active, and none is the
    /// frontmost application.
    static func isBehind(bundleId: String) -> Bool {
        runMainLoop(for: 0)
        let processes = NSRunningApplication.runningApplications(withBundleIdentifier: bundleId)
        let front = NSWorkspace.shared.frontmostApplication?.processIdentifier
        return !processes.isEmpty && processes.allSatisfy { !$0.isActive && $0.processIdentifier != front }
    }

    /// The reverse of `isBehind`: exactly one process, active, and the frontmost application.
    static func isInFront(bundleId: String) -> Bool {
        runMainLoop(for: 0)
        let processes = NSRunningApplication.runningApplications(withBundleIdentifier: bundleId)
        let front = NSWorkspace.shared.frontmostApplication?.processIdentifier
        return processes.count == 1 && processes[0].isActive && processes[0].processIdentifier == front
    }

    /// Waits until `isInFront`; nothing here brings the app to the front.
    private static func waitForAppInFront(bundleId: String, timeout: TimeInterval) throws {
        let deadline = Date().addingTimeInterval(timeout)
        while !isInFront(bundleId: bundleId) {
            guard Date() < deadline else {
                throw Failure(.notFront, "the app did not come to the front for AppKit in \(timeout)s")
            }
            runMainLoop(for: 0.1)
        }
        try checkInterruption()
    }

    /// Gives the main run loop a turn so AppKit's values are of its latest pass (main thread only); elsewhere sleeps.
    private static func runMainLoop(for seconds: TimeInterval) {
        if Thread.isMainThread {
            RunLoop.current.run(until: Date().addingTimeInterval(seconds))
        } else if seconds > 0 {
            Thread.sleep(forTimeInterval: seconds)
        }
    }

    // MARK: - The copy that runs (CApiApp.swift:221-250; HM-3)

    /// The one running process of `bundleId` and the real path of its bundle; nil when there is none, two or more,
    /// or the path cannot be read.
    static func runningCopy(bundleId: String) -> (pid: pid_t, path: String)? {
        let running = NSRunningApplication.runningApplications(withBundleIdentifier: bundleId)
        guard running.count == 1, let only = running.first, !only.isTerminated,
              let url = only.bundleURL, let real = realPath(url.path) else {
            return nil
        }
        return (only.processIdentifier, real)
    }

    /// Rule R16, pure: the running copy is HELLO's (pid and real path) and HELLO's path and token are the host's
    /// expected ones. Paths are real paths; an empty expected value never matches.
    static func isSameCopy(running: (pid: pid_t, path: String), helloPid: pid_t, helloPath: String, helloToken: String,
                           expectedPath: String, expectedToken: String) -> Bool {
        guard !expectedPath.isEmpty, !expectedToken.isEmpty else { return false }
        return running.pid == helloPid && running.path == helloPath && helloPath == expectedPath && helloToken == expectedToken
    }

    /// Rule R16 on the running process: `ok` with the pid, or `wrong-app`.
    static func copyCheck(bundleId: String, helloPid: pid_t, helloPath: String, helloToken: String,
                          expectedPath: String, expectedToken: String) -> SystemUIResult {
        perform(presses: false) {
            guard let running = runningCopy(bundleId: bundleId) else {
                throw Failure(.wrongApp, "expected exactly one process of the app with a readable bundle path")
            }
            guard let hello = realPath(helloPath), let expected = realPath(expectedPath),
                  isSameCopy(running: running, helloPid: helloPid, helloPath: hello, helloToken: helloToken,
                             expectedPath: expected, expectedToken: expectedToken) else {
                throw Failure(.wrongApp, "the running process is not HELLO's copy, or not the host's expected copy")
            }
            return "\(running.pid)"
        }
    }

    /// After a notification woke the app (the source's `adoptWokenProcess`): waits up to `timeout` for the foreground
    /// without `launch()` (that would replace the woken process), then exactly one window inside a display, then
    /// exactly one process, not `previousPid`, at `expectedPath`. `ok` with the new pid. Reads only.
    static func adoptWoken(app: XCUIApplication, bundleId: String, previousPid: pid_t?, expectedPath: String,
                           timeout: TimeInterval) -> SystemUIResult {
        perform(presses: false) {
            guard app.wait(for: .runningForeground, timeout: timeout) else {
                throw Failure(.timeout, "the woken app did not come to the foreground in \(timeout)s")
            }
            let window = try waitForExactlyOne(app.windows, "window of the woken app", timeout: launchTimeout)
            let frame = window.frame
            guard OverlayCheck.displays().contains(where: { $0.contains(frame) }) else {
                throw Failure(.notFound, "the woken app's window is not inside a display")
            }
            guard let running = runningCopy(bundleId: bundleId), running.pid != previousPid,
                  let expected = realPath(expectedPath), running.path == expected else {
                throw Failure(.wrongApp, "the woken process is not exactly one new process of the expected copy")
            }
            return "\(running.pid)"
        }
    }

    private static func realPath(_ path: String) -> String? {
        guard !path.isEmpty, let real = realpath(path, nil) else { return nil }
        defer { free(real) }
        return String(cString: real)
    }

    // MARK: - Shared helpers (CApiApp.swift:316-458)

    /// Rule R2.
    private static func exactlyOne(_ query: XCUIElementQuery, _ name: String) throws -> XCUIElement {
        let count = query.count
        guard count == 1 else {
            throw Failure(count == 0 ? .notFound : .ambiguous, "expected exactly one \(name), found \(count)")
        }
        try checkInterruption()
        return query.element(boundBy: 0)
    }

    private static func waitForExactlyOne(_ query: XCUIElementQuery, _ name: String, timeout: TimeInterval) throws -> XCUIElement {
        do {
            try waitUntil(name, timeout: timeout) { query.count == 1 }
        } catch let failure as Failure where failure.reason == .timeout {
            let count = query.count
            throw Failure(count > 1 ? .ambiguous : .timeout, "expected exactly one \(name) in \(timeout)s, found \(count)")
        }
        return try exactlyOne(query, name)
    }

    /// Rule R3: waits until `element` is at the same place and, with `drawn`, drawn the same in two reads in a row,
    /// within `settleTimeout`. No fixed wait.
    private static func waitSettled(_ element: XCUIElement, name: String, drawn: Bool = true) throws {
        func read() -> (frame: CGRect, image: Data?) {
            (element.frame, drawn ? element.screenshot().pngRepresentation : nil)
        }
        let deadline = Date(timeIntervalSinceNow: settleTimeout)
        var last = read()
        while true {
            Thread.sleep(forTimeInterval: settleInterval)
            let next = read()
            if next.frame == last.frame, next.image == last.image, next.frame.width > 0, next.frame.height > 0 {
                try checkInterruption()
                return
            }
            guard Date() < deadline else {
                throw Failure(.notSettled, "\(name) did not settle in \(settleTimeout)s")
            }
            try checkInterruption()
            last = next
        }
    }

    private static func waitUntil(_ what: String, timeout: TimeInterval, reason: Reason = .timeout,
                                  _ condition: () throws -> Bool) throws {
        let deadline = Date(timeIntervalSinceNow: timeout)
        while true {
            if try condition() {
                try checkInterruption()
                return
            }
            guard Date() < deadline else {
                throw Failure(reason, "\(what) did not happen in \(timeout)s")
            }
            Thread.sleep(forTimeInterval: 0.1)
            try checkInterruption()
        }
    }

    /// What a pressed element belongs to.
    private enum PressTarget {
        /// A window of the app, or an alert of the app.
        case appWindow
        /// An open or save panel: the app, or the panel view service when it owns the window.
        case panel
    }

    /// Rule R5: the one process of the bundle id, and it is the player's pid.
    private static func appPID(_ player: Player) throws -> pid_t {
        let pids = OverlayCheck.pids(of: player.bundleId)
        guard pids.count == 1, let pid = pids.first, pid == player.pid else {
            throw Failure(.wrongApp, "expected exactly one process of the app with HELLO's pid, found \(pids.count)")
        }
        return pid
    }

    /// The check before every press and the click, with `modifiers` held (Rules R4, R5, R6; SampleApp.swift:925-949).
    private static func guardedClick(_ element: XCUIElement, _ target: PressTarget, player: Player, name: String,
                                     modifiers: XCUIElement.KeyModifierFlags = []) throws {
        try checkBeforePress(element, target, player: player, name: name)
        if modifiers.isEmpty {
            element.click()
        } else {
            XCUIElement.perform(withKeyModifiers: modifiers) {
                element.click()
            }
        }
        try checkInterruption()
    }

    /// Rule R8 before a key into the app: runningForeground for XCUITest, and the frontmost app for AppKit is the
    /// player's one process (SampleApp.swift:971-984, `focused` nil; CApiApp.swift:740-745).
    private static func checkBeforeKey(_ player: Player, name: String) throws {
        guard player.app.state == .runningForeground else {
            throw Failure(.notFront, "the app is not in the foreground before \(name)")
        }
        guard OverlayCheck.frontmostPID() == (try appPID(player)) else {
            throw Failure(.notFront, "the app is not the frontmost app before \(name)")
        }
    }

    /// Returns once the verdict is clear; fails at the limits (5 s for another owner, 10 s for Notification Center).
    private static func checkBeforePress(_ element: XCUIElement, _ target: PressTarget, player: Player, name: String) throws {
        let start = Date()
        while true {
            let verdict = try overlayVerdict(element, target, player: player, name: name)
            let waited = Date().timeIntervalSince(start)
            switch verdict {
            case .clear:
                return
            case .notificationCenter:
                guard waited < notificationOverlayTimeout else {
                    throw Failure(.covered, "a Notification Center window stayed over \(name)")
                }
            case .blocked, .noWindow:
                guard waited < overlayTimeout else {
                    throw Failure(.covered, "\(name) is covered by another owner's window or no window takes the click (\(verdict))")
                }
            }
            Thread.sleep(forTimeInterval: 0.2)
        }
    }

    /// Rule R7 (macOS 26: the column view scrolls sideways): scrolls the panel until `element` lies inside it, each
    /// step after the check before a press on the panel, reversing when a step did not get closer.
    private static func scrollPanelColumnIntoView(_ element: XCUIElement, panel: XCUIElement, player: Player, name: String) throws {
        var direction: CGFloat = -1
        var distances: [CGFloat] = []
        for _ in 0..<16 {
            let viewport = panel.frame
            let frame = element.frame
            if viewport.minX <= frame.minX && frame.maxX <= viewport.maxX { return }
            let offset = frame.midX - viewport.midX
            distances.append(abs(offset))
            if distances.count >= 2, distances[distances.count - 1] >= distances[distances.count - 2] {
                direction = -direction
            }
            try checkBeforePress(panel, .panel, player: player, name: "panel holding \(name)")
            panel.scroll(byDeltaX: direction * min(abs(offset), 200), deltaY: 0)
            try checkInterruption()
        }
        throw Failure(.notFound, "\(name) could not be scrolled into the panel")
    }

    private static func overlayVerdict(_ element: XCUIElement, _ target: PressTarget, player: Player, name: String) throws -> OverlayVerdict {
        // Rule R4.
        guard player.app.state == .runningForeground else {
            throw Failure(.notFront, "the app is not in the foreground before pressing \(name)")
        }
        let frame = element.frame
        guard frame.width > 0, frame.height > 0 else {
            throw Failure(.notFound, "\(name) has an empty frame")
        }
        var allowed: Set<pid_t> = [try appPID(player)]
        if target == .panel {
            allowed.formUnion(OverlayCheck.pids(of: Labels.openAndSavePanelServiceBundleIdentifier))
        }
        // Rule R6.
        return OverlayRule.verdict(point: CGPoint(x: frame.midX, y: frame.midY), elementFrame: frame,
                                   windows: try OverlayCheck.readWindows(), displays: OverlayCheck.displays(),
                                   allowedPIDs: allowed, notificationAreas: try OverlayCheck.notificationAreas())
    }

    // MARK: - Notification Center (CApiNotificationCenter.swift)

    /// The app's state a banner press needs (the step's state, not always the foreground).
    enum AppState {
        case foreground
        case background
        case notRunning

        var xcuiState: XCUIApplication.State {
            switch self {
            case .foreground: return .runningForeground
            case .background: return .runningBackground
            case .notRunning: return .notRunning
            }
        }
    }

    /// The label of a banner root: `<app>, <title>, <subtitle>, <body>` compared whole, so another app's or a
    /// personal notification with the same title never matches (Rule R11). The source's app always set its own
    /// name as the subtitle; with `subtitle` nil the label is `<app>, <title>, <body>`, a shape not yet seen in
    /// the VM (check it in V-3 before relying on it).
    struct BannerAnchor: Equatable {
        let appName: String
        let title: String
        let subtitle: String?
        let body: String

        init(appName: String, title: String, subtitle: String?, body: String) {
            self.appName = appName
            self.title = title
            self.subtitle = subtitle
            self.body = body
        }

        var label: String {
            ([appName, title] + (subtitle.map { [$0] } ?? []) + [body]).joined(separator: Labels.notificationLabelSeparator)
        }

        func matches(_ label: String) -> Bool { label == self.label }
    }

    /// A root found once: its anchor (nil for the permission prompt), its group identifier and when it appeared.
    private struct NotificationRoot {
        let anchor: BannerAnchor?
        let groupIdentifier: String
        let appearedAt: Date
    }

    /// Waits up to `timeout` for exactly one banner root with the whole label (2 or more fail at once), then, 1 s
    /// after it appeared, clicks its body with every check of the source. `appIs`: the state the step needs
    /// (`.notRunning` for a cold start: the previous process must be gone, HM-1).
    static func bannerClick(app: XCUIApplication, bundleId: String, appIs expected: AppState, appName: String,
                            title: String, subtitle: String?, body: String, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let anchor = BannerAnchor(appName: appName, title: title, subtitle: subtitle, body: body)
            let root = try waitForRoot(anchor, timeout: timeout)
            let wait = settleAfterAppear - Date().timeIntervalSince(root.appearedAt)
            if wait > 0 {
                Thread.sleep(forTimeInterval: wait)
            }
            let element = try rootElement(root, anchor)
            _ = try pressInCenter(element, root: root, press: .body,
                                  kind: { .banner(rootFrame: try rootElement(root, anchor).frame) },
                                  stateCheck: { try checkAppState(app, bundleId: bundleId, expected, before: "body of the banner") },
                                  name: "body of the banner")
            return nil
        }
    }

    /// Waits up to `timeout` for exactly one notification permission prompt of `appName`, then hovers it, presses its
    /// Options and the one `Allow` or `Don’t Allow` of the one open menu, with every check of the source. `expecting`:
    /// the app's banner this answer brings (allowed and shown at once), which the reads after the click set aside;
    /// `ok` with "banner-seen" when they saw it. `delay`: how long to wait once the prompt is found before answering
    /// (Notification v3 MN-1b); the prompt must still be the same root after it.
    static func permissionAnswer(appName: String, allow: Bool, expecting banner: BannerAnchor? = nil,
                                 delay: TimeInterval = 0, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let prompt = try waitForPermissionPrompt(appName: appName, timeout: timeout)
            if delay > 0 {
                Thread.sleep(forTimeInterval: delay)
                try checkInterruption()
            }
            let brought = try answerPermissionPrompt(prompt, appName: appName, allow: allow, expecting: banner)
            return brought == nil ? nil : "banner-seen"
        }
    }

    /// `ok` when no notification permission prompt of `appName` is shown at any look until `duration` has passed
    /// (looked at every 0.2 s and once more after the end; CApiNotificationCenter.swift:424-432, 621-633), else
    /// `arrived`. Reads only: the prompt is never pressed.
    static func permissionAbsent(appName: String, duration: TimeInterval) -> SystemUIResult {
        perform(presses: false) {
            let deadline = Date().addingTimeInterval(duration)
            while true {
                // Decided before the look, so the last look is after the deadline.
                let ended = Date() >= deadline
                guard center.groups.matching(permissionPromptPredicate(appName: appName)).count == 0 else {
                    throw Failure(.arrived, "a permission prompt of the app was shown")
                }
                if ended { break }
                Thread.sleep(forTimeInterval: min(0.2, max(0, deadline.timeIntervalSinceNow)))
                try checkInterruption()
            }
            try checkInterruption()
            return nil
        }
    }

    /// Like `bannerClick` for the running player in front (`appIs: .foreground`): waits up to `timeout` for exactly
    /// one banner root with the whole label and, 1 s after it appeared, clicks its body (CApiNotificationCenter.swift:
    /// 259-274), with the player's one process as HELLO's pid (Rule R5) at every check.
    static func bannerClickLive(app player: Player, appName: String, title: String, subtitle: String?, body: String,
                                timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let anchor = BannerAnchor(appName: appName, title: title, subtitle: subtitle, body: body)
            let root = try waitForRoot(anchor, timeout: timeout)
            let wait = settleAfterAppear - Date().timeIntervalSince(root.appearedAt)
            if wait > 0 {
                Thread.sleep(forTimeInterval: wait)
            }
            let element = try rootElement(root, anchor)
            _ = try pressInCenter(element, root: root, press: .body,
                                  kind: { .banner(rootFrame: try rootElement(root, anchor).frame) },
                                  stateCheck: { try checkLivePlayer(player, before: "body of the banner") },
                                  name: "body of the banner")
            return nil
        }
    }

    /// Waits up to `timeout` for exactly one banner root with the whole label, opens its Options and presses the item
    /// titled `action` of the one open menu (CApiNotificationCenter.swift:305-370), the player in front.
    static func bannerAction(app player: Player, appName: String, title: String, subtitle: String?, body: String,
                             action: String, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let anchor = BannerAnchor(appName: appName, title: title, subtitle: subtitle, body: body)
            let root = try waitForRoot(anchor, timeout: timeout)
            _ = try openOptions(root, anchor, player: player, missingIsAnswer: false)
            try pressMenuItem(action, root, anchor, player: player)
            return nil
        }
    }

    /// Waits up to `timeout` for exactly one banner root with the whole label, opens its Options and answers whether
    /// the one open menu has an item titled `action` (`present` or `absent`; CApiNotificationCenter.swift:353-361),
    /// then closes the menu with Escape without pressing any item (372-387). When the banner shows no Options at all
    /// within 5 s of the hover (a notification without actions; 293-303), the answer is `no-options` and nothing is
    /// pressed after the hover.
    static func bannerActionAbsent(app player: Player, appName: String, title: String, subtitle: String?, body: String,
                                   action: String, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let anchor = BannerAnchor(appName: appName, title: title, subtitle: subtitle, body: body)
            let root = try waitForRoot(anchor, timeout: timeout)
            guard try openOptions(root, anchor, player: player, missingIsAnswer: true) else {
                return "no-options"
            }
            _ = try rootElement(root, anchor)
            let count = try centerMenuItems(action).count
            try escapeMenu(root, anchor)
            return count == 0 ? "absent" : "present"
        }
    }

    /// Waits up to `timeout` for exactly one banner root with the whole label, opens its Options, presses the text
    /// input action titled `action` (the driver passes "Reply" when the request names none), types `text` into the
    /// reply field and sends it with Return
    /// (CApiNotificationCenter.swift:389-422; the order of NotificationCApiUITests.swift:148-151).
    static func bannerReply(app player: Player, appName: String, title: String, subtitle: String?, body: String,
                            action: String, text: String, timeout: TimeInterval) -> SystemUIResult {
        perform(presses: true) {
            let anchor = BannerAnchor(appName: appName, title: title, subtitle: subtitle, body: body)
            let root = try waitForRoot(anchor, timeout: timeout)
            _ = try openOptions(root, anchor, player: player, missingIsAnswer: false)
            try pressMenuItem(action, root, anchor, player: player)
            try reply(text, root, anchor)
            return nil
        }
    }

    private static var center: XCUIApplication {
        XCUIApplication(bundleIdentifier: Labels.notificationCenterBundleIdentifier)
    }

    private static func rootQuery(_ anchor: BannerAnchor) -> XCUIElementQuery {
        center.groups.matching(NSPredicate(format: "label == %@", anchor.label))
    }

    private static func permissionPromptPredicate(appName: String) -> NSPredicate {
        NSCompoundPredicate(orPredicateWithSubpredicates: Labels.permissionPromptPrefixes(appName: appName).map {
            NSPredicate(format: "label BEGINSWITH %@", $0)
        })
    }

    /// Rule R11: exactly one root with the whole label and an identifier.
    private static func waitForRoot(_ anchor: BannerAnchor, timeout: TimeInterval) throws -> NotificationRoot {
        let deadline = Date().addingTimeInterval(timeout)
        while true {
            let matches = rootQuery(anchor)
            let count = matches.count
            if count > 1 {
                throw Failure(.ambiguous, "\(count) roots of the banner")
            }
            if count == 1 {
                let element = matches.element
                let identifier = element.identifier
                guard anchor.matches(element.label), !identifier.isEmpty else {
                    throw Failure(.notFound, "the root of the banner has another label or no identifier")
                }
                try checkInterruption()
                return NotificationRoot(anchor: anchor, groupIdentifier: identifier, appearedAt: Date())
            }
            guard Date() < deadline else {
                throw Failure(.timeout, "no root of the banner in \(timeout)s")
            }
            Thread.sleep(forTimeInterval: 0.1)
        }
    }

    /// Rule R11: the root now, exactly one, the same group as when it was found.
    private static func rootElement(_ root: NotificationRoot, _ anchor: BannerAnchor) throws -> XCUIElement {
        let element = try exactlyOne(rootQuery(anchor), "root of the banner")
        guard element.identifier == root.groupIdentifier else {
            throw Failure(.changed, "the root of the banner was replaced")
        }
        return element
    }

    private static func optionsQuery(in rootElement: XCUIElement) -> XCUIElementQuery {
        rootElement.menuButtons.matching(NSPredicate(format: "title IN %@", Labels.notificationOptions))
    }

    /// Rule R14: exactly one open menu after Options.
    private static func waitForOneOpenMenu() throws {
        let deadline = Date().addingTimeInterval(menuTimeout)
        while true {
            let count = try openMenuFrames().count
            if count == 1 { break }
            guard count == 0, Date() < deadline else {
                throw Failure(count == 0 ? .timeout : .ambiguous, "\(count) open menus after Options")
            }
            Thread.sleep(forTimeInterval: 0.1)
        }
        try checkInterruption()
    }

    /// Rules R5 and R15 for a press while the player runs in front: its one process is HELLO's pid, and it is in the
    /// foreground (XCUITest's state, as the source's `.foreground`).
    private static func checkLivePlayer(_ player: Player, before name: String) throws {
        _ = try appPID(player)
        try checkAppState(player.app, bundleId: player.bundleId, .foreground, before: name)
    }

    /// Hovers the root 1 s after it appeared, presses its Options and waits for exactly one open menu
    /// (CApiNotificationCenter.swift:276-335). `missingIsAnswer`: when the root shows no Options within 5 s of the
    /// hover, returns false instead of failing (nothing more is pressed).
    private static func openOptions(_ root: NotificationRoot, _ anchor: BannerAnchor, player: Player,
                                    missingIsAnswer: Bool) throws -> Bool {
        // Rule R14: no menu of Notification Center open before Options.
        guard try openMenuFrames().isEmpty else {
            throw Failure(.changed, "a menu of Notification Center is open before Options")
        }
        let wait = settleAfterAppear - Date().timeIntervalSince(root.appearedAt)
        if wait > 0 {
            Thread.sleep(forTimeInterval: wait)
        }
        let element = try rootElement(root, anchor)
        // Rules R15 and R12 before the hover.
        try centerCheckBeforePress(element, kind: { .banner(rootFrame: try rootElement(root, anchor).frame) },
                                   stateCheck: { try checkLivePlayer(player, before: "hover of the banner") },
                                   name: "hover of the banner")
        element.hover()
        try checkInterruption()
        let deadline = Date().addingTimeInterval(menuTimeout)
        while optionsQuery(in: try rootElement(root, anchor)).count == 0 {
            guard Date() < deadline else {
                if missingIsAnswer {
                    try checkInterruption()
                    return false
                }
                throw Failure(.timeout, "the banner shows no Options")
            }
            Thread.sleep(forTimeInterval: 0.1)
        }
        let options = try exactlyOne(optionsQuery(in: try rootElement(root, anchor)), "Options of the banner")
        // Rules R11, R12, R13, R15.
        _ = try pressInCenter(options, root: root, press: .options,
                              kind: { .banner(rootFrame: try rootElement(root, anchor).frame) },
                              stateCheck: { try checkLivePlayer(player, before: "Options of the banner") },
                              name: "Options of the banner")
        // Rule R14: exactly one open menu after Options.
        try waitForOneOpenMenu()
        return true
    }

    /// The items titled `title` (title or identifier) inside the one open menu (CApiNotificationCenter.swift:340-361).
    private static func centerMenuItems(_ title: String) throws -> [XCUIElement] {
        let menus = try openMenuFrames()
        guard menus.count == 1, let menu = menus.first else {
            throw Failure(menus.isEmpty ? .notFound : .ambiguous, "\(menus.count) open menus")
        }
        return center.menuItems.matching(NSPredicate(format: "title == %@ OR identifier == %@", title, title))
            .allElementsBoundByIndex.filter { menu.contains($0.frame) && $0.frame.width > 0 }
    }

    /// Rule R14: the item exactly once inside the one open menu.
    private static func centerMenuItem(_ title: String) throws -> XCUIElement {
        let items = try centerMenuItems(title)
        guard items.count == 1, let item = items.first else {
            throw Failure(items.isEmpty ? .notFound : .ambiguous, "\(items.count) items of that title in the open menu")
        }
        return item
    }

    /// Presses the item `title` of the menu the root's Options opened; the root is still the same one and the menu
    /// the only open one (CApiNotificationCenter.swift:365-370).
    private static func pressMenuItem(_ title: String, _ root: NotificationRoot, _ anchor: BannerAnchor,
                                      player: Player) throws {
        _ = try rootElement(root, anchor)
        let item = try centerMenuItem(title)
        // Rules R11, R12, R13, R14, R15.
        _ = try pressInCenter(item, root: root, press: .menuItem,
                              kind: { _ = try rootElement(root, anchor); _ = try centerMenuItem(title); return .menuItem },
                              stateCheck: { try checkLivePlayer(player, before: "menu item of the banner") },
                              name: "menu item of the banner")
    }

    /// Closes the one open menu with Escape, Notification Center in front, and waits until no menu is open
    /// (CApiNotificationCenter.swift:372-387).
    private static func escapeMenu(_ root: NotificationRoot, _ anchor: BannerAnchor) throws {
        _ = try rootElement(root, anchor)
        let menus = try openMenuFrames()
        guard menus.count == 1 else {
            throw Failure(menus.isEmpty ? .notFound : .ambiguous, "\(menus.count) open menus before Escape")
        }
        // Rule R18.
        try checkCenterInFront(name: "the menu's Escape")
        center.typeKey(XCUIKeyboardKey.escape.rawValue, modifierFlags: [])
        try checkInterruption()
        try waitUntil("the menu closing", timeout: menuTimeout) { try openMenuFrames().isEmpty }
    }

    /// Waits for the reply field in the root, types `text` and sends it with Return; the root and the field are
    /// found again before typing and before Return (CApiNotificationCenter.swift:404-422). Rule R18.
    private static func reply(_ text: String, _ root: NotificationRoot, _ anchor: BannerAnchor) throws {
        let deadline = Date().addingTimeInterval(menuTimeout)
        while try rootElement(root, anchor).textViews.count == 0 {
            guard Date() < deadline else {
                throw Failure(.timeout, "no reply field in the banner")
            }
            Thread.sleep(forTimeInterval: 0.1)
        }
        let field = try replyField(root, anchor)
        try checkCenterInFront(name: "the reply's text")
        field.typeText(text)
        try checkInterruption()
        let again = try replyField(root, anchor)
        try checkCenterInFront(name: "the reply's Return")
        again.typeKey(XCUIKeyboardKey.return.rawValue, modifierFlags: [])
        try checkInterruption()
    }

    /// The reply field inside the root: exactly one text view, with the keyboard focus (CApiNotificationCenter.swift:
    /// 391-402). The placeholder is not compared (the source compared its own app's; this one is the player's).
    private static func replyField(_ root: NotificationRoot, _ anchor: BannerAnchor) throws -> XCUIElement {
        let field = try exactlyOne(try rootElement(root, anchor).textViews, "reply field in the banner")
        guard hasKeyboardFocus(field) == true else {
            throw Failure(.notFront, "the reply field does not have the keyboard focus")
        }
        return field
    }

    /// Whether `element` has the keyboard focus; nil when it cannot be read (CApiApp.swift:181-183).
    private static func hasKeyboardFocus(_ element: XCUIElement) -> Bool? {
        element.value(forKey: "hasKeyboardFocus") as? Bool
    }

    /// Rule R18: Notification Center is the frontmost app (CApiNotificationCenter.swift:613-618).
    private static func checkCenterInFront(name: String) throws {
        let centers = OverlayCheck.pids(of: Labels.notificationCenterBundleIdentifier)
        guard let front = OverlayCheck.frontmostPID(), centers.contains(front) else {
            throw Failure(.notFront, "Notification Center is not the frontmost app before \(name)")
        }
    }

    private static func waitForPermissionPrompt(appName: String, timeout: TimeInterval) throws -> NotificationRoot {
        let deadline = Date().addingTimeInterval(timeout)
        while true {
            let matches = center.groups.matching(permissionPromptPredicate(appName: appName))
            let count = matches.count
            if count > 1 {
                throw Failure(.ambiguous, "\(count) permission prompts")
            }
            if count == 1 {
                let element = matches.element
                guard !element.identifier.isEmpty else {
                    throw Failure(.notFound, "the permission prompt has no identifier")
                }
                try checkInterruption()
                return NotificationRoot(anchor: nil, groupIdentifier: element.identifier, appearedAt: Date())
            }
            guard Date() < deadline else {
                throw Failure(.timeout, "no permission prompt in \(timeout)s")
            }
            Thread.sleep(forTimeInterval: 0.1)
        }
    }

    private static func promptElement(_ prompt: NotificationRoot, appName: String) throws -> XCUIElement {
        let element = try exactlyOne(center.groups.matching(permissionPromptPredicate(appName: appName)), "permission prompt")
        guard element.identifier == prompt.groupIdentifier else {
            throw Failure(.changed, "the permission prompt was replaced")
        }
        return element
    }

    private static func answerPermissionPrompt(_ prompt: NotificationRoot, appName: String, allow: Bool,
                                               expecting banner: BannerAnchor?) throws -> NotificationRoot? {
        let wait = settleAfterAppear - Date().timeIntervalSince(prompt.appearedAt)
        if wait > 0 {
            Thread.sleep(forTimeInterval: wait)
        }
        // Rule R14: no menu of Notification Center open before Options.
        guard try openMenuFrames().isEmpty else {
            throw Failure(.changed, "a menu of Notification Center is open before Options")
        }
        let rootElement = try promptElement(prompt, appName: appName)
        // Rule R12 before the hover.
        try centerCheckBeforePress(rootElement, kind: { .banner(rootFrame: try promptElement(prompt, appName: appName).frame) },
                                   stateCheck: nil, name: "hover of the permission prompt")
        rootElement.hover()
        try checkInterruption()
        let deadline = Date().addingTimeInterval(menuTimeout)
        while optionsQuery(in: try promptElement(prompt, appName: appName)).count == 0 {
            guard Date() < deadline else {
                throw Failure(.timeout, "the permission prompt shows no Options")
            }
            Thread.sleep(forTimeInterval: 0.1)
        }
        let options = try exactlyOne(optionsQuery(in: try promptElement(prompt, appName: appName)), "Options of the prompt")
        _ = try pressInCenter(options, root: prompt, press: .promptOptions,
                              kind: { .banner(rootFrame: try promptElement(prompt, appName: appName).frame) },
                              stateCheck: nil, name: "Options of the permission prompt")
        try waitForOneOpenMenu()
        let titles = allow ? Labels.permissionAllow : Labels.permissionDontAllow
        let menus = try openMenuFrames()
        guard menus.count == 1, let menu = menus.first else {
            throw Failure(.ambiguous, "\(menus.count) open menus")
        }
        // Rule R14: the item exactly once inside the one open menu.
        let items = center.menuItems.matching(NSPredicate(format: "title IN %@", titles))
            .allElementsBoundByIndex.filter { menu.contains($0.frame) && $0.frame.width > 0 }
        guard items.count == 1, let item = items.first else {
            throw Failure(items.isEmpty ? .notFound : .ambiguous, "\(items.count) items \(titles[0]) in the prompt's menu")
        }
        _ = try promptElement(prompt, appName: appName)
        return try pressInCenter(item, root: prompt, press: .promptAnswer, kind: { .menuItem }, stateCheck: nil,
                                 name: "permission item \(titles[0])", expecting: banner)
    }

    /// Rule R15 (CApiNotificationCenter.swift:588-597): "behind" is AppKit's view; the other states stay XCUITest's;
    /// not running also needs no process of the bundle id in AppKit (HM-1: the old generation is gone).
    private static func checkAppState(_ app: XCUIApplication, bundleId: String, _ expected: AppState, before name: String) throws {
        let behind = isBehind(bundleId: bundleId)
        noteDisagreement(xcuiState: app.state, appKitBehind: behind, at: "before \(name)")
        var matches = expected == .background ? behind : app.state == expected.xcuiState
        if expected == .notRunning {
            matches = matches && OverlayCheck.pids(of: bundleId).isEmpty
        }
        guard matches else {
            throw Failure(.wrongState, "the app is \(app.state.rawValue) (behind for AppKit: \(behind)), not \(expected) before \(name)")
        }
    }

    /// Writes into the test's activity log when XCUITest and AppKit disagree about the app.
    private static func noteDisagreement(xcuiState: XCUIApplication.State, appKitBehind: Bool, at name: String) {
        let xcuiBehind = xcuiState == .runningBackground
        guard xcuiBehind != appKitBehind else { return }
        XCTContext.runActivity(named: "NTK-NOTE app state: XCUITest \(xcuiState.rawValue), AppKit "
                               + (appKitBehind ? "behind" : "not behind") + " at \(name)") { _ in }
    }

    /// Rule R13: every click into Notification Center. The groups are read when the check starts and again right
    /// before the click: if anything came, went or moved in between, nothing is pressed. They are read once more
    /// after the click until the reads settle, and `CenterLayoutRule` says whether a notification may have arrived
    /// or the reads cannot tell (both fail). Detection in the VM, not a guard (UI tests never run on the Mac).
    private static func pressInCenter(_ element: XCUIElement, root: NotificationRoot, press: CenterPressContext.Press,
                                      kind: () throws -> NotificationPressKind, stateCheck: (() throws -> Void)?,
                                      name: String, expecting banner: BannerAnchor? = nil) throws -> NotificationRoot? {
        let atCheck = try centerGroups()
        try centerCheckBeforePress(element, kind: kind, stateCheck: stateCheck, name: name)
        let beforePress = try centerGroups()
        guard CenterLayoutRule.beforeClick(atCheck: atCheck, beforeClick: beforePress) == .clear else {
            throw Failure(.changed, "Notification Center changed between the check and \(name); nothing was pressed")
        }
        element.click()
        let context = CenterPressContext(press: press, osMajor: ProcessInfo.processInfo.operatingSystemVersion.majorVersion)
        let clicked = ProcessInfo.processInfo.systemUptime
        func since() -> TimeInterval { ProcessInfo.processInfo.systemUptime - clicked }
        var reads = [try centerRead(expecting: banner, at: since)]
        while !CenterLayoutRule.readsAreDone(beforeClick: beforePress, reads: reads, pressedRoot: root.groupIdentifier,
                                             context: context, expectingBanner: banner != nil),
              since() < CenterLayoutRule.settleTimeout {
            Thread.sleep(forTimeInterval: min(CenterLayoutRule.settleInterval, max(0, CenterLayoutRule.settleTimeout - since())))
            reads.append(try centerRead(expecting: banner, at: since))
        }
        let verdict = CenterLayoutRule.afterClickSettling(beforeClick: beforePress, reads: reads, deadline: CenterLayoutRule.settleTimeout,
                                                          pressedRoot: root.groupIdentifier, context: context)
        var broughtRoot: NotificationRoot?
        if let banner, let identifier = reads.compactMap(\.expectedBanner).first {
            broughtRoot = NotificationRoot(anchor: banner, groupIdentifier: identifier, appearedAt: Date())
        }
        switch verdict {
        case .clear:
            break
        case .arrived:
            throw Failure(.arrived, "a notification arrived while pressing \(name); the press may have reached another notification")
        case .cannotTell, .changed:
            throw Failure(.changed, "Notification Center changed while pressing \(name) in a way the reads cannot tell apart")
        }
        try checkInterruption()
        return broughtRoot
    }

    /// Rules R15 and R12, waited for up to 10 s while the overlay is not clear.
    private static func centerCheckBeforePress(_ element: XCUIElement, kind: () throws -> NotificationPressKind,
                                               stateCheck: (() throws -> Void)?, name: String) throws {
        let start = Date()
        while true {
            try stateCheck?()
            let frame = element.frame
            guard frame.width > 0, frame.height > 0 else {
                throw Failure(.notFound, "\(name) has an empty frame")
            }
            let verdict = NotificationOverlayRule.verdict(point: CGPoint(x: frame.midX, y: frame.midY), kind: try kind(),
                                                          windows: try OverlayCheck.readWindows(),
                                                          displays: OverlayCheck.displays())
            if verdict == .clear { return }
            guard Date().timeIntervalSince(start) < notificationOverlayTimeout else {
                throw Failure(.covered, "\(name) is not on Notification Center's window (\(verdict))")
            }
            Thread.sleep(forTimeInterval: 0.2)
        }
    }

    // MARK: Notification Center reads (CApiNotificationCenter.swift:44-103)

    private static func centerGroups() throws -> [CenterGroup] {
        try centerRead(expecting: nil, at: { 0 }).groups
    }

    /// The groups Notification Center shows now (identifier, frame and parent only; no label is kept), and the
    /// identifier of the one group whose whole label is `banner`'s.
    private static func centerRead(expecting banner: BannerAnchor?, at time: () -> TimeInterval) throws -> CenterRead {
        let root: XCUIElementSnapshot
        do {
            root = try center.snapshot()
        } catch {
            throw Failure(.unreadable, "Notification Center's tree could not be read")
        }
        var out: [CenterGroup] = []
        var bannerGroups: [String] = []
        func visit(_ node: XCUIElementSnapshot, parent: String?) {
            var below = parent
            if node.elementType == .group, node.frame.width > 0, node.frame.height > 0 {
                out.append(CenterGroup(identifier: node.identifier, frame: node.frame, parent: parent))
                if let banner, !node.identifier.isEmpty, banner.matches(node.label) {
                    bannerGroups.append(node.identifier)
                }
            }
            if node.elementType == .group, !node.identifier.isEmpty {
                below = node.identifier
            }
            for child in node.children {
                visit(child, parent: below)
            }
        }
        visit(root, parent: nil)
        return CenterRead(out, at: time(), expectedBanner: bannerGroups.count == 1 ? bannerGroups[0] : nil)
    }

    /// Frames of the menus of Notification Center that are open now (outside the menu bar, with a visible frame).
    private static func openMenuFrames() throws -> [CGRect] {
        let root: XCUIElementSnapshot
        do {
            root = try center.snapshot()
        } catch {
            throw Failure(.unreadable, "Notification Center's tree could not be read")
        }
        var frames: [CGRect] = []
        func visit(_ node: XCUIElementSnapshot, inMenuBar: Bool) {
            let menuBar = inMenuBar || node.elementType == .menuBar
            if node.elementType == .menu && !menuBar && node.frame.width > 0 && node.frame.height > 0 {
                frames.append(node.frame)
            }
            for child in node.children {
                visit(child, inMenuBar: menuBar)
            }
        }
        visit(root, inMenuBar: false)
        return frames
    }
}

// MARK: - Labels (CApiOverlay.swift:18-55, the subset used here; OtherApps' Finder)

extension SystemUI {
    enum Labels {
        static let notificationCenterBundleIdentifier = "com.apple.notificationcenterui"
        static let openAndSavePanelServiceBundleIdentifier = "com.apple.appkit.xpc.openAndSavePanelService"
        static let finderBundleIdentifier = "com.apple.finder"
        /// The full-display windows in front of every app that take no click (the 15.8.3 VM, stage 0c).
        static let passiveFullDisplayOwners: Set<String> = [
            "com.apple.dt.AutomationModeUI",
            notificationCenterBundleIdentifier,
            "com.apple.dock"
        ]
        static let notificationListIdentifier = "AXNotificationListItems"
        static let wherePopup = "where popup"
        static let columnView = "ColumnView"
        static let openPanel = "open-panel"
        static let savePanel = "save-panel"
        static let okButton = "OKButton"
        static let cancelButton = "CancelButton"
        static func alertButtonIdentifier(_ number: Int) -> String { "action-button-\(number)" }
        /// The alert's help button (CApiOverlay.swift:38).
        static let help = ["Help", "ヘルプ"]
        /// The alert's suppression checkbox, Apple's spelling (CApiOverlay.swift:39).
        static let alertSuppressionCheckbox = "supression-checkbox"
        /// Copy of the share picker, macOS 26 only (CApiOverlay.swift:56-57).
        static let copy = ["Copy", "コピー"]
        static let notificationLabelSeparator = ", "
        /// The menu button a root shows on hover; it carries the text as its title (the label is empty).
        static let notificationOptions = ["Options", "オプション"]
        /// The start of the permission prompt's label (`“<app>” Notifications, ...`). en only, as the source's.
        static func permissionPromptPrefixes(appName: String) -> [String] {
            ["\u{201C}\(appName)\u{201D} Notifications"]
        }
        static let permissionAllow = ["Allow", "許可"]
        static let permissionDontAllow = ["Don\u{2019}t Allow", "許可しない"]
    }
}

// MARK: - Overlay rule (CApiOverlay.swift:73-199)

extension SystemUI {

    /// One on-screen window as the check reads it: owner, layer, alpha and bounds only.
    struct ScreenWindow: Equatable {
        let pid: Int32
        let owner: String?
        let layer: Int
        let alpha: Double
        let bounds: CGRect
    }

    enum OverlayVerdict: Equatable {
        case clear
        case blocked
        case notificationCenter
        case noWindow
    }

    /// The pure rule of the check before a press (Rule R6).
    enum OverlayRule {

        /// `CGWindowLevelForKey(.cursorWindow)`: the cursor and anything above it take no click.
        static let cursorLayer = 2_147_483_630

        static func isPassive(_ window: ScreenWindow, displays: [CGRect]) -> Bool {
            if window.alpha <= 0 { return true }
            if window.layer >= cursorLayer { return true }
            if let owner = window.owner, Labels.passiveFullDisplayOwners.contains(owner),
               displays.contains(window.bounds) {
                return true
            }
            return false
        }

        /// `windows` are front to back. `notificationAreas` are the frames of Notification Center's banner list.
        static func verdict(point: CGPoint, elementFrame: CGRect, windows: [ScreenWindow],
                            displays: [CGRect], allowedPIDs: Set<Int32>,
                            notificationAreas: [CGRect] = []) -> OverlayVerdict {
            let active = windows.filter { !isPassive($0, displays: displays) }
            guard let hitIndex = active.firstIndex(where: { $0.bounds.contains(point) }) else {
                return .noWindow
            }
            let hit = active[hitIndex]
            guard allowedPIDs.contains(hit.pid) else {
                return hit.owner == Labels.notificationCenterBundleIdentifier ? .notificationCenter : .blocked
            }
            let notificationInFront = active[..<hitIndex].contains {
                $0.owner == Labels.notificationCenterBundleIdentifier && $0.bounds.intersects(elementFrame)
            }
            if notificationInFront || notificationAreas.contains(where: { $0.contains(point) }) {
                return .notificationCenter
            }
            return .clear
        }
    }

    /// Reads the on-screen windows for `OverlayRule`. Read-only.
    enum OverlayCheck {

        static func readWindows() throws -> [ScreenWindow] {
            guard let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID)
                    as? [[String: Any]] else {
                throw Failure(.unreadable, "the window list could not be read")
            }
            var owners: [Int32: String?] = [:]
            return try list.map { entry in
                guard let pid = (entry[kCGWindowOwnerPID as String] as? NSNumber)?.int32Value,
                      let layer = (entry[kCGWindowLayer as String] as? NSNumber)?.intValue,
                      let boundsDictionary = entry[kCGWindowBounds as String] as? NSDictionary,
                      let bounds = CGRect(dictionaryRepresentation: boundsDictionary as CFDictionary) else {
                    throw Failure(.unreadable, "a window lacks its owner, layer or bounds")
                }
                let alpha = (entry[kCGWindowAlpha as String] as? NSNumber)?.doubleValue ?? 1
                let owner: String?
                if let known = owners[pid] {
                    owner = known
                } else {
                    owner = NSRunningApplication(processIdentifier: pid)?.bundleIdentifier
                    owners[pid] = owner
                }
                return ScreenWindow(pid: pid, owner: owner, layer: layer, alpha: alpha, bounds: bounds)
            }
        }

        static func displays() -> [CGRect] {
            var count: UInt32 = 0
            guard CGGetActiveDisplayList(0, nil, &count) == .success, count > 0 else { return [] }
            var ids = [CGDirectDisplayID](repeating: 0, count: Int(count))
            guard CGGetActiveDisplayList(count, &ids, &count) == .success else { return [] }
            return ids.prefix(Int(count)).map { CGDisplayBounds($0) }
        }

        /// Frames of Notification Center's banner list, from one snapshot; empty when Notification Center does not run.
        static func notificationAreas() throws -> [CGRect] {
            guard !pids(of: Labels.notificationCenterBundleIdentifier).isEmpty else { return [] }
            let center = XCUIApplication(bundleIdentifier: Labels.notificationCenterBundleIdentifier)
            let root: XCUIElementSnapshot
            do {
                root = try center.snapshot()
            } catch {
                throw Failure(.unreadable, "Notification Center's tree could not be read")
            }
            var frames: [CGRect] = []
            func visit(_ node: XCUIElementSnapshot) {
                if node.identifier == Labels.notificationListIdentifier, node.frame.width > 0, node.frame.height > 0 {
                    frames.append(node.frame)
                }
                for child in node.children {
                    visit(child)
                }
            }
            visit(root)
            return frames
        }

        static func pids(of bundleIdentifier: String) -> Set<Int32> {
            Set(NSRunningApplication.runningApplications(withBundleIdentifier: bundleIdentifier).map(\.processIdentifier))
        }

        static func frontmostPID() -> Int32? {
            NSWorkspace.shared.frontmostApplication?.processIdentifier
        }
    }
}

// MARK: - Notification Center rules (CApiNotificationRules.swift:149-614, unchanged but for the names)

extension SystemUI {

    /// What a press inside Notification Center hits.
    enum NotificationPressKind: Equatable {
        /// The body or `Options` of a banner root (also the permission prompt's root), with the root's frame now.
        case banner(rootFrame: CGRect)
        /// An item of the menu that the root's `Options` opened.
        case menuItem
    }

    /// Rule R12.
    enum NotificationOverlayRule {

        static func isPassive(_ window: ScreenWindow, displays: [CGRect]) -> Bool {
            if window.alpha <= 0 { return true }
            if window.layer >= OverlayRule.cursorLayer { return true }
            if let owner = window.owner, owner != Labels.notificationCenterBundleIdentifier,
               Labels.passiveFullDisplayOwners.contains(owner), displays.contains(window.bounds) {
                return true
            }
            return false
        }

        /// `windows` front to back. Banner: the frontmost window at the point belongs to Notification Center and is
        /// the only Notification Center window that holds the whole root. Menu item: the frontmost window at the point
        /// belongs to Notification Center.
        static func verdict(point: CGPoint, kind: NotificationPressKind, windows: [ScreenWindow],
                            displays: [CGRect]) -> OverlayVerdict {
            let active = windows.filter { !isPassive($0, displays: displays) }
            guard let hit = active.first(where: { $0.bounds.contains(point) }) else { return .noWindow }
            guard hit.owner == Labels.notificationCenterBundleIdentifier else { return .blocked }
            switch kind {
            case .menuItem:
                return .clear
            case .banner(let rootFrame):
                guard rootFrame.width > 0, rootFrame.height > 0, rootFrame.contains(point) else { return .blocked }
                let holders = active.filter {
                    $0.owner == Labels.notificationCenterBundleIdentifier && $0.bounds.contains(rootFrame)
                }
                return holders.count == 1 && holders[0] == hit ? .clear : .blocked
            }
        }
    }

    /// One group Notification Center shows: identifier (empty when none), frame, and the identifier of the nearest
    /// group above it that has one. No label.
    struct CenterGroup: Equatable {
        let identifier: String
        let frame: CGRect
        let parent: String?

        init(identifier: String, frame: CGRect, parent: String? = nil) {
            self.identifier = identifier
            self.frame = frame
            self.parent = parent
        }
    }

    enum CenterPressVerdict: Equatable {
        case clear
        case changed
        case arrived
        case cannotTell
    }

    struct CenterRead: Equatable {
        let groups: [CenterGroup]
        let at: TimeInterval
        let expectedBanner: String?

        init(_ groups: [CenterGroup], at: TimeInterval = 0, expectedBanner: String? = nil) {
            self.groups = groups
            self.at = at
            self.expectedBanner = expectedBanner
        }
    }

    /// What was pressed and on which macOS: the exceptions seen on 26 apply only on 26 and only to their press.
    struct CenterPressContext: Equatable {
        enum Press: Hashable {
            case body, options, menuItem, promptOptions, promptAnswer
        }
        let press: Press
        let osMajor: Int
    }

    /// Rule R13: the comparison of Notification Center's groups around a press (the source's, unchanged). Not seen,
    /// by design: a notification that took the click and went away before the read after it; a new one with the
    /// identifier, frame and size of one that went; one merged into the last banner exactly when the list collapsed
    /// onto it; anything between the last read and the event XCTest synthesizes.
    enum CenterLayoutRule {

        static let listIdentifiers: Set<String> = ["AXNotificationListItems"]

        static func beforeClick(atCheck: [CenterGroup], beforeClick: [CenterGroup]) -> CenterPressVerdict {
            sameGroups(atCheck, beforeClick) ? .clear : .changed
        }

        static func afterClick(beforeClick: [CenterGroup], afterClick: [CenterGroup], pressedRoot: String,
                               context: CenterPressContext) -> CenterPressVerdict {
            let before = Dictionary(grouping: beforeClick.filter { !$0.identifier.isEmpty }, by: \.identifier)
            let after = Dictionary(grouping: afterClick.filter { !$0.identifier.isEmpty }, by: \.identifier)
            for (identifier, groups) in after where groups.count > (before[identifier]?.count ?? 0) {
                return .arrived
            }
            let on26 = context.osMajor >= 26
            func partOfRoot(_ group: CenterGroup) -> Bool {
                !pressedRoot.isEmpty && group.identifier != pressedRoot && group.parent == pressedRoot
            }
            func isList(_ identifier: String) -> Bool {
                listIdentifiers.contains(identifier) && before[identifier]?.count == 1 &&
                    beforeClick.contains { $0.parent == identifier && !$0.identifier.isEmpty }
            }
            func same(_ a: CGRect, _ b: CGRect) -> Bool {
                a == b
            }
            // 15.8.3: when the pressed banner goes and one banner is left, the list goes and that banner takes the
            // list's frame. On 26, for a press of a banner's body only, it may be drawn wider by its highlight.
            func collapsedOnto(_ identifier: String, _ groups: [CenterGroup]) -> Bool {
                guard groups.count == 1, before[identifier]?.count == 1, let banner = before[identifier]?.first,
                      let list = banner.parent, isList(list), after[list] == nil,
                      let listFrame = before[list]?.first?.frame,
                      before[pressedRoot]?.count == 1, before[pressedRoot]?.first?.parent == list, after[pressedRoot] == nil else {
                    return false
                }
                let held = Set(beforeClick.filter { $0.parent == list && !$0.identifier.isEmpty }.map(\.identifier))
                guard held == [pressedRoot, identifier] else { return false }
                return same(groups[0].frame, listFrame) ||
                    (on26 && context.press == .body && highlightedCollapse(listFrame, groups[0].frame))
            }
            // 26.6.2: answering the permission prompt moved the pointer's highlight from the root to the banner below.
            var highlightTaken = false
            func highlightedAfterTheRootWent(_ identifier: String, _ groups: [CenterGroup]) -> Bool {
                guard on26, context.press == .promptAnswer, !highlightTaken, groups.count == 1,
                      before[identifier]?.count == 1, let old = before[identifier]?.first, let list = old.parent, isList(list),
                      groups[0].parent == list, before[pressedRoot]?.count == 1, after[pressedRoot] == nil,
                      before[pressedRoot]?.first?.parent == list,
                      groups[0].frame.width == old.frame.width + Self.highlightLeft,
                      groups[0].frame.height == old.frame.height + Self.highlightTop,
                      groups[0].frame.maxX == old.frame.maxX else {
                    return false
                }
                highlightTaken = true
                return true
            }
            func highlightMovedFromRoot(_ identifier: String, _ groups: [CenterGroup]) -> Bool {
                if highlightedAfterTheRootWent(identifier, groups) {
                    return true
                }
                guard on26, context.press == .promptAnswer, !highlightTaken, groups.count == 1,
                      before[identifier]?.count == 1, let old = before[identifier]?.first, let list = old.parent, isList(list),
                      groups[0].parent == list, before[pressedRoot]?.count == 1, after[pressedRoot]?.count == 1,
                      let rootOld = before[pressedRoot]?.first, let rootNew = after[pressedRoot]?.first,
                      rootOld.parent == list, rootNew.parent == list, old.frame.minY > rootOld.frame.minY else {
                    return false
                }
                guard same(rootNew.frame, Self.unhighlighted(rootOld.frame)), same(groups[0].frame, Self.highlighted(old.frame)) else {
                    return false
                }
                highlightTaken = true
                return true
            }
            for (identifier, groups) in after where identifier != pressedRoot && !isList(identifier) {
                let own = groups.filter { !partOfRoot($0) }
                let grown: Bool
                if on26, own.count == 1, before[identifier]?.count == 1, let old = before[identifier]?.first {
                    grown = own[0].frame.width > old.frame.width || own[0].frame.height > old.frame.height
                } else {
                    grown = own.map { area($0.frame) }.reduce(0, +) > (before[identifier] ?? []).map { area($0.frame) }.reduce(0, +)
                }
                if grown && !collapsedOnto(identifier, own) && !highlightMovedFromRoot(identifier, own) {
                    return .cannotTell
                }
            }
            // 26.6.2 and 15.8.3: the pressed root, closing, read once more without its identifier.
            var rest = afterClick.filter { $0.identifier.isEmpty && !partOfRoot($0) }
            if after[pressedRoot] == nil, let index = rest.firstIndex(where: { Self.closingRoot($0, beforeClick, pressedRoot, context) }) {
                rest.remove(at: index)
            }
            var unnamedBefore = beforeClick.filter { $0.identifier.isEmpty }.map(\.frame)
            for group in rest {
                guard let index = unnamedBefore.firstIndex(of: group.frame) else {
                    return .cannotTell
                }
                unnamedBefore.remove(at: index)
            }
            return .clear
        }

        static let closingRootPresses: Set<CenterPressContext.Press> = [.promptAnswer, .body, .menuItem]

        static func closingRoot(_ group: CenterGroup, _ beforeClick: [CenterGroup], _ pressedRoot: String,
                                _ context: CenterPressContext) -> Bool {
            let roots = beforeClick.filter { $0.identifier == pressedRoot && !pressedRoot.isEmpty }
            guard group.identifier.isEmpty, roots.count == 1, let root = roots.first, group.parent == root.parent else {
                return false
            }
            if context.osMajor >= 26 {
                guard closingRootPresses.contains(context.press) else { return false }
                return group.frame == root.frame || group.frame == highlighted(root.frame)
            }
            return context.press == .body && group.frame == highlighted(root.frame)
        }

        /// The highlight of 26.6.2: 6 points to the left, 4 to the top.
        static let highlightLeft: CGFloat = 6
        static let highlightTop: CGFloat = 4

        static func highlighted(_ frame: CGRect) -> CGRect {
            CGRect(x: frame.minX - highlightLeft, y: frame.minY - highlightTop,
                   width: frame.width + highlightLeft, height: frame.height + highlightTop)
        }

        static func unhighlighted(_ frame: CGRect) -> CGRect {
            CGRect(x: frame.minX + highlightLeft, y: frame.minY + highlightTop,
                   width: frame.width - highlightLeft, height: frame.height - highlightTop)
        }

        private static func highlightedCollapse(_ frame: CGRect, _ drawn: CGRect) -> Bool {
            drawn == CGRect(x: frame.minX - highlightLeft, y: frame.minY, width: frame.width + highlightLeft, height: frame.height)
        }

        private static func area(_ frame: CGRect) -> CGFloat {
            frame.width * frame.height
        }

        /// The reads after the click: the expected banner is set aside only when it is the one identifier that came
        /// and a read confirmed it; otherwise the reads must settle before `deadline`, and every read before the
        /// settled pair must be clear or an allowed step (15: the two steps of a body press; 26: towards settled).
        static func afterClickSettling(beforeClick: [CenterGroup], reads: [CenterRead], deadline: TimeInterval,
                                       pressedRoot: String, context: CenterPressContext) -> CenterPressVerdict {
            guard !reads.isEmpty else {
                return .cannotTell
            }
            let arrived = arrivedIdentifiers(beforeClick: beforeClick, reads: reads.map(\.groups))
            let confirmed = Set(reads.compactMap(\.expectedBanner))
            var groupsRead = reads.map(\.groups)
            if !arrived.isEmpty {
                guard arrived.count == 1, confirmed == arrived, let banner = arrived.first else {
                    return .arrived
                }
                groupsRead = without(banner, groupsRead)
            }
            let verdicts = groupsRead.map { afterClick(beforeClick: beforeClick, afterClick: $0, pressedRoot: pressedRoot, context: context) }
            if verdicts.contains(.arrived) {
                return .arrived
            }
            if groupsRead.count == 1 {
                return verdicts[0] == .clear && reads[0].at <= deadline ? .clear : .cannotTell
            }
            guard let settled = groupsRead.indices.dropFirst().first(where: {
                sameGroups(groupsRead[$0 - 1], groupsRead[$0]) && reads[$0].at <= deadline
            }) else {
                return .cannotTell
            }
            for index in 0..<(settled - 1) where verdicts[index] != .clear {
                let allowed = context.osMajor >= 26
                    ? stepTowards(groupsRead[settled], groupsRead[index], beforeClick: beforeClick, pressedRoot: pressedRoot, context: context)
                    : highlightLayerStep(groupsRead[index], beforeClick: beforeClick, pressedRoot: pressedRoot, context: context) ||
                        containerHeightStep(groupsRead[index], beforeClick: beforeClick, pressedRoot: pressedRoot, context: context)
                guard allowed else {
                    return .cannotTell
                }
            }
            return verdicts[settled]
        }

        /// 15.8.3: one read right after a body click shows a group without an identifier at the root's highlighted
        /// frame over the root.
        private static func highlightLayerStep(_ step: [CenterGroup], beforeClick: [CenterGroup], pressedRoot: String,
                                               context: CenterPressContext) -> Bool {
            let roots = beforeClick.filter { $0.identifier == pressedRoot && !pressedRoot.isEmpty }
            guard context.press == .body, roots.count == 1, let root = roots.first, step.contains(root),
                  let index = step.firstIndex(where: { $0.identifier.isEmpty && $0.parent == root.parent && $0.frame == highlighted(root.frame) }) else {
                return false
            }
            var rest = step
            rest.remove(at: index)
            return afterClick(beforeClick: beforeClick, afterClick: rest, pressedRoot: pressedRoot, context: context) == .clear
        }

        /// 15.8.3: after the root went, the center's container read once up to 2 points taller or shorter.
        private static func containerHeightStep(_ step: [CenterGroup], beforeClick: [CenterGroup], pressedRoot: String,
                                                context: CenterPressContext) -> Bool {
            guard context.press == .body, !pressedRoot.isEmpty, beforeClick.filter({ $0.identifier == pressedRoot }).count == 1,
                  step.allSatisfy({ $0.identifier.isEmpty }) else {
                return false
            }
            var unnamedBefore = beforeClick.filter { $0.identifier.isEmpty }
            var resized: [CenterGroup] = []
            for group in step {
                if let index = unnamedBefore.firstIndex(of: group) {
                    unnamedBefore.remove(at: index)
                } else {
                    resized.append(group)
                }
            }
            guard resized.count == 1, let group = resized.first, unnamedBefore.count == 1, let old = unnamedBefore.first else {
                return false
            }
            return old.parent == group.parent && old.frame.origin == group.frame.origin && old.frame.width == group.frame.width &&
                old.frame.height != group.frame.height && abs(old.frame.height - group.frame.height) <= containerHeightSlack
        }

        static let containerHeightSlack: CGFloat = 2

        /// 26: whether `step` lies between the reads before the click and `settled` (an animation half way).
        private static func stepTowards(_ settled: [CenterGroup], _ step: [CenterGroup], beforeClick: [CenterGroup],
                                        pressedRoot: String, context: CenterPressContext) -> Bool {
            let rootInStep = !pressedRoot.isEmpty && step.contains { $0.identifier == pressedRoot }
            var closingTaken = false
            for group in step {
                if group.identifier.isEmpty {
                    if beforeClick.contains(group) {
                        continue
                    }
                    guard !rootInStep, !closingTaken, closingRoot(group, beforeClick, pressedRoot, context) else { return false }
                    closingTaken = true
                    continue
                }
                if listIdentifiers.contains(group.identifier) {
                    continue
                }
                let frames = (beforeClick + settled).filter { $0.identifier == group.identifier }.map(\.frame)
                guard let first = frames.first else { return false }
                let box = frames.dropFirst().reduce(first) { $0.union($1) }
                let list = beforeClick.first { listIdentifiers.contains($0.identifier) && $0.identifier == group.parent }?.frame
                guard box.contains(group.frame) || (list?.contains(group.frame) ?? false) else { return false }
            }
            return true
        }

        static func readsAreDone(beforeClick: [CenterGroup], reads: [CenterRead], pressedRoot: String,
                                 context: CenterPressContext, expectingBanner: Bool = false) -> Bool {
            guard let last = reads.last else {
                return false
            }
            let verdict = afterClick(beforeClick: beforeClick, afterClick: last.groups, pressedRoot: pressedRoot, context: context)
            if (verdict == .arrived && !expectingBanner) || (reads.count == 1 && verdict == .clear) {
                return true
            }
            return reads.count >= 2 && sameGroups(reads[reads.count - 2].groups, last.groups)
        }

        static func arrivedIdentifiers(beforeClick: [CenterGroup], reads: [[CenterGroup]]) -> Set<String> {
            let before = Dictionary(grouping: beforeClick.filter { !$0.identifier.isEmpty }, by: \.identifier)
            var arrived: Set<String> = []
            for read in reads {
                for (identifier, groups) in Dictionary(grouping: read.filter { !$0.identifier.isEmpty }, by: \.identifier)
                where groups.count > (before[identifier]?.count ?? 0) {
                    arrived.insert(identifier)
                }
            }
            return arrived
        }

        static func without(_ identifier: String, _ reads: [[CenterGroup]]) -> [[CenterGroup]] {
            reads.map { $0.filter { $0.identifier != identifier } }
        }

        static let settleInterval: TimeInterval = 0.3
        static let settleTimeout: TimeInterval = 3

        private static func sameGroups(_ a: [CenterGroup], _ b: [CenterGroup]) -> Bool {
            guard a.count == b.count else {
                return false
            }
            var rest = b
            for group in a {
                guard let index = rest.firstIndex(of: group) else {
                    return false
                }
                rest.remove(at: index)
            }
            return true
        }
    }
}
