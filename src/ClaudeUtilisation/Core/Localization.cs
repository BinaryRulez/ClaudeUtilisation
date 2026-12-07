using System;
using System.Globalization;

namespace ClaudeUtilisation.Core
{
    internal enum Language { English, French }

    /// <summary>All user-visible strings. One instance per language; compile-time checked.</summary>
    internal sealed class Strings
    {
        public Language Language;
        public CultureInfo Culture;

        // Popup
        public string PopupTitle;
        public string SessionTitle;
        public string SessionElapsedTitle;
        public string WeekTitle;
        public string WeekElapsedTitle;
        public string WeekModelPrefix;
        public string ModelOpus, ModelSonnet, ModelOAuthApps;
        public string NoResetScheduled;
        public string ResetsFormat;           // {0} = when, {1} = span
        public string ElapsedOfSessionFormat; // {0} = span
        public string ElapsedOfWeekFormat;    // {0} = span, {1} = when
        public string Today, Tomorrow;        // "today at {0}"
        public string DateFormat;             // full date + time
        public string DaysUnit;               // "d" / "j"
        public string ExtraEnabled, ExtraDisabled, ExtraOfMonthlyCapFormat;
        public string NoData;
        public string DataFromFormat;         // {0} time, {1} seconds ago, {2} source
        public string ErrorPrefix;
        public string FooterFormat;           // {0} version
        public string SourceClaudeAi, SourceClaudeCode;
        public string UpdateAvailableFormat;  // {0} version

        // Menu
        public string MenuRefresh, MenuOpenUsagePage, MenuSignIn, MenuPasteKey, MenuLanguage, MenuLanguageSystem,
            MenuCheckUpdates, MenuInstallUpdateFormat, MenuQuit, MenuAbout;

        // Messages
        public string ErrNotSignedIn, ErrCloudflare, ErrTimeout, ErrNoOrganization, ErrWebView2Missing, ErrWebView2Start,
            ErrUnauthorized, ErrNoAuth;
        public string SignInWindowTitle, SignInBanner;
        public string KeyDialogTitle, KeyDialogText, KeyDialogClaudeCode, KeyDialogSave, KeyDialogCancel, KeyDialogOpen;
        public string InstalledBalloonFormat, UpdatedBalloonFormat;
        public string UpToDateFormat, UpdateCheckFailed, UpdateDownloading, UpdateFailed;
        public string UninstallConfirm, UninstallDone, InstallFailedFormat;

        // Claude desktop app
        public string MenuClaudeDesktopCheck, MenuClaudeDesktopUpdateFormat; // {0} installed, {1} latest
        public string PopupClaudeDesktopFormat, PopupClaudeDesktopUpdateFormat;
        public string ClaudeDesktopNotInstalled, ClaudeDesktopUpToDateFormat, ClaudeDesktopUpdateAvailableFormat,
            ClaudeDesktopConfirmFormat, ClaudeDesktopDownloadingFormat, ClaudeDesktopUpdatedFormat, ClaudeDesktopUpdateFailed,
            ClaudeDesktopCheckFailed, ClaudeDesktopElevationCancelled, ClaudeDesktopBusy;

        public static readonly Strings En = new Strings
        {
            Language = Language.English,
            Culture = CultureInfo.GetCultureInfo("en-US"),
            PopupTitle = "Claude usage",
            SessionTitle = "Current session (5-hour window)",
            SessionElapsedTitle = "Session progress",
            WeekTitle = "This week · all models",
            WeekElapsedTitle = "Week progress",
            WeekModelPrefix = "This week · ",
            ModelOpus = "Opus",
            ModelSonnet = "Sonnet",
            ModelOAuthApps = "connected apps",
            NoResetScheduled = "No reset scheduled (window not started)",
            ResetsFormat = "Resets {0} (in {1})",
            ElapsedOfSessionFormat = "{0} elapsed of 5 h",
            ElapsedOfWeekFormat = "{0} elapsed of 7 d · new week {1}",
            Today = "today at {0}",
            Tomorrow = "tomorrow at {0}",
            DateFormat = "dddd, MMMM d 'at' HH:mm:ss",
            DaysUnit = "d",
            ExtraEnabled = "Extra usage: enabled",
            ExtraDisabled = "Extra usage: disabled",
            ExtraOfMonthlyCapFormat = " · {0:0} % of monthly cap",
            NoData = "No data yet.",
            DataFromFormat = "Data from {0} ({1} s ago) · source: {2}",
            ErrorPrefix = "Error: ",
            FooterFormat = "ClaudeUtilisation {0} · left click: refresh · right click: menu",
            SourceClaudeAi = "claude.ai",
            SourceClaudeCode = "Claude Code credentials",
            UpdateAvailableFormat = "Update available: v{0} (right click › Install update)",
            MenuRefresh = "Refresh now",
            MenuOpenUsagePage = "Open the claude.ai usage page",
            MenuSignIn = "Sign in to claude.ai…",
            MenuPasteKey = "Paste a session key…",
            MenuLanguage = "Language",
            MenuLanguageSystem = "System default",
            MenuCheckUpdates = "Check for updates",
            MenuInstallUpdateFormat = "Install update v{0}",
            MenuQuit = "Quit",
            MenuAbout = "ClaudeUtilisation {0} on GitHub",
            ErrNotSignedIn = "Not signed in to claude.ai: right click › Sign in to claude.ai…",
            ErrCloudflare = "claude.ai verification required: right click › Sign in to claude.ai…",
            ErrTimeout = "claude.ai did not answer in time.",
            ErrNoOrganization = "No organization found for this account.",
            ErrWebView2Missing = "The Microsoft Edge WebView2 runtime is not installed (https://go.microsoft.com/fwlink/p/?LinkId=2124703).",
            ErrWebView2Start = "Could not start WebView2: {0}",
            ErrUnauthorized = "Access denied (HTTP {0}).",
            ErrNoAuth = "No credentials: right click › Sign in to claude.ai…",
            SignInWindowTitle = "ClaudeUtilisation {0}: sign in to claude.ai",
            SignInBanner = "Sign in to claude.ai in this window, then close it. If Google sign-in is refused, use the e-mail sign-in.",
            KeyDialogTitle = "ClaudeUtilisation {0}: claude.ai session key",
            KeyDialogText =
                "Alternative to \"Sign in to claude.ai…\": paste your account's session key (cookie \"sessionKey\").\r\n\r\n" +
                "1. Open https://claude.ai in your browser and sign in.\r\n" +
                "2. Press F12 › \"Application\" tab (Chrome/Edge) or \"Storage\" (Firefox).\r\n" +
                "3. Cookies › https://claude.ai › copy the value of \"sessionKey\" (starts with sk-ant-sid).\r\n" +
                "4. Paste it below.\r\n\r\n" +
                "The key is encrypted with your Windows account (DPAPI) and stays on this PC. It grants access to your account: never share it. Leave empty to delete it.",
            KeyDialogClaudeCode = "Claude Code is signed in on this PC: without a key, its credentials are used.",
            KeyDialogSave = "Save",
            KeyDialogCancel = "Cancel",
            KeyDialogOpen = "Open claude.ai",
            InstalledBalloonFormat = "ClaudeUtilisation {0} is installed. Hover the icon for details.",
            UpdatedBalloonFormat = "ClaudeUtilisation was updated to {0}.",
            UpToDateFormat = "ClaudeUtilisation {0} is up to date.",
            UpdateCheckFailed = "Could not check for updates: {0}",
            UpdateDownloading = "Downloading the update…",
            UpdateFailed = "Update failed: {0}",
            UninstallConfirm = "Uninstall ClaudeUtilisation and delete its settings?",
            UninstallDone = "ClaudeUtilisation has been uninstalled.",
            InstallFailedFormat = "Installation failed: {0}",
            MenuClaudeDesktopCheck = "Check for Claude app updates",
            MenuClaudeDesktopUpdateFormat = "Update the Claude app: {0} › {1}",
            PopupClaudeDesktopFormat = "Claude app {0}: up to date",
            PopupClaudeDesktopUpdateFormat = "Claude app {0}: update {1} available (right click › Update the Claude app)",
            ClaudeDesktopNotInstalled = "The Claude desktop app is not installed on this PC.",
            ClaudeDesktopUpToDateFormat = "The Claude app {0} is up to date.",
            ClaudeDesktopUpdateAvailableFormat = "Claude app update available: {0} › {1}",
            ClaudeDesktopConfirmFormat = "Update the Claude app from {0} to {1}?\r\n\r\nClaude will be closed during the update (any reply in progress is interrupted) and reopened afterwards. Windows may ask for administrator approval.",
            ClaudeDesktopDownloadingFormat = "Downloading and installing the Claude app {0}…",
            ClaudeDesktopUpdatedFormat = "The Claude app was updated to {0}.",
            ClaudeDesktopUpdateFailed = "Claude app update failed: {0}",
            ClaudeDesktopCheckFailed = "Could not check for Claude app updates: {0}",
            ClaudeDesktopElevationCancelled = "administrator approval was declined.",
            ClaudeDesktopBusy = "A Claude app update is already in progress.",
        };

        public static readonly Strings Fr = new Strings
        {
            Language = Language.French,
            Culture = CultureInfo.GetCultureInfo("fr-FR"),
            PopupTitle = "Utilisation de Claude",
            SessionTitle = "Session actuelle (fenêtre de 5 h)",
            SessionElapsedTitle = "Avancement de la session",
            WeekTitle = "Cette semaine · tous les modèles",
            WeekElapsedTitle = "Avancement de la semaine",
            WeekModelPrefix = "Cette semaine · ",
            ModelOpus = "Opus",
            ModelSonnet = "Sonnet",
            ModelOAuthApps = "applications connectées",
            NoResetScheduled = "Pas de réinitialisation prévue (fenêtre non démarrée)",
            ResetsFormat = "Réinitialisation {0} (dans {1})",
            ElapsedOfSessionFormat = "{0} écoulés sur 5 h",
            ElapsedOfWeekFormat = "{0} écoulés sur 7 j · nouvelle semaine {1}",
            Today = "aujourd'hui à {0}",
            Tomorrow = "demain à {0}",
            DateFormat = "dddd d MMMM 'à' HH:mm:ss",
            DaysUnit = "j",
            ExtraEnabled = "Usage supplémentaire : activé",
            ExtraDisabled = "Usage supplémentaire : désactivé",
            ExtraOfMonthlyCapFormat = " · {0:0} % du plafond mensuel",
            NoData = "Aucune donnée pour le moment.",
            DataFromFormat = "Données du {0} (il y a {1} s) · source : {2}",
            ErrorPrefix = "Erreur : ",
            FooterFormat = "ClaudeUtilisation {0} · clic gauche : actualiser · clic droit : menu",
            SourceClaudeAi = "claude.ai",
            SourceClaudeCode = "identifiants Claude Code",
            UpdateAvailableFormat = "Mise à jour disponible : v{0} (clic droit › Installer la mise à jour)",
            MenuRefresh = "Actualiser maintenant",
            MenuOpenUsagePage = "Ouvrir la page d'utilisation de claude.ai",
            MenuSignIn = "Se connecter à claude.ai…",
            MenuPasteKey = "Coller une clé de session…",
            MenuLanguage = "Langue",
            MenuLanguageSystem = "Langue du système",
            MenuCheckUpdates = "Rechercher une mise à jour",
            MenuInstallUpdateFormat = "Installer la mise à jour v{0}",
            MenuQuit = "Quitter",
            MenuAbout = "ClaudeUtilisation {0} sur GitHub",
            ErrNotSignedIn = "Non connecté à claude.ai : clic droit › Se connecter à claude.ai…",
            ErrCloudflare = "Vérification claude.ai requise : clic droit › Se connecter à claude.ai…",
            ErrTimeout = "claude.ai n'a pas répondu à temps.",
            ErrNoOrganization = "Aucune organisation trouvée pour ce compte.",
            ErrWebView2Missing = "Le runtime Microsoft Edge WebView2 n'est pas installé (https://go.microsoft.com/fwlink/p/?LinkId=2124703).",
            ErrWebView2Start = "Impossible de démarrer WebView2 : {0}",
            ErrUnauthorized = "Accès refusé (HTTP {0}).",
            ErrNoAuth = "Aucune authentification : clic droit › Se connecter à claude.ai…",
            SignInWindowTitle = "ClaudeUtilisation {0} : connexion à claude.ai",
            SignInBanner = "Connecte-toi à claude.ai dans cette fenêtre, puis ferme-la. Si la connexion Google est refusée, utilise la connexion par e-mail.",
            KeyDialogTitle = "ClaudeUtilisation {0} : clé de session claude.ai",
            KeyDialogText =
                "Alternative à « Se connecter à claude.ai… » : colle la clé de session de ton compte (cookie « sessionKey »).\r\n\r\n" +
                "1. Ouvre https://claude.ai dans ton navigateur et connecte-toi.\r\n" +
                "2. Appuie sur F12 › onglet « Application » (Chrome/Edge) ou « Stockage » (Firefox).\r\n" +
                "3. Cookies › https://claude.ai › copie la valeur de « sessionKey » (elle commence par sk-ant-sid).\r\n" +
                "4. Colle-la ci-dessous.\r\n\r\n" +
                "La clé est chiffrée avec ton compte Windows (DPAPI) et reste sur ce PC. Elle donne accès à ton compte : ne la partage pas. Laisse vide pour l'effacer.",
            KeyDialogClaudeCode = "Claude Code est connecté sur ce PC : sans clé, ses identifiants seront utilisés.",
            KeyDialogSave = "Enregistrer",
            KeyDialogCancel = "Annuler",
            KeyDialogOpen = "Ouvrir claude.ai",
            InstalledBalloonFormat = "ClaudeUtilisation {0} est installé. Survole l'icône pour le détail.",
            UpdatedBalloonFormat = "ClaudeUtilisation a été mis à jour en {0}.",
            UpToDateFormat = "ClaudeUtilisation {0} est à jour.",
            UpdateCheckFailed = "Impossible de vérifier les mises à jour : {0}",
            UpdateDownloading = "Téléchargement de la mise à jour…",
            UpdateFailed = "Échec de la mise à jour : {0}",
            UninstallConfirm = "Désinstaller ClaudeUtilisation et supprimer ses réglages ?",
            UninstallDone = "ClaudeUtilisation a été désinstallé.",
            InstallFailedFormat = "Échec de l'installation : {0}",
            MenuClaudeDesktopCheck = "Rechercher une mise à jour de l'appli Claude",
            MenuClaudeDesktopUpdateFormat = "Mettre à jour l'appli Claude : {0} › {1}",
            PopupClaudeDesktopFormat = "Appli Claude {0} : à jour",
            PopupClaudeDesktopUpdateFormat = "Appli Claude {0} : mise à jour {1} disponible (clic droit › Mettre à jour l'appli Claude)",
            ClaudeDesktopNotInstalled = "L'application de bureau Claude n'est pas installée sur ce PC.",
            ClaudeDesktopUpToDateFormat = "L'appli Claude {0} est à jour.",
            ClaudeDesktopUpdateAvailableFormat = "Mise à jour de l'appli Claude disponible : {0} › {1}",
            ClaudeDesktopConfirmFormat = "Mettre à jour l'appli Claude de la version {0} vers la {1} ?\r\n\r\nClaude sera fermé pendant la mise à jour (une réponse en cours sera interrompue), puis rouvert. Windows peut demander une autorisation administrateur.",
            ClaudeDesktopDownloadingFormat = "Téléchargement et installation de l'appli Claude {0}…",
            ClaudeDesktopUpdatedFormat = "L'appli Claude a été mise à jour en {0}.",
            ClaudeDesktopUpdateFailed = "Échec de la mise à jour de l'appli Claude : {0}",
            ClaudeDesktopCheckFailed = "Impossible de vérifier les mises à jour de l'appli Claude : {0}",
            ClaudeDesktopElevationCancelled = "l'autorisation administrateur a été refusée.",
            ClaudeDesktopBusy = "Une mise à jour de l'appli Claude est déjà en cours.",
        };
    }

    /// <summary>Holds the active language. Setting values: "auto" (system), "en", "fr".</summary>
    internal static class L
    {
        public static Strings T { get; private set; } = Strings.En;

        public static void Apply(string setting)
        {
            T = Resolve(setting, CultureInfo.CurrentUICulture);
        }

        public static Strings Resolve(string setting, CultureInfo systemCulture)
        {
            switch ((setting ?? "auto").ToLowerInvariant())
            {
                case "en": return Strings.En;
                case "fr": return Strings.Fr;
                default:
                    return string.Equals(systemCulture?.TwoLetterISOLanguageName, "fr", StringComparison.OrdinalIgnoreCase)
                        ? Strings.Fr : Strings.En;
            }
        }
    }
}
