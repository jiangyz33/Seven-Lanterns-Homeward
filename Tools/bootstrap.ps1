# Run from Windows PowerShell (execution policy applies to this process only):
# powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tools\bootstrap.ps1 -Action Restore
# Downloads use official upstream URLs and stay out of source control.
[CmdletBinding()]
param(
    [ValidateSet('Check', 'Restore', 'DownloadEditor', 'InstallEditor', 'Generate')]
    [string]$Action = 'Check',
    [string]$UnityEditor = '',
    [string]$ExecuteMethod = 'DawnReview.Rebuild',
    [ValidateRange(60, 7200)][int]$TimeoutSeconds = 1800
)
$ErrorActionPreference = 'Stop'
$ProjectPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$Staging = Join-Path $ProjectPath '.bootstrap'
$ExpectedEditor = '2022.3.22f1'
$ExpectedRevision = '887be4894c44'
$ExpectedSdk = '3.10.7'
$VrcGetVersion = '1.9.3'
$VrcGetHash = '99cb2e23ab9903ca0d31f9bb6951b50fa855555f33d80679c5a656d6b52ec7ee'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

function New-DownloadFolder([string]$Label) {
    $path = Join-Path $Staging ('downloads/' + $Label + '-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $path -Force | Out-Null
    return $path
}

function Assert-Hash([string]$Path, [string]$Expected) {
    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $Expected.ToLowerInvariant()) {
        throw "SHA-256 mismatch for $Path. Expected $Expected, received $actual. File was not executed."
    }
}

function Get-VrcGet {
    $candidates = @(Get-ChildItem -LiteralPath (Join-Path $Staging 'downloads') -Filter '*vrc-get.exe' -Recurse -File -ErrorAction SilentlyContinue)
    foreach ($candidate in $candidates) {
        if ((Get-FileHash -LiteralPath $candidate.FullName -Algorithm SHA256).Hash.ToLowerInvariant() -eq $VrcGetHash) {
            return $candidate.FullName
        }
    }
    $folder = New-DownloadFolder "vrc-get-$VrcGetVersion"
    $path = Join-Path $folder 'x86_64-pc-windows-msvc-vrc-get.exe'
    $url = "https://github.com/vrc-get/vrc-get/releases/download/v$VrcGetVersion/x86_64-pc-windows-msvc-vrc-get.exe"
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $path
    Assert-Hash $path $VrcGetHash
    return $path
}

function Find-Editor {
    $candidates = @()
    if ($UnityEditor) { $candidates += $UnityEditor }
    $candidates += @(
        "D:/Unity $ExpectedEditor/Editor/Unity.exe",
        "D:/Unity/$ExpectedEditor/Editor/Unity.exe",
        "D:/unity2022.3/$ExpectedEditor/Editor/Unity.exe",
        "C:/Program Files/Unity/Hub/Editor/$ExpectedEditor/Editor/Unity.exe"
    )
    $hubInfo = Join-Path $env:APPDATA 'UnityHub/editors-v2.json'
    if (Test-Path -LiteralPath $hubInfo) {
        try {
            $hubEditors = Get-Content -Raw -LiteralPath $hubInfo | ConvertFrom-Json
            foreach ($entry in $hubEditors) {
                if ($entry.version -eq $ExpectedEditor -and $entry.location) { $candidates += $entry.location }
            }
        } catch { Write-Warning "Cannot read Hub editor inventory: $($_.Exception.Message)" }
    }
    foreach ($candidate in $candidates | Select-Object -Unique) {
        if (Test-Path -LiteralPath $candidate -PathType Leaf) {
            $version = (Get-Item -LiteralPath $candidate).VersionInfo.ProductVersion
            if ($version -match ('^' + [Regex]::Escape($ExpectedEditor) + '(?:_|\s|$)')) {
                return [IO.Path]::GetFullPath($candidate)
            }
            if ($UnityEditor -eq $candidate) {
                throw "Editor '$version' is unsupported. VRChat requires $ExpectedEditor. ProjectVersion.txt was not changed."
            }
        }
    }
    return $null
}

function Assert-Project {
    $versionFile = Join-Path $ProjectPath 'ProjectSettings/ProjectVersion.txt'
    if (!(Test-Path -LiteralPath $versionFile)) { throw 'ProjectSettings/ProjectVersion.txt is missing.' }
    $versionText = Get-Content -Raw -LiteralPath $versionFile
    if ($versionText -notmatch ('m_EditorVersion: ' + [Regex]::Escape($ExpectedEditor) + '\s')) {
        throw "Project requires an unexpected Editor. Expected $ExpectedEditor; refusing to migrate it."
    }
}

function Download-Editor {
    $expectedName = "UnitySetup64-$ExpectedEditor.exe"
    # Unity's release API advertises a rounded KiB size. These are the exact
    # original official bytes, also authenticated with Unity's valid signature.
    $expectedBytes = 2812393352
    $expectedHash = 'e42d3637666483009c16fee551ca083ba17f4f1b36055c4ca62c552f124dfb01'
    $existing = @(Get-ChildItem -LiteralPath (Join-Path $Staging 'downloads') -Filter $expectedName -Recurse -File -ErrorAction SilentlyContinue)
    foreach ($candidate in $existing) {
        if ($candidate.Length -eq $expectedBytes) {
            Assert-Hash $candidate.FullName $expectedHash
            $signature = Get-AuthenticodeSignature -LiteralPath $candidate.FullName
            if ($signature.Status -eq 'Valid' -and $signature.SignerCertificate.Subject -match 'Unity') { return $candidate.FullName }
        }
    }
    $folder = New-DownloadFolder "unity-$ExpectedEditor"
    $path = Join-Path $folder $expectedName
    $partial = $path + '.part'
    $url = "https://download.unity3d.com/download_unity/$ExpectedRevision/Windows64EditorInstaller/$expectedName"
    Write-Host "Downloading official $ExpectedEditor installer (2.81 GB). No license terms will be accepted."
    $curl = Get-Command curl.exe -ErrorAction SilentlyContinue
    if ($curl) {
        & $curl.Source --fail --location --retry 3 --output $partial $url
        if ($LASTEXITCODE -ne 0) { throw "Editor download failed: curl exit $LASTEXITCODE. Partial file: $partial" }
    } else {
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $partial
    }
    if ((Get-Item -LiteralPath $partial).Length -ne $expectedBytes) { throw 'Unexpected installer length; refusing to execute.' }
    Assert-Hash $partial $expectedHash
    Move-Item -LiteralPath $partial -Destination $path
    $signature = Get-AuthenticodeSignature -LiteralPath $path
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'Unity') {
        throw "Installer signature is not a valid Unity signature: $($signature.Status). File was not executed."
    }
    return $path
}

function Restore-OfficialSdk {
    # Fallback for locked-down VCC caches; exactly the original VPM artifacts.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $packages = @(
        @{ Name = 'com.vrchat.base'; Hash = 'da629dd08857007ad8f1dcb26938a17a9d673a74b6a3f664f384f3e17f352171'; Dependencies = @{} },
        @{ Name = 'com.vrchat.worlds'; Hash = 'be95c256bd98693cd64e3d5735dbe528f82cdd7f25308e07199350c788417aff'; Dependencies = @{ 'com.vrchat.base' = $ExpectedSdk } }
    )
    $locked = [ordered]@{}
    foreach ($package in $packages) {
        $name = $package.Name
        $target = Join-Path $ProjectPath "Packages/$name"
        $manifestPath = Join-Path $target 'package.json'
        $url = "https://github.com/vrchat/packages/releases/download/$ExpectedSdk/$name-$ExpectedSdk.zip"
        $present = $false
        if (Test-Path -LiteralPath $manifestPath) {
            $manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
            if ($manifest.name -ne $name -or $manifest.version -ne $ExpectedSdk) {
                throw "Existing package $name has an unexpected name or version. Refusing to overwrite it."
            }
            $present = $true
        }
        if (!$present) {
            if (Test-Path -LiteralPath $target) { throw "Package directory is nonempty or incomplete: $target" }
            $folder = New-DownloadFolder "$name-$ExpectedSdk"
            $archive = Join-Path $folder "$name.zip"
            Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $archive
            Assert-Hash $archive $package.Hash
            $extracted = Join-Path $Staging ('extracted/' + $name + '-' + [Guid]::NewGuid().ToString('N'))
            New-Item -ItemType Directory -Path $extracted -Force | Out-Null
            $prefix = [IO.Path]::GetFullPath($extracted) + [IO.Path]::DirectorySeparatorChar
            $zip = [IO.Compression.ZipFile]::OpenRead($archive)
            try {
                foreach ($entry in $zip.Entries) {
                    $destination = [IO.Path]::GetFullPath((Join-Path $extracted $entry.FullName))
                    if (!$destination.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase) -or
                        (($entry.ExternalAttributes -shr 16) -band 0xF000) -eq 0xA000) {
                        throw "Unsafe ZIP entry: $($entry.FullName)"
                    }
                }
            } finally { $zip.Dispose() }
            [IO.Compression.ZipFile]::ExtractToDirectory($archive, $extracted)
            $manifest = Get-Content -Raw -LiteralPath (Join-Path $extracted 'package.json') | ConvertFrom-Json
            if ($manifest.name -ne $name -or $manifest.version -ne $ExpectedSdk) { throw "Invalid package identity: $name" }
            Move-Item -LiteralPath $extracted -Destination $target
        }
        $locked[$name] = [ordered]@{ version = $ExpectedSdk; dependencies = $package.Dependencies; url = $url }
    }
    $vpm = [ordered]@{
        dependencies = [ordered]@{
            'com.vrchat.worlds' = @{ version = $ExpectedSdk }
            'com.vrchat.base' = @{ version = $ExpectedSdk }
        }
        locked = $locked
    }
    [IO.File]::WriteAllText((Join-Path $ProjectPath 'Packages/vpm-manifest.json'),
        ($vpm | ConvertTo-Json -Depth 8) + [Environment]::NewLine, (New-Object Text.UTF8Encoding($false)))
}

New-Item -ItemType Directory -Path (Join-Path $Staging 'downloads') -Force | Out-Null
Assert-Project
switch ($Action) {
    'Restore' {
        Push-Location $ProjectPath
        try {
            try {
                $manager = Get-VrcGet
                & $manager install com.vrchat.worlds $ExpectedSdk --project $ProjectPath --yes
                if ($LASTEXITCODE -ne 0) { throw "vrc-get returned $LASTEXITCODE" }
            } catch {
                Write-Warning "VPM restore unavailable ($($_.Exception.Message)); restoring hash-verified official packages directly."
                Restore-OfficialSdk
            }
            foreach ($package in @('com.vrchat.base', 'com.vrchat.worlds')) {
                $manifestPath = Join-Path $ProjectPath "Packages/$package/package.json"
                if (!(Test-Path -LiteralPath $manifestPath)) { throw "Package was not restored: $package" }
                $manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
                if ($manifest.version -ne $ExpectedSdk) { throw "Wrong $package version: $($manifest.version)" }
            }
            $udonSharp = Join-Path $ProjectPath 'Packages/com.vrchat.worlds/Integrations/UdonSharp'
            if (!(Test-Path -LiteralPath $udonSharp)) { throw 'SDK is missing its bundled UdonSharp integration.' }
            Write-Host "Restored official Base + Worlds $ExpectedSdk, including UdonSharp."
            Write-Host 'Unity Package Manager resolves the pinned Unity dependencies on first supported Editor import.'
        } finally { Pop-Location }
    }
    'DownloadEditor' {
        Write-Host (Download-Editor)
    }
    'InstallEditor' {
        $installer = Download-Editor
        Write-Host "Opening the official installer. Review its terms yourself and choose D:/Unity/$ExpectedEditor as the installation folder."
        Write-Host 'No silent-install flag, terms acceptance, account sign-in, or license activation is performed by this script.'
        Start-Process -FilePath $installer -WorkingDirectory $ProjectPath | Out-Null
    }
    'Generate' {
        $editor = Find-Editor
        if (!$editor) { throw "Unity $ExpectedEditor is not installed. Run -Action InstallEditor, complete its wizard, then retry." }
        if ([string]::IsNullOrWhiteSpace($ExecuteMethod)) { throw '-ExecuteMethod must name the scene generator static method.' }
        $live = @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -like "*$ProjectPath*" })
        if ($live.Count -gt 0) { throw 'This project is already open. Use its Editor menu to generate the world, or close the Editor first.' }
        $log = Join-Path $Staging 'unity-generation.log'
        $arguments = '-batchmode -quit -projectPath "' + $ProjectPath + '" -executeMethod ' + $ExecuteMethod + ' -logFile "' + $log + '"'
        $process = Start-Process -FilePath $editor -ArgumentList $arguments -WorkingDirectory $ProjectPath -PassThru
        if (!$process.WaitForExit($TimeoutSeconds * 1000)) {
            Stop-Process -Id $process.Id -ErrorAction SilentlyContinue
            throw "Unity generation timed out. Inspect $log."
        }
        $process.Refresh()
        if ($process.ExitCode -ne 0) { throw "Unity exited $($process.ExitCode). Inspect $log."
        }
        Write-Host "Unity generation returned exit 0. Inspect $log and the generated scene; this does not prove an in-client multiplayer playtest."
    }
    'Check' {
        $editor = Find-Editor
        $packageStatus = foreach ($name in @('com.vrchat.base', 'com.vrchat.worlds')) {
            $p = Join-Path $ProjectPath "Packages/$name/package.json"
            $v = if (Test-Path -LiteralPath $p) { (Get-Content -Raw -LiteralPath $p | ConvertFrom-Json).version } else { 'missing' }
            [PSCustomObject]@{ Package = $name; Version = $v; Expected = $ExpectedSdk; Correct = ($v -eq $ExpectedSdk) }
        }
        [PSCustomObject]@{
            Project = $ProjectPath
            RequiredEditor = $ExpectedEditor
            Editor = $editor
            EditorFound = [bool]$editor
            Packages = @($packageStatus)
            LegacyLicenseFileExists = (Test-Path -LiteralPath (Join-Path $env:ProgramData 'Unity/Unity_lic.ulf'))
            LicenseEntitlementVerified = $false
        } | ConvertTo-Json -Depth 5
        if (!$editor) { Write-Warning "Install Unity $ExpectedEditor using the interactive installer. Unity 6 Pipeline is incompatible with this Unity 2022 VRChat project." }
    }
}
