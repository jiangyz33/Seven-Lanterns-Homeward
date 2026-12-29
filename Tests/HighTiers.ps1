<#
.SYNOPSIS
Run the final keeper in ClientSim once per requested high difficulty build.
.EXAMPLE
.\Tests\HighTiers.ps1 -Cases '240,241,310'
.EXAMPLE
.\Tests\HighTiers.ps1 -Editor 'D:\Unity 2022.3.22f1\Editor\Unity.exe'
.EXAMPLE
.\Tests\HighTiers.ps1 -ReadLog '.\Logs\HighTiers-20261229-170000.log'
.DESCRIPTION
With no filter the run covers 42 combinations at 1x. Each three-digit code
gives the difficulty (2..4), weapon (0..6), and defense routine (0 timed,
1 one early input and one missed defense per cycle of eight opportunities).
Every attempt starts at the solo shrine at level 10 with 160 HP. Movement
and inputs are scripted. Combat runs through the world Udon programs.
WIPE is a completed attempt. The CSV keeps both wins and wipes in order.
ReadLog checks an existing log and writes its CSV without opening Unity.
#>
[CmdletBinding(DefaultParameterSetName='Run')]
param(
    [Parameter(ParameterSetName='Run')]
    [string]$Editor='D:\Unity 2022.3.22f1\Editor\Unity.exe',
    [ValidatePattern('^[2-4][0-6][01](,[2-4][0-6][01])*$')]
    [string]$Cases,
    [Parameter(Mandatory=$true,ParameterSetName='Read')]
    [string]$ReadLog
)
$ErrorActionPreference='Stop'

function Get-HighDuelSummary {
    param([string[]]$Lines,[string[]]$Order)
    $styles=@(3,1,2,1,2,3,2)
    $emblems=@(2,1,3,0,3,1,0)
    $health=@(2912,3024,3136)
    $trials=@($Lines | Where-Object { $_ -match '^DAWN DUEL (WIN|WIPE) ' })
    $count=$Order.Count
    if($trials.Count -ne $count -or !($Lines -match "^DAWN DUEL TOTAL requested=$count completed=$count ") -or
       !($Lines -match "^DAWN DUEL COMPLETE wins=\d+ failed=\d+ retries=0 total=$count ")){
        throw "Incomplete high tier test. Expected $count results, received $($trials.Count)."
    }
    for($i=0; $i -lt $count; $i++){
        $code=$Order[$i]
        $tier=[int]$code.Substring(0,1)
        $weapon=[int]$code.Substring(1,1)
        $mistakes=$code.EndsWith('1')
        $cap=$health[$tier-2]
        $row=[ordered]@{result=$trials[$i].Split(' ')[2]}
        foreach($field in [regex]::Matches($trials[$i],'\s(\w+)=(\S+)')){
            $row[$field.Groups[1].Value]=$field.Groups[2].Value
        }
        $expected=@{
            code=$code; chapter=7; trial=($i+1); attempt=1; retries=0
            tier=$tier; weaponId=$weapon; imperfect=$mistakes
            style=$styles[$weapon]; emblem=$emblems[$weapon]
            level=10; gear=27; helm=1; mail=1
        }
        foreach($key in $expected.Keys){
            if($row[$key] -ne [string]$expected[$key]){
                throw "Trial $code has $key=$($row[$key]), expected $($expected[$key])."
            }
        }
        if($row.enemyHP -notmatch "^\d+/$cap$" -or $row.playerHP -notmatch '^\d+/160$' -or
           $row.lanceSaves -notmatch '^\d+$' -or $row.lanceSaved -notmatch '^\d+$'){
            throw "Missing health or lance data in trial $code."
        }
        if($row.result -eq 'WIN' -and ($row.enemyHP -ne "0/$cap" -or $row.phase -ne '4' -or
           [int]$row.lamps1 -lt 2 -or [int]$row.lamps2 -lt 2)){
            throw "Missing victory evidence in trial $code."
        }
        [pscustomobject]$row
    }
}

if($PSCmdlet.ParameterSetName -eq 'Run'){
    if(!$Cases){
        $Cases=$(foreach($tier in 2..4){
            foreach($weapon in 0..6){
                foreach($routine in 0..1){ "$tier$weapon$routine" }
            }
        }) -join ','
    }
    $ids=$Cases.Split(',')
    if(@($ids | Sort-Object -Unique).Count -ne $ids.Count){throw 'Each code must occur only once.'}
    $root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
    if(!(Test-Path -LiteralPath $Editor -PathType Leaf)){throw 'Specify the path to Unity 2022.3.22f1 with -Editor.'}
    if(Test-Path -LiteralPath (Join-Path $root 'Temp\UnityLockfile')){throw 'Close this project in Unity first.'}
    $dir=(New-Item -ItemType Directory -Path (Join-Path $root 'Logs') -Force).FullName
    $log=Join-Path $dir "HighTiers-$(Get-Date -Format 'yyyyMMdd-HHmmss').log"
    $flag=Join-Path $dir 'DawnHigh.txt'
    $hadFlag=Test-Path -LiteralPath $flag -PathType Leaf
    if($hadFlag){$backup=[IO.File]::ReadAllBytes($flag)}
    try{
        [IO.File]::WriteAllText($flag,$Cases)
        $parameters=@('-batchmode','-force-d3d11','-projectPath',('"{0}"' -f $root),
            '-logFile',('"{0}"' -f $log),'-executeMethod','DawnPlay.Duels')
        Write-Host "$($ids.Count) trials at 1x. Log $log"
        $job=Start-Process -FilePath $Editor -WorkingDirectory $root -ArgumentList $parameters -WindowStyle Hidden -PassThru
        $job.WaitForExit()
        if($job.ExitCode -ne 0){throw "Unity exited with $($job.ExitCode). See $log"}
    }
    finally{
        if($hadFlag){[IO.File]::WriteAllBytes($flag,$backup)}
        elseif(Test-Path -LiteralPath $flag -PathType Leaf){Remove-Item -LiteralPath $flag}
    }
}
else{
    $log=(Resolve-Path -LiteralPath $ReadLog).Path
}

$fault='Exception occurred during Udon execution|error CS\d+|Shader error in|Udon runtime exception|^DAWN DUEL TIMEOUT|^DAWN CLIENTSIM (STOP|timeout)'
$pattern='^DAWN DUEL (HIGH|WIN|WIPE|TOTAL|COMPLETE) '
$lines=@(Select-String -LiteralPath $log -Encoding utf8 -Pattern $pattern,$fault | ForEach-Object { $_.Line })
if($lines -match $fault){throw "Simulator failure. See $log"}
$headers=@($lines -match '^DAWN DUEL HIGH ')
if($headers.Count -ne 1 -or $headers[0] -notmatch '^DAWN DUEL HIGH order=([2-4][0-6][01](?:,[2-4][0-6][01])*) cycle=8$'){
    throw "Missing or invalid sample order in $log"
}
$recorded=$Matches[1]
if($Cases -and $Cases -ne $recorded){throw "Unexpected sample order in $log"}
$rows=@(Get-HighDuelSummary -Lines $lines -Order $recorded.Split(','))
$csv=[IO.Path]::ChangeExtension($log,'.csv')
if($csv -eq $log){throw 'Specify the original Unity log, not a CSV file.'}
$rows | Export-Csv -LiteralPath $csv -NoTypeInformation -Encoding utf8
$rows | Format-Table code,result,weapon,seconds,enemyHP,playerHP,taken,parries,perfect,lanceSaves,lanceSaved -AutoSize
Write-Host "Validated $($rows.Count) trials. CSV $csv"
