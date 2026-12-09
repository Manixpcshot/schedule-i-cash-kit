@echo off
setlocal
set "CASHKIT_INSTALLER=%~f0"
set "CASHKIT_GAME_DIR=%~1"
powershell.exe -NoLogo -NoProfile -Sta -Command "$source = [IO.File]::ReadAllText($env:CASHKIT_INSTALLER); $body = $source.Substring($source.LastIndexOf([char]10 + '# CASHKIT POWERSHELL') + 1); & ([scriptblock]::Create($body))"
set "CASHKIT_EXIT=%ERRORLEVEL%"
if not "%~1"=="" if not defined CASHKIT_NO_PAUSE pause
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
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $destination -TimeoutSec 60
    $stream = [IO.File]::OpenRead($destination)
    $hash = [Security.Cryptography.SHA256]::Create()
    try { $actual = [BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-', '') }
    finally { $hash.Dispose(); $stream.Dispose() }
    if ($actual -ne $sha256) {
        throw "Download verification failed for $([IO.Path]::GetFileName($destination))."
    }
}

function Resolve-GameFolder([string]$folder) {
    $folder = $folder.Trim().Trim('"')
    if (!$folder -or !(Test-Path -LiteralPath $folder -PathType Container)) {
        throw 'Choose the folder that contains Schedule I.exe.'
    }
    $folder = (Resolve-Path -LiteralPath $folder).ProviderPath
    if (!(Test-Path -LiteralPath (Join-Path $folder 'Schedule I.exe') -PathType Leaf)) {
        throw 'Schedule I.exe was not found in this folder.'
    }
    if (!(Test-Path -LiteralPath (Join-Path $folder 'GameAssembly.dll') -PathType Leaf) -or
        !(Test-Path -LiteralPath (Join-Path $folder 'Schedule I_Data\il2cpp_data\Metadata\global-metadata.dat') -PathType Leaf)) {
        throw 'This mod requires an installed Windows IL2CPP copy of Schedule I. In Steam > Properties > Betas, select None.'
    }
    return $folder
}

function Install-CashKit([string]$folder, [scriptblock]$status) {
    & $status 8 'Checking the game and prerequisites...'
    $game = Resolve-GameFolder $folder
    if (Get-Process -Name 'Schedule I' -ErrorAction SilentlyContinue) {
        throw 'Close Schedule I completely, then try again.'
    }
    $runtimeRoot = Join-Path $env:ProgramW6432 'dotnet\shared\Microsoft.WindowsDesktop.App'
    if (!(Get-ChildItem -LiteralPath $runtimeRoot -Directory -ErrorAction SilentlyContinue | Where-Object Name -Like '6.0.*')) {
        throw 'Install the .NET 6 Desktop Runtime (x64) from https://dotnet.microsoft.com/en-us/download/dotnet/6.0 and try again.'
    }

    $loaderEntry = Join-Path $game 'version.dll'
    $loaderCore = Join-Path $game 'MelonLoader\net6\MelonLoader.dll'
    $hasMelonLoader = (Test-Path -LiteralPath $loaderEntry -PathType Leaf) -and
                      (Test-Path -LiteralPath $loaderCore -PathType Leaf)
    if (!$hasMelonLoader -and (Test-Path -LiteralPath $loaderEntry)) {
        throw 'A different loader or a partial install already uses version.dll. Repair or remove that loader, then retry.'
    }

    $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    $temp = New-Item -ItemType Directory -Path (Join-Path $tempRoot ('ScheduleCashKit-' + [guid]::NewGuid()))
    try {
        $plugin = Join-Path $temp.FullName 'ScheduleCashKit.dll'
        & $status 23 'Downloading and verifying Cash Kit...'
        Download-Verified 'https://github.com/Manixpcshot/schedule-i-cash-kit/releases/download/v0.3.1/ScheduleCashKit.dll' $plugin '20E73B7F2FB1EE5FB701DCA6CFC1025400141257962D315152AFFE4FC3EB5AA5'

        if (!$hasMelonLoader) {
            & $status 48 'Downloading and verifying MelonLoader...'
            $archive = Join-Path $temp.FullName 'MelonLoader.zip'
            Download-Verified 'https://github.com/LavaGang/MelonLoader/releases/download/v0.7.3/MelonLoader.x64.zip' $archive '5B2B2F3D1CD42B59EC886C5BDC2663EDAE87A0097A4F4A8F58C0965A99DDA416'
            $extract = Join-Path $temp.FullName 'loader'
            Add-Type -AssemblyName System.IO.Compression.FileSystem
            [IO.Compression.ZipFile]::ExtractToDirectory($archive, $extract)
        }
        else {
            & $status 58 'Using the existing MelonLoader installation.'
        }

        if (Get-Process -Name 'Schedule I' -ErrorAction SilentlyContinue) {
            throw 'Schedule I started while setup was downloading. Close the game and retry.'
        }

        & $status 76 'Installing the mod...'
        if (!$hasMelonLoader) {
            Copy-Item -LiteralPath (Join-Path $extract 'MelonLoader') -Destination $game -Recurse -Force
        }
        $mods = Join-Path $game 'Mods'
        New-Item -ItemType Directory -Path $mods -Force | Out-Null
        $target = Join-Path $mods 'ScheduleCashKit.dll'
        $staged = Join-Path $mods ('.ScheduleCashKit-' + [guid]::NewGuid() + '.tmp')
        try {
            Copy-Item -LiteralPath $plugin -Destination $staged
            if (Test-Path -LiteralPath $target -PathType Leaf) {
                $backup = $staged + '.bak'
                [IO.File]::Replace($staged, $target, $backup)
                Remove-Item -LiteralPath $backup -Force -ErrorAction SilentlyContinue
            }
            else {
                [IO.File]::Move($staged, $target)
            }
        }
        finally {
            if (Test-Path -LiteralPath $staged -PathType Leaf) {
                Remove-Item -LiteralPath $staged -Force -ErrorAction SilentlyContinue
            }
        }
        if (!$hasMelonLoader) {
            Copy-Item -LiteralPath (Join-Path $extract 'version.dll') -Destination $loaderEntry
        }

        & $status 100 'Installed. Launch Schedule I, load a solo world, and press F5 or F8.'
    }
    finally {
        $tempPath = [IO.Path]::GetFullPath($temp.FullName)
        if ($tempPath.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -and $temp.Name -like 'ScheduleCashKit-*') {
            Remove-Item -LiteralPath $tempPath -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

function Show-Setup {
    Add-Type -AssemblyName System.Windows.Forms,System.Drawing
    [System.Windows.Forms.Application]::EnableVisualStyles()

    $ink = [Drawing.ColorTranslator]::FromHtml('#171B22')
    $panel = [Drawing.ColorTranslator]::FromHtml('#28313E')
    $muted = [Drawing.ColorTranslator]::FromHtml('#CCD3DF')
    $white = [Drawing.ColorTranslator]::FromHtml('#F7F1E8')
    $copper = [Drawing.ColorTranslator]::FromHtml('#FBB579')
    $form = New-Object Windows.Forms.Form
    $form.Text = 'Schedule I Cash Kit Setup'
    $form.ClientSize = [Drawing.Size]::new(688, 374)
    $form.StartPosition = 'CenterScreen'
    $form.FormBorderStyle = 'FixedDialog'
    $form.AutoScaleMode = 'Dpi'
    $form.MaximizeBox = $false
    $form.BackColor = $ink
    $form.ForeColor = $white
    $form.Font = [Drawing.Font]::new('Segoe UI', 10)
    $form.Tag = $false

    function Label([string]$text, [int]$y, [int]$height) {
        $control = New-Object Windows.Forms.Label
        $control.Text = $text
        $control.SetBounds(28, $y, 632, $height)
        $form.Controls.Add($control)
        return $control
    }

    function Button([string]$text, [int]$x, [int]$y, [int]$width, [switch]$Primary) {
        $control = New-Object Windows.Forms.Button
        $control.Text = $text
        $control.SetBounds($x, $y, $width, 38)
        $control.FlatStyle = 'Flat'
        $control.BackColor = $panel
        $control.ForeColor = $white
        $control.FlatAppearance.BorderColor = $muted
        if ($Primary) {
            $control.BackColor = $copper
            $control.ForeColor = $ink
            $control.FlatAppearance.BorderSize = 0
        }
        $form.Controls.Add($control)
        return $control
    }

    $title = Label 'Cash Kit Setup' 21 45
    $title.ForeColor = $copper
    $title.Font = [Drawing.Font]::new('Segoe UI', 24, [Drawing.FontStyle]::Bold)
    $intro = Label 'Install or update the Cash Kit mod for Schedule I on Windows.' 77 25
    $intro.ForeColor = $muted
    $null = Label 'Game folder' 120 26

    $pathBox = New-Object Windows.Forms.TextBox
    $pathBox.SetBounds(28, 149, 522, 30)
    $pathBox.BackColor = $panel
    $pathBox.ForeColor = $white
    $form.Controls.Add($pathBox)
    $pathBox.Text = [string](Find-Game)
    $browse = Button 'Browse...' 562 144 98
    $detect = Button 'Detect Steam' 28 190 135
    $progress = New-Object Windows.Forms.ProgressBar
    $progress.SetBounds(28, 248, 632, 10)
    $progress.AccessibleName = 'Installation progress'
    $form.Controls.Add($progress)
    $feedback = Label 'Choose the folder that contains Schedule I.exe, then select Install mod.' 270 42
    $feedback.ForeColor = $muted

    $close = Button 'Close' 28 321 100
    $openFolder = Button 'Open folder' 384 321 118
    $openFolder.Enabled = $false
    $install = Button 'Install mod' 514 321 146 -Primary
    $form.AcceptButton = $install
    $form.CancelButton = $close

    $close.Add_Click({ $form.Close() })
    $form.Add_FormClosing({ param($sender, $eventArgs) if ($form.Tag) { $eventArgs.Cancel = $true } })
    $pathBox.Add_TextChanged({
        $install.Enabled = !$form.Tag -and ![string]::IsNullOrWhiteSpace($pathBox.Text)
        $openFolder.Enabled = $false
        $progress.Value = 0
    })
    $install.Enabled = ![string]::IsNullOrWhiteSpace($pathBox.Text)
    $openFolder.Add_Click({ Start-Process -FilePath 'explorer.exe' -ArgumentList ('"' + $pathBox.Text + '"') })
    $browse.Add_Click({
        $picker = New-Object Windows.Forms.FolderBrowserDialog
        $picker.Description = 'Select the folder containing Schedule I.exe'
        $picker.ShowNewFolderButton = $false
        if ($pathBox.Text -and (Test-Path -LiteralPath $pathBox.Text -PathType Container)) { $picker.SelectedPath = $pathBox.Text }
        try {
            if ($picker.ShowDialog($form) -eq 'OK') { $pathBox.Text = $picker.SelectedPath }
        }
        finally { $picker.Dispose() }
    })
    $detect.Add_Click({
        $detected = Find-Game
        if ($detected) {
            $pathBox.Text = $detected
            $feedback.ForeColor = $muted
            $feedback.Text = 'Steam installation found. Confirm the folder, then select Install mod.'
        }
        else {
            $feedback.ForeColor = $muted
            $feedback.Text = 'Steam installation was not found. Use Browse to choose the folder manually.'
        }
    })
    $install.Add_Click({
        $form.Tag = $true
        foreach ($control in @($pathBox, $browse, $detect, $install, $close, $openFolder)) { $control.Enabled = $false }
        $feedback.ForeColor = $muted
        try {
            Install-CashKit $pathBox.Text {
                param($step, $detail)
                $progress.Value = $step
                $feedback.Text = $detail
                $form.Refresh()
            }
            $feedback.ForeColor = $copper
            $openFolder.Enabled = $true
        }
        catch {
            $feedback.ForeColor = [Drawing.ColorTranslator]::FromHtml('#FFAA9B')
            $feedback.Text = $_.Exception.Message
        }
        finally {
            $form.Tag = $false
            foreach ($control in @($pathBox, $browse, $detect, $install, $close)) { $control.Enabled = $true }
        }
    })
    try { $null = $form.ShowDialog() }
    finally { $form.Dispose() }
}

try {
    if ($env:CASHKIT_GAME_DIR) {
        Install-CashKit $env:CASHKIT_GAME_DIR { param($step, $detail) Write-Host "[$step%] $detail" }
    }
    else {
        Show-Setup
    }
    exit 0
}
catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
