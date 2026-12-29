[CmdletBinding()]
param(
    [string]$Editor='D:\Unity 2022.3.22f1\Editor\Unity.exe',
    [ValidatePattern('^[0-6](,[0-6])*$')]
    [string]$Weapons='0,1,2,3,4,5,6',
    [ValidateSet('Timed','Mistakes','Both')]
    [string]$Profile='Both',
    [ValidateRange(4,16)]
    [int]$Cycle=8,
    [switch]$Photos
)
# Runs ClientSim in an isolated copy of Homeward. This command does not rebuild
# or upload the world. A complete sample can contain wins and defeats.
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if (!(Test-Path -LiteralPath $Editor -PathType Leaf)){throw 'Set -Editor to Unity 2022.3.22f1.'}
if (Test-Path -LiteralPath (Join-Path $root 'Temp\UnityLockfile')){throw 'Close this project in Unity first.'}
$dir=(New-Item -ItemType Directory -Path (Join-Path $root 'Logs') -Force).FullName
$flags=@('DawnLoadout.txt','DawnImperfect.txt','DawnDuelPhotos.txt')
$backups=@{}
foreach ($flag in $flags){
    $path=Join-Path $dir $flag
    if(Test-Path -LiteralPath $path){$backups[$flag]=[IO.File]::ReadAllBytes($path)}
}
$stamp=Get-Date -Format 'yyyyMMdd-HHmmss'
try{
    [IO.File]::WriteAllText((Join-Path $dir $flags[0]),$Weapons)
    $expected=@($Weapons.Split(',')).Count
    foreach($mode in @('Timed','Mistakes')){
        if($Profile -notin @('Both',$mode)){continue}
        foreach($flag in $flags[1..2]){
            $path=Join-Path $dir $flag
            if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path}
        }
        if($mode -eq 'Mistakes'){[IO.File]::WriteAllText((Join-Path $dir $flags[1]),[string]$Cycle)}
        if($Photos -and ($mode -eq 'Timed' -or $Profile -eq 'Mistakes')){
            [IO.File]::WriteAllText((Join-Path $dir $flags[2]),'yes')
        }
        $log=Join-Path $dir "Keeper-$mode-$stamp.log"
        $parameters=@('-batchmode','-force-d3d11','-projectPath',('"{0}"' -f $root),
            '-logFile',('"{0}"' -f $log),'-executeMethod','DawnPlay.Duels')
        Write-Host "DawnPlay.Duels  $mode  $log"
        $job=Start-Process -FilePath $Editor -WorkingDirectory $root -ArgumentList $parameters -WindowStyle Hidden -PassThru
        $job.WaitForExit()
        $results=Select-String -LiteralPath $log -Pattern '^DAWN DUEL (VERIFY |WIN |WIPE |TIMEOUT |TOTAL |COMPLETE )' -Encoding utf8
        $results|ForEach-Object {Write-Output $_.Line}
        $n=@($results|Where-Object {$_.Line -match '^DAWN DUEL (WIN|WIPE) '}).Count
        $total=Select-String -LiteralPath $log -Pattern "^DAWN DUEL TOTAL requested=$expected completed=$expected " -Quiet
        $fault=Select-String -LiteralPath $log -Pattern 'Exception occurred during Udon execution|error CS\d+|Shader error in|Udon runtime exception|^DAWN DUEL TIMEOUT|^DAWN CLIENTSIM timeout' -Quiet
        if(!$total -or $fault -or $n -ne $expected){throw "Incomplete trial. See $log"}
        if($job.ExitCode -ne 0){
            if ($job.ExitCode -ne 1 -or !(Select-String -LiteralPath $log -Pattern '^DAWN CLIENTSIM STOP at \d+ · DAWN DUEL COMPLETE wins=\d+ failed=[1-9]' -Quiet)){
                throw "Unexpected simulator failure. See $log"
            }
            Write-Warning "Completed with one or more recorded defeats. See $log"
        }
    }
}
finally{
    foreach($flag in $flags){
        $path=Join-Path $dir $flag
        if($backups.ContainsKey($flag)){
            [IO.File]::WriteAllBytes($path,$backups[$flag])
        }elseif(Test-Path -LiteralPath $path){
            Remove-Item -LiteralPath $path
        }
    }
}
