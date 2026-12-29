<#
.SYNOPSIS
Run or validate solo level 20 keeper duels in ClientSim.
.EXAMPLE
.\Tests\PeakTiers.ps1
.EXAMPLE
.\Tests\PeakTiers.ps1 -Cases '310,311,312,313,463'
.EXAMPLE
.\Tests\PeakTiers.ps1 -ReadLog '.\Logs\PeakTiers-20261229-170000-000.log'
.DESCRIPTION
Default: 56 trials at 1x. Each code is tier (3,4), weapon ID (0..6), then
routine (0 timed, 1 preset mistakes, 2 moving timed, 3 moving mistakes).
The odd routines request one early defense and one skip every eight windows.
One attempt per code. WIPE is a completed loss and stays in the CSV. An
exception, timeout, incomplete attempt or conflicting summary fails the run.
-ReadLog accepts a Unity log or concatenated PEAK batches and does not launch
Unity. Use -Cases with it to require an exact list in the supplied order.
#>
[CmdletBinding(DefaultParameterSetName='Run')]
param(
    [Parameter(ParameterSetName='Run')]
    [string]$Editor='D:\Unity 2022.3.22f1\Editor\Unity.exe',
    [ValidatePattern('^[34][0-6][0-3](,[34][0-6][0-3])*$')]
    [string]$Cases,
    [Parameter(Mandatory=$true,ParameterSetName='Read')]
    [string]$ReadLog
)
$ErrorActionPreference='Stop'

function Invoke-DawnPeakTrials {
    param([string]$EditorPath,[string]$Order)
    $root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
    if(!(Test-Path -LiteralPath $EditorPath -PathType Leaf)){ throw 'Specify Unity 2022.3.22f1 with -Editor.' }
    if(Test-Path -LiteralPath (Join-Path $root 'Temp\UnityLockfile')){ throw 'Close this project in Unity first.' }
    $dir=(New-Item -ItemType Directory -Path (Join-Path $root 'Logs') -Force).FullName
    $file=Join-Path $dir "PeakTiers-$(Get-Date -Format 'yyyyMMdd-HHmmss-fff').log"
    $flag=Join-Path $dir 'DawnPeak.txt'
    $hadFlag=Test-Path -LiteralPath $flag -PathType Leaf
    if($hadFlag){ $backup=[IO.File]::ReadAllBytes($flag) }
    try {
        [IO.File]::WriteAllText($flag,$Order)
        $arguments=@('-batchmode','-force-d3d11','-projectPath',('"{0}"' -f $root),
            '-logFile',('"{0}"' -f $file),'-executeMethod','DawnPlay.Duels')
        Write-Host "$($Order.Split(',').Length) peak trials at 1x. Log $file"
        $job=Start-Process -FilePath $EditorPath -WorkingDirectory $root -ArgumentList $arguments -WindowStyle Hidden -PassThru
        $job.WaitForExit()
        if($job.ExitCode -ne 0){ throw "Unity exited with $($job.ExitCode). See $file" }
        return $file
    }
    finally {
        if($hadFlag){ [IO.File]::WriteAllBytes($flag,$backup) }
        elseif(Test-Path -LiteralPath $flag -PathType Leaf){ Remove-Item -LiteralPath $flag }
    }
}

function Get-PeakFields {
    param([string]$Line)
    $map=[ordered]@{}
    foreach($pair in [regex]::Matches($Line,'\s(\w+)=(\S+)')){
        $key=$pair.Groups[1].Value
        if($map.Contains($key)){ throw "Duplicate $key in $Line" }
        $map[$key]=$pair.Groups[2].Value
    }
    return $map
}

function Assert-PeakFields {
    param($Fields,[hashtable]$Expected,[string]$Label)
    foreach($key in $Expected.Keys){
        if($Fields[$key] -ne [string]$Expected[$key]){
            throw "$Label has $key=$($Fields[$key]), expected $($Expected[$key])."
        }
    }
}

function Assert-PeakResult {
    param($Row,[int]$Cap,[int]$Mode,[int]$LastAct,[int]$LastPhase,[double]$LastTime)
    $code=$Row.code
    $counts='dealt taken healed potions attackInputs attacks skills damageTicks ripostes guardInputs blocks parries dodgeInputs dodged perfect windups resolves openings nodeInputs nodeActivations phase opportunities intentionalMiss earlyInputs act actMask under1m30 lamps1 lamps2 lanceSaves lanceSaved windThrows windReturns windRescues flowCasts flowEvades'
    foreach($name in $counts.Split(' ')){
        if($Row[$name] -notmatch '^[0-9]+$'){ throw "$code missing or invalid $name." }
        $Row[$name]=[int]$Row[$name]
    }
    foreach($name in 'seconds','wallSec','metres','minGap'){
        if($Row[$name] -notmatch '^[0-9]+(?:\.[0-9]+)?$'){ throw "$code missing or invalid $name." }
    }
    $seconds=[double]$Row.seconds
    if($seconds -le 0 -or $seconds -gt 300.5 -or [double]$Row.wallSec -le 0 -or $seconds -lt $LastTime){
        throw "$code invalid duration or trial order."
    }
    if($Row.enemyHP -notmatch "^\d+/$Cap$" -or $Row.playerHP -notmatch '^\d+/160$'){
        throw "$code missing health or wrong health cap."
    }
    $enemy=[int]$Row.enemyHP.Split('/')[0]
    $player=[int]$Row.playerHP.Split('/')[0]
    if($enemy+$Row.dealt -ne $Cap -or $player -gt 160 -or $player+$Row.taken -ne 160+$Row.healed -or $Row.potions -gt 2){
        throw "$code inconsistent damage, health or potions."
    }
    if($Row.attacks -lt 1 -or $Row.attacks -gt $Row.attackInputs -or $Row.skills+$Row.ripostes -gt $Row.attacks -or
       $Row.windups -lt 1 -or $Row.resolves -gt $Row.windups -or $Row.parries -gt $Row.guardInputs -or
       $Row.perfect -gt $Row.dodged -or $Row.dodged -gt $Row.dodgeInputs -or
       $Row.nodeActivations -gt $Row.nodeInputs -or $Row.nodeActivations -ne $Row.lamps1+$Row.lamps2){
        throw "$code inconsistent event counts."
    }
    # Some threats are interrupted before the scripted early press. A skip,
    # however, is recorded immediately when the third opportunity is observed.
    $unused=$Row.opportunities-$Row.guardInputs-$Row.dodgeInputs-$Row.intentionalMiss
    $skips=0; $early=0
    if($Mode%2 -eq 1){
        $skips=[math]::Floor(($Row.opportunities+5)/8)
        $early=[math]::Floor(($Row.opportunities+6)/8)
    }
    if($Row.intentionalMiss -ne $skips -or $Row.earlyInputs -gt $early -or $unused -lt 0 -or
        $Row.earlyInputs+$unused -lt $early -or $Row.opportunities -gt $Row.windups){
        throw "$code inconsistent defensive routine for $($Row.opportunities) opportunities."
    }
    if($Row.act -gt 4 -or $Row.phase -gt 4 -or $Row.actMask -ne ((1 -shl ($Row.act+1))-1) -or
       $Row.act -ne $LastAct -or $Row.actSeconds0to4 -notmatch '^\d+(?:\.\d+)?(?:,\d+(?:\.\d+)?){4}$' -or
       $Row.casts15to19 -notmatch '^\d+(?:,\d+){4}$'){
        throw "$code invalid act, phase, duration list or cast list."
    }
    $times=$Row.actSeconds0to4.Split(',')
    $sum=0.0; $casts=0
    for($a=0;$a -lt 5;$a++){
        $dt=[double]$times[$a]
        if(($a -gt $LastAct -and $dt -ne 0) -or ($a -lt $LastAct -and $dt -le 0)){
            throw "$code invalid duration for act $a."
        }
        $sum+=$dt
        $casts+=[int]$Row.casts15to19.Split(',')[$a]
    }
    if([math]::Abs($sum-$seconds) -gt .06 -or $casts -gt $Row.windups){ throw "$code inconsistent phase totals." }
    if(($LastAct -ge 2 -and ($LastPhase -lt 2 -or $Row.lamps1 -lt 2)) -or
       ($LastAct -eq 4 -and ($LastPhase -lt 4 -or $Row.lamps2 -lt 2))){
        throw "$code missing lantern transitions."
    }
    if($Row.result -eq 'WIN'){
        if($enemy -ne 0 -or $Row.phase -ne 4 -or $LastAct -ne 4 -or $Row.resolves -lt 1){
            throw "$code incomplete victory."
        }
    } else {
        # The shrine reset clears the shared phase before DuelLog(WIPE).
        # Keep the last observed phase and all preceding acts for this loss.
        if($enemy -eq 0 -or $player -ne 0 -or ($Row.phase -ne 0 -and $Row.phase -ne $LastPhase)){
            throw "$code inconsistent wipe."
        }
    }
}

function Get-PeakBatch {
    param([string[]]$Lines,[int]$Batch)
    if($Lines[0] -notmatch '^DAWN DUEL PEAK order=([34][0-6][0-3](?:,[34][0-6][0-3])*) cycle=8$'){
        throw "Missing or invalid PEAK header in batch $Batch."
    }
    $codes=$Matches[1].Split(',')
    $count=$codes.Count
    $styles=@(3,3,2,1,2,3,2)
    $emblems=@(4,4,3,0,3,0,0)
    $helm=@(2,2,2,3,2,2,3)
    $mail=@(3,2,2,3,2,3,3)
    $weapons=($codes | ForEach-Object { $_.Substring(1,1) }) -join ','
    $pos=1
    if($Lines[$pos] -match '^DAWN DUEL LOADOUT '){
        Assert-PeakFields (Get-PeakFields $Lines[$pos]) @{order=$weapons;attemptsPerEntry=1;maxSeconds=300} "Batch $Batch"
        $pos++
    }
    if($Lines[$pos] -match '^DAWN DUEL RUN '){
        Assert-PeakFields (Get-PeakFields $Lines[$pos]) @{timeScale=1} "Batch $Batch"
        $pos++
    }
    $wins=0
    $outcomes=[Collections.Generic.List[string]]::new()
    for($i=0;$i -lt $count;$i++){
        $trial=$i+1
        $code=$codes[$i]
        $tier=[int]$code.Substring(0,1)
        $w=[int]$code.Substring(1,1)
        $mode=[int]$code.Substring(2,1)
        $cap=if($tier -eq 3){3024}else{3136}
        $mistakes=($mode%2 -eq 1)
        $identity=@{
            trial=$trial;code=$code;tier=$tier;style=$styles[$w];emblem=$emblems[$w]
            level=20;gear=63;helm=$helm[$w];mail=$mail[$w]
        }
        foreach($eventName in 'CHECKPOINT','VERIFY','START'){
            if($Lines[$pos] -notmatch "^DAWN DUEL $eventName "){ throw "Expected $eventName for $code in batch $Batch." }
            $f=Get-PeakFields $Lines[$pos]
            $pos++
            $label="$code $eventName"
            if($eventName -eq 'CHECKPOINT'){
                Assert-PeakFields $f @{trial="$trial/$count";chapter=7;requested=$w;lamps=63;shrine=523295;refined=0} $label
                continue
            }
            Assert-PeakFields $f $identity $label
            foreach($field in 'lanceSaves','lanceSaved','windThrows','windReturns','windRescues','flowCasts','flowEvades'){
                if($f[$field] -ne '0'){throw "$label missing or stale counter $field."}
            }
            if($eventName -eq 'VERIFY'){
                Assert-PeakFields $f @{requested=$w;equipped=$w;hp=160;focus=100;shield=100;potions=2;steps=2;refined=0;timeScale=1} $label
                if($f.player -notmatch '^[1-9]\d*$'){throw "$label has no local fighter."}
            } else {
                Assert-PeakFields $f @{chapter=7;attempt=1;weaponId=$w;bossHP=$cap;maxPlayerHP=160} $label
                if($f.walk -notmatch '^2(?:\.0+)?$' -or !$f.weapon -or !$f.boss){throw "$label invalid movement speed or identity."}
                $identity.weaponId=$w
                $identity.weapon=$f.weapon
                $identity.boss=$f.boss
                $identity.attempt=1
                $identity.retries=0
                $identity.chapter=7
                $identity.imperfect=$mistakes
            }
        }
        $lastAct=-1; $lastPhase=0; $lastTime=0.0
        while($Lines[$pos] -match '^DAWN DUEL (ACT|PHASE) '){
            $kind=$Matches[1]
            $snapshot=Get-PeakFields $Lines[$pos]
            $pos++
            Assert-PeakFields $snapshot $identity "$code $kind"
            if($snapshot.seconds -notmatch '^\d+(?:\.\d+)?$' -or [double]$snapshot.seconds -lt $lastTime){
                throw "$code has an out-of-order $kind marker."
            }
            $lastTime=[double]$snapshot.seconds
            if($kind -eq 'ACT'){
                $lastAct++
                Assert-PeakFields $snapshot @{act=$lastAct;actMask=((1 -shl ($lastAct+1))-1)} "$code ACT"
                if($lastAct -eq 0){
                    Assert-PeakFields $snapshot @{enemyHP="$cap/$cap";playerHP='160/160';dealt=0;taken=0;phase=0} "$code initial ACT"
                }
            } else {
                $lastPhase++
                if($lastPhase -gt 4){throw "$code has a repeated lantern sequence."}
                $hp=[int][math]::Floor($cap*$(if($lastPhase -lt 3){.60}else{.20}))
                Assert-PeakFields $snapshot @{phase=$lastPhase;enemyHP="$hp/$cap"} "$code PHASE"
            }
        }
        if($Lines[$pos] -notmatch '^DAWN DUEL (WIN|WIPE) '){throw "Missing result for $code in batch $Batch."}
        $result=$Matches[1]
        $row=Get-PeakFields $Lines[$pos]
        $pos++
        $row.Insert(0,'result',$result)
        Assert-PeakFields $row $identity "$code $result"
        Assert-PeakResult $row $cap $mode $lastAct $lastPhase $lastTime
        # Percent bonuses from Voyage.Power / GuardBonus at Lv20 with these
        # two unlocked head and chest choices. They are not damage samples.
        $row['batch']=$Batch
        $row['mode']=$mode
        $row['moving']=($mode -ge 2)
        $row['attackBonusPct']=9+@(0,3,6,0)[$helm[$w]]+@(0,0,4,0)[$mail[$w]]
        $row['guardBonusPct']=10+@(0,0,0,5)[$helm[$w]]+@(0,5,2,8)[$mail[$w]]
        $row['lastPhase']=$lastPhase
        if($result -eq 'WIN'){ $wins++ }
        $outcomes.Add($code+':'+$result)
        [pscustomobject]$row
    }
    if($Lines[$pos] -notmatch '^DAWN DUEL TOTAL ' -or $Lines[$pos+1] -notmatch '^DAWN DUEL COMPLETE ' -or
       $Lines.Count -ne ($pos+2)){ throw "Unexpected records or missing end of batch $Batch." }
    $total=Get-PeakFields $Lines[$pos]
    $complete=Get-PeakFields $Lines[$pos+1]
    Assert-PeakFields $total @{requested=$count;completed=$count;wins=$wins;losses=($count-$wins);results=($outcomes -join ',')} "Batch $Batch TOTAL"
    Assert-PeakFields $complete @{wins=$wins;failed=($count-$wins);retries=0;total=$count} "Batch $Batch COMPLETE"
    if($complete.wallSec -notmatch '^\d+(?:\.\d+)?$' -or [double]$complete.wallSec -le 0){
        throw "Missing batch $Batch wall time."
    }
}

if($Cases){
    $ids=$Cases.Split(',')
    if(@($ids | Sort-Object -Unique).Count -ne $ids.Count){ throw 'Each code must occur only once.' }
}
if($PSCmdlet.ParameterSetName -eq 'Run'){
    if(!$Cases){
        $Cases=$(foreach($tier in 3,4){
            foreach($weapon in 0..6){
                foreach($routine in 0..3){ "$tier$weapon$routine" }
            }
        }) -join ','
    }
    $log=Invoke-DawnPeakTrials $Editor $Cases
} else {
    $log=(Resolve-Path -LiteralPath $ReadLog).Path
}
$csv=[IO.Path]::ChangeExtension($log,'.csv')
if($csv -eq $log){throw 'Specify the original log, not a CSV file.'}
$fault='Exception occurred during Udon execution|error CS\d+|Shader error in|Udon runtime exception|^DAWN DUEL (TIMEOUT|HIGH|ERROR|FAIL)|^DAWN CLIENTSIM (STOP|timeout)'
$pattern='^DAWN DUEL (PEAK|LOADOUT|RUN|CHECKPOINT|VERIFY|START|ACT|PHASE|WIN|WIPE|TOTAL|COMPLETE)\b'
$lines=@(Select-String -LiteralPath $log -Encoding utf8 -Pattern $pattern,$fault | ForEach-Object { $_.Line })
$failures=@($lines -match $fault)
if($failures.Count){ throw "Simulator failure in $log. $($failures[0])" }
if(!$lines.Count -or $lines[0] -notmatch '^DAWN DUEL PEAK '){ throw "No PEAK header in $log." }

# Validate every batch before writing anything. Trial numbers restart per batch.
$rows=@(
    $start=0; $batch=0
    for($i=1;$i -le $lines.Count;$i++){
        if($i -eq $lines.Count -or $lines[$i] -match '^DAWN DUEL PEAK '){
            $batch++
            Get-PeakBatch -Lines $lines[$start..($i-1)] -Batch $batch
            $start=$i
        }
    }
)
if(@($rows.code | Sort-Object -Unique).Count -ne $rows.Count){throw "Duplicate trial in $log."}
if($Cases -and ($rows.code -join ',') -ne $Cases){throw "Unexpected sample order in $log."}
$options=@{LiteralPath=$csv;Encoding='utf8'}
if($PSVersionTable.PSVersion.Major -lt 6){ $options.NoTypeInformation=$true }
$rows | Export-Csv @options
$rows | Format-Table code,result,weapon,mode,seconds,enemyHP,playerHP,parries,perfect,windReturns,flowCasts -AutoSize
$victories=@($rows | Where-Object result -eq 'WIN').Count
Write-Host "Validated $($rows.Count) trials. WIN $victories, WIPE $($rows.Count-$victories). CSV $csv"
