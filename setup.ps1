param([string]$GameExe, [switch]$Uninstall)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$dll = Join-Path $here 'GrannyPractice.dll'
$bepUrl = 'https://builds.bepinex.dev/projects/bepinex_be/785/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.785%2B6abdba4.zip'

function Stop-Setup([string]$Text) { Write-Host ''; Write-Host $Text -ForegroundColor Red; exit 1 }

try {
    Write-Host ''
    Write-Host '  GRANNY PRACTICE - speedrun practice mod' -ForegroundColor Red
    Write-Host ''

    if (-not $GameExe) {
        Write-Host 'Choose "Granny Legacy.exe" in the window that opens...'
        Add-Type -AssemblyName System.Windows.Forms
        $owner = New-Object System.Windows.Forms.Form -Property @{ TopMost = $true }
        $pick = New-Object System.Windows.Forms.OpenFileDialog
        $pick.Title = 'Choose Granny Legacy.exe'
        $pick.Filter = 'Granny Legacy|*Granny*.exe|All programs|*.exe'
        if ($pick.ShowDialog($owner) -ne 'OK') { Stop-Setup 'Cancelled. Nothing was changed.' }
        $GameExe = $pick.FileName
    }
    if (-not (Test-Path -LiteralPath $GameExe -PathType Leaf)) { Stop-Setup "File not found: $GameExe" }
    $game = Split-Path -Parent (Resolve-Path -LiteralPath $GameExe).ProviderPath
    if (-not (Test-Path -LiteralPath (Join-Path $game 'GameAssembly.dll')) -or -not (Test-Path -LiteralPath (Join-Path $game 'Granny Legacy_Data'))) {
        Stop-Setup "That is not the Granny Legacy game folder:`n$game"
    }
    Write-Host "Game folder: $game"

    $running = Get-Process | Where-Object { $_.Path -and $_.Path.StartsWith($game + '\', [StringComparison]::OrdinalIgnoreCase) }
    if ($running) { Stop-Setup 'Granny Legacy is running. Close the game and run this again.' }

    $plugins = Join-Path $game 'BepInEx\plugins'
    $target = Join-Path $plugins 'GrannyPractice.dll'

    if ($Uninstall) {
        if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target; Write-Host 'Granny Practice was removed. Other mods were not touched.' -ForegroundColor Green }
        else { Write-Host 'Granny Practice is not installed there.' }
        exit 0
    }

    if (-not (Test-Path -LiteralPath $dll)) { Stop-Setup 'GrannyPractice.dll is missing. Keep all files of the mod in one folder.' }

    $hasLoader = (Test-Path -LiteralPath (Join-Path $game 'BepInEx\core\BepInEx.Unity.IL2CPP.dll')) -and (Test-Path -LiteralPath (Join-Path $game 'winhttp.dll'))
    if ($hasLoader) { Write-Host 'BepInEx (mod loader): already installed, keeping it' }
    else {
        Write-Host ''
        Write-Host 'This game has no BepInEx (the mod loader) yet. It can be downloaded from builds.bepinex.dev (33 MB).'
        if ((Read-Host 'Download and install it now? (y/n)') -notmatch '^\s*y') { Stop-Setup 'The mod needs BepInEx. Nothing was changed.' }
        $tmp = Join-Path ([IO.Path]::GetTempPath()) ('bepinex_' + [guid]::NewGuid().ToString('N') + '.zip')
        try {
            [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
            $ProgressPreference = 'SilentlyContinue'
            Write-Host 'Downloading...'
            Invoke-WebRequest -UseBasicParsing -Uri $bepUrl -OutFile $tmp
            Expand-Archive -LiteralPath $tmp -DestinationPath $game -Force
        } finally { if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp } }
        Write-Host 'BepInEx installed. The first start of the game takes a few minutes.' -ForegroundColor Yellow
    }

    if (-not (Test-Path -LiteralPath $plugins)) { [void][IO.Directory]::CreateDirectory($plugins) }
    Copy-Item -LiteralPath $dll -Destination $target -Force
    if ((Get-FileHash -LiteralPath $dll).Hash -ne (Get-FileHash -LiteralPath $target).Hash) { Stop-Setup 'The mod file was not copied correctly. Try again.' }

    Write-Host ''
    Write-Host 'INSTALLED!' -ForegroundColor Green
    Write-Host 'Start the game like you always do and press F6 in the main menu.'
    exit 0
}
catch { Stop-Setup "Something went wrong: $($_.Exception.Message)" }
