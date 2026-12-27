import Foundation

/// All user-visible strings of the macOS app. Placeholders are {0}, {1}… like the Windows version.
public struct Strings {
    public let code: String
    public let locale: Locale

    // Popup
    public let popupTitle, sessionTitle, sessionElapsedTitle, weekTitle, weekElapsedTitle, weekModelPrefix: String
    public let modelOpus, modelSonnet, modelOAuthApps: String
    public let noResetScheduled, resetsFormat, elapsedOfSessionFormat, elapsedOfWeekFormat: String
    public let today, tomorrow, dateFormat, daysUnit: String
    public let extraEnabled, extraDisabled, extraOfMonthlyCapFormat: String
    public let noData, dataFromFormat, errorPrefix, footerFormat, sourceClaudeAi, sourceClaudeCode, updateAvailableFormat: String

    // Menu
    public let menuRefresh, menuOpenUsagePage, menuSignIn, menuPasteKey, menuLanguage, menuLanguageSystem: String
    public let menuCheckUpdates, menuInstallUpdateFormat, menuAbout, menuQuit, menuUninstall: String

    // Messages
    public let errNotSignedIn, errCloudflare, errTimeout, errNoOrganization, errUnauthorized, errNoAuth: String
    public let signInWindowTitle, signInBanner: String
    public let keyDialogTitle, keyDialogText, keyDialogSave, keyDialogCancel: String
    public let installedNotice, upToDateFormat, updateCheckFailed, updateDownloading, updateFailed: String
    public let updateFoundFormat, updateClickToInstall, updateWithdrawnFormat: String
    public let uninstallConfirm, uninstallConfirmButton, cancel: String

    // Claude desktop app
    public let menuClaudeDesktopCheck, menuClaudeDesktopUpdateFormat: String
    public let popupClaudeDesktopFormat, popupClaudeDesktopUpdateFormat: String
    public let claudeDesktopNotInstalled, claudeDesktopUpToDateFormat, claudeDesktopUpdateAvailableFormat: String
    public let claudeDesktopConfirmFormat, claudeDesktopConfirmButton, claudeDesktopDownloadingFormat: String
    public let claudeDesktopUpdatedFormat, claudeDesktopUpdateFailed, claudeDesktopCheckFailed: String

    /// Replaces {0}, {1}… with the arguments.
    public func format(_ pattern: String, _ args: CustomStringConvertible...) -> String {
        var s = pattern
        for (i, a) in args.enumerated() { s = s.replacingOccurrences(of: "{\(i)}", with: a.description) }
        return s
    }

    public static let en = Strings(
        code: "en",
        locale: Locale(identifier: "en_US"),
        popupTitle: "Claude usage",
        sessionTitle: "Current session (5-hour window)",
        sessionElapsedTitle: "Session progress",
        weekTitle: "This week · all models",
        weekElapsedTitle: "Week progress",
        weekModelPrefix: "This week · ",
        modelOpus: "Opus",
        modelSonnet: "Sonnet",
        modelOAuthApps: "connected apps",
        noResetScheduled: "No reset scheduled (window not started)",
        resetsFormat: "Resets {0} (in {1})",
        elapsedOfSessionFormat: "{0} elapsed of 5 h",
        elapsedOfWeekFormat: "{0} elapsed of 7 d · new week {1}",
        today: "today at {0}",
        tomorrow: "tomorrow at {0}",
        dateFormat: "EEEE, MMMM d 'at' HH:mm:ss",
        daysUnit: "d",
        extraEnabled: "Extra usage: enabled",
        extraDisabled: "Extra usage: disabled",
        extraOfMonthlyCapFormat: " · {0} % of monthly cap",
        noData: "No data yet.",
        dataFromFormat: "Data from {0} ({1} s ago) · source: {2}",
        errorPrefix: "Error: ",
        footerFormat: "ClaudeUtilisation {0} · click: menu",
        sourceClaudeAi: "claude.ai",
        sourceClaudeCode: "Claude Code credentials",
        updateAvailableFormat: "Update available: v{0} (menu › Install update)",
        menuRefresh: "Refresh now",
        menuOpenUsagePage: "Open the claude.ai usage page",
        menuSignIn: "Sign in to claude.ai…",
        menuPasteKey: "Paste a session key…",
        menuLanguage: "Language",
        menuLanguageSystem: "System default",
        menuCheckUpdates: "Check for updates",
        menuInstallUpdateFormat: "Install update {0}",
        menuAbout: "ClaudeUtilisation {0} on GitHub",
        menuQuit: "Quit",
        menuUninstall: "Uninstall ClaudeUtilisation…",
        errNotSignedIn: "Not signed in to claude.ai: menu › Sign in to claude.ai…",
        errCloudflare: "claude.ai verification required: menu › Sign in to claude.ai…",
        errTimeout: "claude.ai did not answer in time.",
        errNoOrganization: "No organization found for this account.",
        errUnauthorized: "Access denied (HTTP {0}).",
        errNoAuth: "No credentials: menu › Sign in to claude.ai…",
        signInWindowTitle: "ClaudeUtilisation {0}: sign in to claude.ai",
        signInBanner: "Sign in to claude.ai in this window, then close it. If Google sign-in is refused, use the e-mail sign-in.",
        keyDialogTitle: "claude.ai session key",
        keyDialogText: "Alternative to \"Sign in to claude.ai…\": paste your account's session key (cookie \"sessionKey\", starts with sk-ant-sid). In Safari or Chrome: open claude.ai, Developer tools › Storage/Application › Cookies › claude.ai.\n\nThe key is stored in your macOS Keychain. It grants access to your account: never share it. Leave empty to delete it.",
        keyDialogSave: "Save",
        keyDialogCancel: "Cancel",
        installedNotice: "ClaudeUtilisation {0} is running in the menu bar. Hover the icon for details.",
        upToDateFormat: "ClaudeUtilisation {0} is up to date.",
        updateCheckFailed: "Could not check for updates: {0}",
        updateDownloading: "Downloading the update…",
        updateFailed: "Update failed: {0}",
        updateFoundFormat: "ClaudeUtilisation {0} is available",
        updateClickToInstall: "Click here to install it. For later: ClaudeUtilisation menu.",
        updateWithdrawnFormat: "Update {0} no longer exists.",
        uninstallConfirm: "Uninstall ClaudeUtilisation? The app, its settings, its sign-in and its login item are removed.",
        uninstallConfirmButton: "Uninstall",
        cancel: "Cancel",
        menuClaudeDesktopCheck: "Check for Claude app updates",
        menuClaudeDesktopUpdateFormat: "Update the Claude app: {0} › {1}",
        popupClaudeDesktopFormat: "Claude app {0}: up to date",
        popupClaudeDesktopUpdateFormat: "Claude app {0}: update {1} available (menu › Update the Claude app)",
        claudeDesktopNotInstalled: "The Claude desktop app is not installed on this Mac.",
        claudeDesktopUpToDateFormat: "The Claude app {0} is up to date.",
        claudeDesktopUpdateAvailableFormat: "Claude app update available: {0} › {1}. Click here to install it.",
        claudeDesktopConfirmFormat: "Update the Claude app from {0} to {1}?\n\nClaude will be closed during the update (any reply in progress is interrupted) and reopened afterwards. macOS may ask for your password.",
        claudeDesktopConfirmButton: "Update",
        claudeDesktopDownloadingFormat: "Downloading and installing the Claude app {0}…",
        claudeDesktopUpdatedFormat: "The Claude app was updated to {0}.",
        claudeDesktopUpdateFailed: "Claude app update failed: {0}",
        claudeDesktopCheckFailed: "Could not check for Claude app updates: {0}"
    )

    public static let fr = Strings(
        code: "fr",
        locale: Locale(identifier: "fr_FR"),
        popupTitle: "Utilisation de Claude",
        sessionTitle: "Session actuelle (fenêtre de 5 h)",
        sessionElapsedTitle: "Avancement de la session",
        weekTitle: "Cette semaine · tous les modèles",
        weekElapsedTitle: "Avancement de la semaine",
        weekModelPrefix: "Cette semaine · ",
        modelOpus: "Opus",
        modelSonnet: "Sonnet",
        modelOAuthApps: "applications connectées",
        noResetScheduled: "Pas de réinitialisation prévue (fenêtre non démarrée)",
        resetsFormat: "Réinitialisation {0} (dans {1})",
        elapsedOfSessionFormat: "{0} écoulés sur 5 h",
        elapsedOfWeekFormat: "{0} écoulés sur 7 j · nouvelle semaine {1}",
        today: "aujourd'hui à {0}",
        tomorrow: "demain à {0}",
        dateFormat: "EEEE d MMMM 'à' HH:mm:ss",
        daysUnit: "j",
        extraEnabled: "Usage supplémentaire : activé",
        extraDisabled: "Usage supplémentaire : désactivé",
        extraOfMonthlyCapFormat: " · {0} % du plafond mensuel",
        noData: "Aucune donnée pour le moment.",
        dataFromFormat: "Données du {0} (il y a {1} s) · source : {2}",
        errorPrefix: "Erreur : ",
        footerFormat: "ClaudeUtilisation {0} · clic : menu",
        sourceClaudeAi: "claude.ai",
        sourceClaudeCode: "identifiants Claude Code",
        updateAvailableFormat: "Mise à jour disponible : v{0} (menu › Installer la mise à jour)",
        menuRefresh: "Actualiser maintenant",
        menuOpenUsagePage: "Ouvrir la page d'utilisation de claude.ai",
        menuSignIn: "Se connecter à claude.ai…",
        menuPasteKey: "Coller une clé de session…",
        menuLanguage: "Langue",
        menuLanguageSystem: "Langue du système",
        menuCheckUpdates: "Rechercher une mise à jour",
        menuInstallUpdateFormat: "Installer la mise à jour {0}",
        menuAbout: "ClaudeUtilisation {0} sur GitHub",
        menuQuit: "Quitter",
        menuUninstall: "Désinstaller ClaudeUtilisation…",
        errNotSignedIn: "Non connecté à claude.ai : menu › Se connecter à claude.ai…",
        errCloudflare: "Vérification claude.ai requise : menu › Se connecter à claude.ai…",
        errTimeout: "claude.ai n'a pas répondu à temps.",
        errNoOrganization: "Aucune organisation trouvée pour ce compte.",
        errUnauthorized: "Accès refusé (HTTP {0}).",
        errNoAuth: "Aucune authentification : menu › Se connecter à claude.ai…",
        signInWindowTitle: "ClaudeUtilisation {0} : connexion à claude.ai",
        signInBanner: "Connecte-toi à claude.ai dans cette fenêtre, puis ferme-la. Si la connexion Google est refusée, utilise la connexion par e-mail.",
        keyDialogTitle: "Clé de session claude.ai",
        keyDialogText: "Alternative à « Se connecter à claude.ai… » : colle la clé de session de ton compte (cookie « sessionKey », elle commence par sk-ant-sid). Dans Safari ou Chrome : ouvre claude.ai, outils de développement › Stockage/Application › Cookies › claude.ai.\n\nLa clé est rangée dans ton trousseau macOS. Elle donne accès à ton compte : ne la partage pas. Laisse vide pour l'effacer.",
        keyDialogSave: "Enregistrer",
        keyDialogCancel: "Annuler",
        installedNotice: "ClaudeUtilisation {0} est dans la barre des menus. Survole l'icône pour le détail.",
        upToDateFormat: "ClaudeUtilisation {0} est à jour.",
        updateCheckFailed: "Impossible de vérifier les mises à jour : {0}",
        updateDownloading: "Téléchargement de la mise à jour…",
        updateFailed: "Échec de la mise à jour : {0}",
        updateFoundFormat: "ClaudeUtilisation {0} est disponible",
        updateClickToInstall: "Cliquez ici pour l'installer. Pour plus tard : menu de ClaudeUtilisation.",
        updateWithdrawnFormat: "La mise à jour {0} n'existe plus.",
        uninstallConfirm: "Désinstaller ClaudeUtilisation ? L'appli, ses réglages, sa connexion et son ouverture automatique sont supprimés.",
        uninstallConfirmButton: "Désinstaller",
        cancel: "Annuler",
        menuClaudeDesktopCheck: "Rechercher une mise à jour de l'appli Claude",
        menuClaudeDesktopUpdateFormat: "Mettre à jour l'appli Claude : {0} › {1}",
        popupClaudeDesktopFormat: "Appli Claude {0} : à jour",
        popupClaudeDesktopUpdateFormat: "Appli Claude {0} : mise à jour {1} disponible (menu › Mettre à jour l'appli Claude)",
        claudeDesktopNotInstalled: "L'application de bureau Claude n'est pas installée sur ce Mac.",
        claudeDesktopUpToDateFormat: "L'appli Claude {0} est à jour.",
        claudeDesktopUpdateAvailableFormat: "Mise à jour de l'appli Claude disponible : {0} › {1}. Cliquez ici pour l'installer.",
        claudeDesktopConfirmFormat: "Mettre à jour l'appli Claude de la version {0} vers la {1} ?\n\nClaude sera fermé pendant la mise à jour (une réponse en cours sera interrompue), puis rouvert. macOS peut demander ton mot de passe.",
        claudeDesktopConfirmButton: "Mettre à jour",
        claudeDesktopDownloadingFormat: "Téléchargement et installation de l'appli Claude {0}…",
        claudeDesktopUpdatedFormat: "L'appli Claude a été mise à jour en {0}.",
        claudeDesktopUpdateFailed: "Échec de la mise à jour de l'appli Claude : {0}",
        claudeDesktopCheckFailed: "Impossible de vérifier les mises à jour de l'appli Claude : {0}"
    )

    /// Setting values: "auto" (system), "en", "fr".
    public static func resolve(_ setting: String?, preferredLanguages: [String] = Locale.preferredLanguages) -> Strings {
        switch (setting ?? "auto").lowercased() {
        case "en": return .en
        case "fr": return .fr
        default:
            return (preferredLanguages.first ?? "en").lowercased().hasPrefix("fr") ? .fr : .en
        }
    }
}
