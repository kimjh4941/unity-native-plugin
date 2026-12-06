// The host app the UI test bundle needs. The tests never launch it: the helper drives the Unity player,
// which the test script launches with `open -n`.
import AppKit

@main
final class NtkMacUiTestHostApp: NSObject, NSApplicationDelegate {
    static func main() {
        let app = NSApplication.shared
        let delegate = NtkMacUiTestHostApp()
        app.delegate = delegate
        app.run()
    }
}
