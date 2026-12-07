import AppKit
import ClaudeUtilisationCore

/// "--self-test DIR": run by CI on the built app. Renders sample icons and checks the Claude desktop
/// "latest" endpoint. Writes self-test.txt and PNGs into DIR. Exit code 0 = OK.
enum SelfTest {
    static func run(dir: String) -> Int32 {
        let out = URL(fileURLWithPath: dir, isDirectory: true)
        try? FileManager.default.createDirectory(at: out, withIntermediateDirectories: true)
        var report = "ClaudeUtilisation \(AppInfo.versionString) macOS self-test\n"
        var failures = 0

        let samples: [(String, IconState)] = [
            ("sample", IconState(hasData: true, sessionPercent: 55, sessionTime: 0.6, weekPercent: 80, weekTime: 0.5)),
            ("low", IconState(hasData: true, sessionPercent: 5, sessionTime: 0.27, weekPercent: 10, weekTime: 0.9)),
            ("nodata", IconState()),
        ]
        for (name, state) in samples {
            for px in [18, 36] {
                if let png = IconRenderer.png(state, pixels: px), (try? png.write(to: out.appendingPathComponent("icon-\(name)-\(px).png"))) != nil {
                    continue
                }
                failures += 1
                report += "FAIL icon \(name) \(px) px\n"
            }
        }
        if failures == 0 { report += "OK   icons rendered\n" }

        // Informational: network and installed apps vary on CI runners.
        let installed = ClaudeDesktop.detect()
        report += "INFO Claude desktop installed: \(installed.map { "\($0.version) at \($0.url.path)" } ?? "none")\n"
        let sem = DispatchSemaphore(value: 0)
        var line = ""
        Task.detached {
            do {
                let r = try await ClaudeDesktop.latest()
                line = "INFO Claude desktop latest: \(r.version) \(r.url)\n"
            } catch {
                line = "WARN Claude desktop check: \(error.localizedDescription)\n"
            }
            sem.signal()
        }
        if sem.wait(timeout: .now() + 30) == .timedOut { line = "WARN Claude desktop check: timeout\n" }
        report += line

        report += failures == 0 ? "PASSED\n" : "FAILED (\(failures))\n"
        try? report.write(to: out.appendingPathComponent("self-test.txt"), atomically: true, encoding: .utf8)
        print(report, terminator: "")
        return failures == 0 ? 0 : 1
    }
}
