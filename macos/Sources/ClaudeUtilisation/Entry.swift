import AppKit

@main
enum Entry {
    @MainActor
    static func main() {
        let arguments = CommandLine.arguments
        if let i = arguments.firstIndex(of: "--self-test") {
            let dir = i + 1 < arguments.count ? arguments[i + 1] : FileManager.default.currentDirectoryPath
            exit(SelfTest.run(dir: dir))
        }
        let app = NSApplication.shared
        let delegate = AppDelegate()
        app.delegate = delegate
        app.setActivationPolicy(.accessory) // menu bar only, no Dock icon
        app.run()
    }
}
