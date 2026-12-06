# Installs or updates ClaudeUtilisation for the current user (no administrator rights needed).
#
#   irm https://github.com/BinaryRulez/ClaudeUtilisation/releases/latest/download/install.ps1 | iex
#
# Downloads the latest ClaudeUtilisation.exe from GitHub Releases and runs it with --install:
# it closes any running copy, installs to %LOCALAPPDATA%\Programs\ClaudeUtilisation, registers it in
# "Installed apps", enables start with Windows and launches it.

& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    $url = 'https://github.com/BinaryRulez/ClaudeUtilisation/releases/latest/download/ClaudeUtilisation.exe'
    $setup = Join-Path ([IO.Path]::GetTempPath()) ("ClaudeUtilisation-setup-{0}.exe" -f [Guid]::NewGuid().ToString('N'))

    Write-Host 'Downloading ClaudeUtilisation...' -ForegroundColor Cyan
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $setup

    try {
        $version = (Get-Item $setup).VersionInfo.FileVersion
        Write-Host "Installing ClaudeUtilisation $version..." -ForegroundColor Cyan
        # Not Start-Process -Wait: it would also wait for the tray app the installer launches.
        $process = [Diagnostics.Process]::Start($setup, '--install --quiet')
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) {
            throw "Installation failed (exit code $($process.ExitCode)). See %LOCALAPPDATA%\ClaudeUtilisation\error.log."
        }
    }
    finally {
        Remove-Item $setup -Force -ErrorAction SilentlyContinue
    }

    Write-Host 'ClaudeUtilisation is installed and running: look for its icon in the notification area.' -ForegroundColor Green
    Write-Host 'Uninstall it from Settings > Apps > Installed apps.'
}
