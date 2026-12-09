@echo off
setlocal
set "CASHKIT_INSTALLER=%~f0"
set "CASHKIT_GAME_DIR=%~1"
powershell.exe -NoLogo -NoProfile -Command "$source = [IO.File]::ReadAllText($env:CASHKIT_INSTALLER); $body = $source.Substring($source.LastIndexOf([char]10 + '# CASHKIT POWERSHELL') + 1); & ([scriptblock]::Create($body))"
set "CASHKIT_EXIT=%ERRORLEVEL%"
if not defined CASHKIT_NO_PAUSE pause
exit /b %CASHKIT_EXIT%
# CASHKIT POWERSHELL
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

function Find-Game {
    $libraries = @(
        (Get-ItemPropertyValue 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction SilentlyContinue)
        (Get-ItemPropertyValue 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -Name InstallPath -ErrorAction SilentlyContinue)
    ) | Where-Object { $_ }

    foreach ($steam in @($libraries)) {
        $config = Join-Path $steam 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $config -PathType Leaf) {
            $libraries += [regex]::Matches([IO.File]::ReadAllText($config), '(?m)^\s*"path"\s+"([^"]+)"') |
                ForEach-Object { $_.Groups[1].Value.Replace('\\', '\') }
        }
    }

    foreach ($library in ($libraries | Select-Object -Unique)) {
        $manifest = Join-Path $library 'steamapps\appmanifest_3164500.acf'
        if (!(Test-Path -LiteralPath $manifest -PathType Leaf)) { continue }
        $match = [regex]::Match([IO.File]::ReadAllText($manifest), '(?m)^\s*"installdir"\s+"([^"]+)"')
        if (!$match.Success) { continue }
        $folder = Join-Path $library ('steamapps\common\' + $match.Groups[1].Value)
        if (Test-Path -LiteralPath (Join-Path $folder 'Schedule I.exe') -PathType Leaf) { return $folder }
    }
}

function Download-Verified($url, $destination, $sha256) {
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $destination
    $stream = [IO.File]::OpenRead($destination)
    $hash = [Security.Cryptography.SHA256]::Create()
    try { $actual = [BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-', '') }
    finally { $hash.Dispose(); $stream.Dispose() }
    if ($actual -ne $sha256) {
        throw "Download verification failed for $([IO.Path]::GetFileName($destination))."
    }
}

$temp = $null
$exitCode = 0
try {
    $game = $env:CASHKIT_GAME_DIR
    if (!$game) { $game = Find-Game }
    if (!$game) { $game = (Read-Host 'Enter the folder containing Schedule I.exe').Trim().Trim('"') }
    if (!$game -or !(Test-Path -LiteralPath (Join-Path $game 'Schedule I.exe') -PathType Leaf)) {
        throw 'Schedule I.exe was not found. Locate the game with Steam > Manage > Browse local files.'
    }
    $game = (Resolve-Path -LiteralPath $game).ProviderPath
    if (!(Test-Path -LiteralPath (Join-Path $game 'GameAssembly.dll') -PathType Leaf)) {
        throw 'This mod requires the default IL2CPP branch. In Steam > Properties > Betas, select None.'
    }
    if (Get-Process -Name 'Schedule I' -ErrorAction SilentlyContinue) {
        throw 'Close Schedule I completely, then run this installer again.'
    }
    $runtimeRoot = Join-Path $env:ProgramW6432 'dotnet\shared\Microsoft.WindowsDesktop.App'
    if (!(Get-ChildItem -LiteralPath $runtimeRoot -Directory -ErrorAction SilentlyContinue | Where-Object Name -Like '6.0.*')) {
        throw 'Install the .NET 6 Desktop Runtime (x64) from https://dotnet.microsoft.com/en-us/download/dotnet/6.0 and run this installer again.'
    }

    $loaderEntry = Join-Path $game 'version.dll'
    $loaderCore = Join-Path $game 'MelonLoader\net6\MelonLoader.dll'
    $hasMelonLoader = (Test-Path -LiteralPath $loaderEntry -PathType Leaf) -and
                      (Test-Path -LiteralPath $loaderCore -PathType Leaf)
    if (!$hasMelonLoader -and (Test-Path -LiteralPath $loaderEntry)) {
        throw 'The game already has a version.dll from another loader or a partial install. Repair or remove that loader, then retry.'
    }

    $temp = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ('ScheduleCashKit-' + [guid]::NewGuid()))
    Write-Host "Game folder: $game"
    Write-Host 'Downloading Cash Kit...'
    Download-Verified 'https://github.com/Manixpcshot/schedule-i-cash-kit/releases/download/v0.1.0/ScheduleCashKit.dll' (Join-Path $temp.FullName 'ScheduleCashKit.dll') '63C4ABE06C03D26A4CAAFAA7D18029B53B341CC82C64BDA2BAA68446E961476D'

    if (!$hasMelonLoader) {
        Write-Host 'Downloading MelonLoader 0.7.3 x64...'
        $archive = Join-Path $temp.FullName 'MelonLoader.zip'
        Download-Verified 'https://github.com/LavaGang/MelonLoader/releases/download/v0.7.3/MelonLoader.x64.zip' $archive '5B2B2F3D1CD42B59EC886C5BDC2663EDAE87A0097A4F4A8F58C0965A99DDA416'
        $extract = Join-Path $temp.FullName 'loader'
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [IO.Compression.ZipFile]::ExtractToDirectory($archive, $extract)
        Copy-Item -LiteralPath (Join-Path $extract 'MelonLoader') -Destination $game -Recurse -Force
    }

    $mods = Join-Path $game 'Mods'
    New-Item -ItemType Directory -Path $mods -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $temp.FullName 'ScheduleCashKit.dll') -Destination $mods -Force
    if (!$hasMelonLoader) {
        Copy-Item -LiteralPath (Join-Path $extract 'version.dll') -Destination $loaderEntry
    }
    Write-Host 'Cash Kit installed. Start Schedule I from Steam. The first launch may take a minute. Load your solo world and press F5 (Fn+F5 on some keyboards).' -ForegroundColor Green
}
catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    $exitCode = 1
}
finally {
    if ($temp) {
        $tempPath = (Resolve-Path -LiteralPath $temp.FullName).ProviderPath
        $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
        if ($tempPath.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -and $temp.Name -like 'ScheduleCashKit-*') {
            Remove-Item -LiteralPath $tempPath -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}
exit $exitCode
