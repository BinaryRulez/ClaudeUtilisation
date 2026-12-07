import Foundation
import Security

/// Preferences (UserDefaults) and the claude.ai session key (macOS Keychain).
final class Settings {
    private let defaults = UserDefaults.standard
    private static let keychainService = AppInfo.bundleId
    private static let keychainAccount = "sessionKey"

    /// "auto", "en" or "fr".
    var language: String {
        get { defaults.string(forKey: "language") ?? "auto" }
        set { defaults.set(newValue, forKey: "language") }
    }

    var rememberedWeeklyReset: Date? {
        get { defaults.object(forKey: "weeklyReset") as? Date }
        set {
            // Rounded to the minute so tiny API jitter does not rewrite the preferences every refresh.
            let rounded = newValue.map { Date(timeIntervalSince1970: ($0.timeIntervalSince1970 / 60).rounded(.down) * 60) }
            if rounded != rememberedWeeklyReset { defaults.set(rounded, forKey: "weeklyReset") }
        }
    }

    var lastUpdateCheck: Date? {
        get { defaults.object(forKey: "lastUpdateCheck") as? Date }
        set { defaults.set(newValue, forKey: "lastUpdateCheck") }
    }

    var hasSessionKey: Bool { !(sessionKey ?? "").isEmpty }

    var sessionKey: String? {
        get {
            let q: [String: Any] = [
                kSecClass as String: kSecClassGenericPassword,
                kSecAttrService as String: Settings.keychainService,
                kSecAttrAccount as String: Settings.keychainAccount,
                kSecReturnData as String: true,
                kSecMatchLimit as String: kSecMatchLimitOne,
            ]
            var out: AnyObject?
            guard SecItemCopyMatching(q as CFDictionary, &out) == errSecSuccess, let data = out as? Data else { return nil }
            return String(data: data, encoding: .utf8)
        }
        set {
            let base: [String: Any] = [
                kSecClass as String: kSecClassGenericPassword,
                kSecAttrService as String: Settings.keychainService,
                kSecAttrAccount as String: Settings.keychainAccount,
            ]
            SecItemDelete(base as CFDictionary)
            guard let v = newValue?.trimmingCharacters(in: .whitespacesAndNewlines), !v.isEmpty else { return }
            var add = base
            add[kSecValueData as String] = Data(v.utf8)
            add[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly
            let status = SecItemAdd(add as CFDictionary, nil)
            if status != errSecSuccess { Log.error("Keychain write failed (\(status))") }
        }
    }

    /// Removes every preference and the stored key (uninstall).
    func eraseAll() {
        sessionKey = nil
        defaults.removePersistentDomain(forName: AppInfo.bundleId)
    }
}
