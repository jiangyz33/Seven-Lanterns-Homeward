[CmdletBinding()]
param(
    [string]$Editor = 'D:\Unity 2022.3.22f1\Editor\Unity.exe',
    [switch]$Rebuild,
    [switch]$Export,
    [ValidateSet('Skip','Precise','Imperfect','Both')]
    [string]$Bosses = 'Skip'
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if (!(Test-Path -LiteralPath $Editor -PathType Leaf)) {throw 'Provide Unity 2022.3.22f1 using -Editor.'}
if (Test-Path -LiteralPath (Join-Path $project 'Temp\UnityLockfile')) {
    throw 'Close this project in Unity before running the batch tests.'
}
$logs = New-Item -Path (Join-Path $project 'Logs') -ItemType Directory -Force
function Invoke-HomewardUnity {
    param([string]$Method, [string]$Proof, [switch]$Quit)
    $log = Join-Path $logs.FullName ($Method+'.log')
    $parameters = @('-batchmode','-force-d3d11','-projectPath',('"{0}"' -f $project),
        '-logFile',('"{0}"' -f $log),'-executeMethod',$Method)
    if ($Quit) { $parameters += '-quit' }
    Write-Host "$Method  $log"
    $process = Start-Process -FilePath $Editor -WorkingDirectory $project -ArgumentList $parameters -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    $success = Select-String -Path $log -Pattern $Proof -Quiet
    $fault = Select-String -Path $log -Pattern 'Exception occurred during Udon execution|error CS\d+|Shader error in|Udon runtime exception' -Quiet
    if ($process.ExitCode -ne 0 -or !$success -or $fault) {throw "Failed. See $log"}
    Select-String -Path $log -Pattern '^DAWN (BUILT|verified|PATH|ISLES|COVES|SECRET PASS|DUEL (WIN|WIPE|COMPLETE)|CLIENTSIM|counters|EXPORT)|^\[(Blade|Arm|Foe|Crown)Proof\]' | ForEach-Object {Write-Host $_.Line}
}
if ($Rebuild) {Invoke-HomewardUnity 'DawnReview.Rebuild' '^DAWN verified' -Quit}
else {Invoke-HomewardUnity 'DawnReview.Inspect' '^DAWN verified' -Quit}
Invoke-HomewardUnity 'DawnPlay.Grip' '^DAWN CLIENTSIM PASS GRIP'
Invoke-HomewardUnity 'DawnPlay.Lesson' '^DAWN CLIENTSIM PASS LESSON'
Invoke-HomewardUnity 'DawnPlay.Run' '^DAWN CLIENTSIM PASS'
Invoke-HomewardUnity 'DawnPlay.Tour' '^DAWN CLIENTSIM PASS II-VII'
if ($Bosses -ne 'Skip') {
    $flag = Join-Path $logs.FullName 'DawnImperfect.txt'
    $selector = Join-Path $logs.FullName 'DawnDuel.txt'
    $envBackup = @{}
    foreach ($path in @($flag,$selector)) {
        if (Test-Path -LiteralPath $path) {
            $envBackup[$path] = [IO.File]::ReadAllBytes($path)
        }
    }
    try {
        foreach ($path in $envBackup.Keys) {Remove-Item -LiteralPath $path}
        foreach ($profile in @('Precise', 'Imperfect')) {
            if ($Bosses -notin @('Both',$profile)) {continue}
            if ($profile -eq 'Imperfect') {
                [IO.File]::WriteAllText($flag, 'normal, early, missed, normal')
            }
            try { Invoke-HomewardUnity 'DawnPlay.Duels' '^DAWN DUEL COMPLETE wins=6 failed=0' }
            finally {
                Copy-Item -LiteralPath (Join-Path $logs.FullName 'DawnPlay.Duels.log') -Destination (Join-Path $logs.FullName "Boss-$profile.log") -Force
            }
        }
    }
    finally {
        if (Test-Path -LiteralPath $flag) {Remove-Item -LiteralPath $flag}
        foreach ($path in $envBackup.Keys) { [IO.File]::WriteAllBytes($path,$envBackup[$path]) }
    }
}
if ($Export) {Invoke-HomewardUnity 'DawnExport.Run' '^DAWN EXPORT PASS'}
