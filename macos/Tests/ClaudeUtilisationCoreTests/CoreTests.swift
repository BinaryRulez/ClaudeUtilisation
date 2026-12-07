import XCTest
@testable import ClaudeUtilisationCore

final class CoreTests: XCTestCase {
    func testIconColumnsMatchTheWindowsLayout() {
        // Same table as the Windows tests: width → time, session, week, week time.
        let expected: [(Int, Int, Int, Int, Int)] = [(16, 3, 4, 4, 3), (20, 4, 5, 5, 4), (24, 5, 6, 6, 5), (32, 6, 9, 9, 6), (36, 7, 10, 10, 7)]
        for (w, t, s, wk, wt) in expected {
            let l = IconLayout(width: w)
            XCTAssertEqual(l.sessionTimeWidth, t, "width \(w)")
            XCTAssertEqual(l.sessionGaugeWidth, s, "width \(w)")
            XCTAssertEqual(l.b3 - l.b2, 2)
            XCTAssertEqual(l.weekGaugeWidth, wk, "width \(w)")
            XCTAssertEqual(l.weekTimeWidth, wt, "width \(w)")
        }
        XCTAssertEqual(IconLayout.fill(16, 0.01, atLeastOneIfPositive: true), 1)
        XCTAssertEqual(IconLayout.fill(16, 0, atLeastOneIfPositive: true), 0)
    }

    func testParsesUsage() throws {
        let json = """
        { "five_hour": { "utilization": 27.0, "resets_at": "2026-12-07T20:00:00.123456+00:00" },
          "seven_day": { "utilization": 120, "resets_at": "2026-12-10T08:00:00+00:00" },
          "seven_day_sonnet": { "utilization": 3, "resets_at": null },
          "seven_day_opus": { "utilization": 9, "resets_at": null },
          "seven_day_cowork": null,
          "extra_usage": { "is_enabled": true, "utilization": 12.5, "used_credits": 250, "monthly_limit": 2000 } }
        """
        let s = try UsageSnapshot.from(data: Data(json.utf8))
        XCTAssertEqual(s.session?.percent, 27)
        XCTAssertEqual(s.week?.percent, 100)
        XCTAssertEqual(s.weekByModel.map { $0.key }, ["seven_day_opus", "seven_day_sonnet"])
        XCTAssertEqual(s.session?.resetsAt, ISO8601DateFormatter().date(from: "2026-12-07T20:00:00Z"))
        XCTAssertEqual(s.extra?.enabled, true)
    }

    func testLocalResetsAndProgress() {
        let now = Date(timeIntervalSince1970: 1_000_000)
        let s = UsageSnapshot()
        s.session = UsageLimit(key: "five_hour", utilization: 50, resetsAt: now.addingTimeInterval(3600))
        XCTAssertEqual(s.sessionProgress(now)!, 0.8, accuracy: 1e-9)
        XCTAssertEqual(s.nextReset(now), now.addingTimeInterval(3600))
        XCTAssertFalse(s.applyLocalResets(now))
        XCTAssertTrue(s.applyLocalResets(now.addingTimeInterval(3600)))
        XCTAssertEqual(s.session?.percent, 0)
        XCTAssertNil(s.session?.resetsAt)
    }

    func testWeekClockRollsForward() {
        let now = Date(timeIntervalSince1970: 10_000_000)
        let old = now.addingTimeInterval(-UsageSnapshot.weekLength * 2 - 60)
        let next = WeekClock.nextWeeklyReset(fromApi: nil, remembered: old, now: now)!
        XCTAssertTrue(next > now && next.timeIntervalSince(now) <= UsageSnapshot.weekLength)
    }

    func testSpansAreSecondPrecise() {
        XCTAssertEqual(Formatting.span(7, .en), "7 s")
        XCTAssertEqual(Formatting.span(12 * 60 + 5, .en), "12 min 05 s")
        XCTAssertEqual(Formatting.span(3 * 3600 + 40 * 60 + 12, .fr), "3 h 40 min 12 s")
        XCTAssertEqual(Formatting.span(4 * 86400 + 9 * 3600 + 12 * 60 + 5, .fr), "4 j 09 h 12 min 05 s")
    }

    func testLanguageSelection() {
        XCTAssertEqual(Strings.resolve("auto", preferredLanguages: ["fr-FR"]).code, "fr")
        XCTAssertEqual(Strings.resolve(nil, preferredLanguages: ["de-DE"]).code, "en")
        XCTAssertEqual(Strings.resolve("en", preferredLanguages: ["fr-FR"]).code, "en")
    }

    func testVersions() {
        XCTAssertEqual(AppVersion("v1.2.3")?.description, "1.2.3")
        XCTAssertEqual(AppVersion("1.4")?.description, "1.4.0")
        XCTAssertEqual(AppVersion("2.0.1-beta")?.description, "2.0.1")
        XCTAssertEqual(AppVersion("18.35363.2.0"), AppVersion("18.35363.2"))
        XCTAssertNil(AppVersion("latest"))
        XCTAssertTrue(AppVersion("1.10.0")! > AppVersion("1.9.9")!)
    }

    func testFindsTheMacAsset() {
        let json: [String: Any] = ["tag_name": "v9.9.9", "html_url": "https://example/r",
                                   "assets": [["name": "ClaudeUtilisation.exe", "browser_download_url": "https://example/a"],
                                              ["name": "ClaudeUtilisation-macOS.zip", "browser_download_url": "https://example/b"]]]
        let r = ReleaseInfo.parse(json)!
        XCTAssertEqual(r.version, AppVersion(9, 9, 9))
        XCTAssertEqual(r.macZipUrl, "https://example/b")
    }

    func testParsesClaudeDownloadLinks() {
        XCTAssertEqual(ClaudeDesktopRelease.parse("https://downloads.claude.ai/releases/darwin/universal/18.35363.2/Claude-46c8.pkg")?.version,
                       AppVersion(18, 35363, 2))
        XCTAssertNil(ClaudeDesktopRelease.parse("https://evil.example/releases/darwin/universal/18.1.2/Claude.pkg"))
        XCTAssertNil(ClaudeDesktopRelease.parse("http://downloads.claude.ai/releases/darwin/universal/18.1.2/Claude.pkg"))
        XCTAssertNil(ClaudeDesktopRelease.parse(nil))
    }

    func testPopupShowsEveryLimit() {
        let now = Date()
        let u = UsageSnapshot()
        u.session = UsageLimit(key: "five_hour", utilization: 10, resetsAt: now.addingTimeInterval(600))
        u.week = UsageLimit(key: "seven_day", utilization: 20, resetsAt: now.addingTimeInterval(86400))
        u.source = "claude.ai"
        var st = PopupState(appVersion: "1.2.0")
        st.usage = u
        st.weeklyReset = u.week?.resetsAt
        st.lastSuccess = now
        st.claudeDesktopVersion = "1.0.0"
        st.claudeDesktopUpdate = "1.1.0"
        let rows = PopupContent.build(st, now: now, .fr)
        XCTAssertEqual(rows.filter { $0.kind == .usageBar }.count, 2)
        XCTAssertEqual(rows.filter { $0.kind == .timeBar }.count, 2)
        XCTAssertTrue(rows.contains { $0.title.contains("Appli Claude 1.0.0") })
        XCTAssertTrue(rows.last!.title.contains("1.2.0"))
    }
}
