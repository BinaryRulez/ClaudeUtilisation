// swift-tools-version:5.9
import PackageDescription

let package = Package(
    name: "ClaudeUtilisation",
    platforms: [.macOS(.v13)],
    targets: [
        // Pure logic shared by the app and the tests: parsing, layout, formatting, translations.
        .target(name: "ClaudeUtilisationCore", path: "Sources/ClaudeUtilisationCore"),
        // The menu bar app (AppKit + WebKit).
        .executableTarget(
            name: "ClaudeUtilisation",
            dependencies: ["ClaudeUtilisationCore"],
            path: "Sources/ClaudeUtilisation"
        ),
        .testTarget(
            name: "ClaudeUtilisationCoreTests",
            dependencies: ["ClaudeUtilisationCore"],
            path: "Tests/ClaudeUtilisationCoreTests"
        ),
    ]
)
