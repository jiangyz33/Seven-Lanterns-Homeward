[CmdletBinding()]
param(
    [string]$Editor = 'D:\Unity 2022.3.22f1\Editor\Unity.exe',
    [switch]$Rebuild,
    [switch]$Export,
    [switch]$Capture,
    [switch]$Marathon,
    [switch]$LakeMovie,
    [switch]$Captains,
    [ValidateSet('Skip','Precise','Imperfect','Both')]
    [string]$Bosses = 'Skip',
    [ValidateSet('Skip','Short','Full')]
    [string]$Night = 'Short'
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
    $execute = $Method
    if ($Capture) {
        switch ($Method) {
            'DawnPlay.Palette' { $execute = 'DawnPlay.FilmPalette' }
            'DawnPlay.Run' { $execute = 'DawnPlay.FilmJourney' }
            'DawnPlay.Captains' { $execute = 'DawnPlay.FilmCaptains' }
            'DawnPlay.RankArsenal' { $execute = 'DawnPlay.FilmArsenal' }
            'DawnPlay.Duels' { $execute = 'DawnPlay.FilmDuels' }
            'DawnPlay.ShortCrossing' { $execute = 'DawnPlay.FilmIntro' }
        }
    }
    $parameters = @('-batchmode','-force-d3d11','-projectPath',('"{0}"' -f $project),
        '-logFile',('"{0}"' -f $log),'-executeMethod',$execute)
    if ($Quit) { $parameters += '-quit' }
    Write-Host "$Method  $log"
    $process = Start-Process -FilePath $Editor -WorkingDirectory $project -ArgumentList $parameters -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    $success = Select-String -Path $log -Pattern $Proof -Quiet
    $fault = Select-String -Path $log -Pattern 'Exception occurred during Udon execution|Method is not exposed to Udon|U# scripts have compile errors|missing from the .* font asset|error CS\d+|Shader error in|Udon runtime exception|Mesh\.uv is out of bounds|Particle Orbital Velocity|InvalidDataException: Art audit:|transform\.(?:localScale|localPosition|position|localRotation|rotation) assign attempt .* (?:is not valid|is invalid)' -Quiet
    if ($execute -ne $Method) {
        $captureProof = Select-String -Path $log -Pattern '^NIGHT REEL COMPLETE [1-9]\d+ frames, dropped=0$' -Quiet
        if (!$captureProof) {throw "Incomplete image sequence. See $log"}
    }
    if ($Method -eq 'DawnExport.Run') {
        $report = Select-String -Path $log -Pattern '^DAWN REPORT PASS result=Succeeded target=StandaloneWindows64 errors=0 warnings=\d+ worldBytes=(\d+)$'
        if (!$report -or $report.Count -gt 1 -or
            [long]$report.Matches[0].Groups[1].Value -ne (Get-Item -LiteralPath (Join-Path $project 'Builds/Homeward.vrcw')).Length) {
            throw "Missing or mismatched final Unity build report. See $log"
        }
        Write-Host $report.Line
    }
    if ($process.ExitCode -ne 0 -or !$success -or $fault) {throw "Failed. See $log"}
    Select-String -Path $log -Pattern '^SCULPT (MESH|VEIL|EYE|SIGN|MASK|CARRY|CHARGE|MIRROR|WIND|FOOTFALL|FLOOR) PASS|^CAPTAIN WIN|^HARBOR (CHECK PASS|TILT)|^(PIER|THICKET|WISP|CLOUDSEA|POLYGLOT) .*PASS|^DAWN (BUILT|verified|PATH|ISLES|COVES|SECRET PASS|DUEL (WIN|WIPE|COMPLETE)|CLIENTSIM|counters|EXPORT|BUNDLE|REPORT)|^\[(Blade|Arm|Foe|Crown)Proof\]|^WEAVE (SITE|AUDIT PASS|GARDENS|PARTICLES|COLLECTED|ENAMEL|SKY|LANTERNS|SIGHT|STAG|FLANK|CONTACT|REDUCE|PACKED)|^NIGHT (RULES|RUSH|WALK|FRAMES|GUIDE|HUNDRED|CHECK|LANDING|CONTACT|CLEARANCE|SCENE|HANDS|PERSONAL|HUNT PASS|CREW|RETURN|MARATHON)' | ForEach-Object {Write-Host $_.Line}
}
if ($Rebuild) {Invoke-HomewardUnity 'DawnReview.Rebuild' '^DAWN verified' -Quit}
else {Invoke-HomewardUnity 'DawnReview.Inspect' '^DAWN verified' -Quit}
Invoke-HomewardUnity 'DawnTiltProof.Inspect' '^HARBOR TILT systems=\d+ views=\d+ .* nonstable=0 ' -Quit
Invoke-HomewardUnity 'LanternStudio.Falling' '^SCULPT EYE PASS positions=24192 fixedLayers=241920 ' -Quit
Invoke-HomewardUnity 'LanternStudio.Embers' '^SCULPT RELIC PASS lampCopies=3 suns=1 slots=7' -Quit
Invoke-HomewardUnity 'LanternStudio.Charges' '^SCULPT CHARGE PASS forms=10 poses=72900 ' -Quit
Invoke-HomewardUnity 'LanternStudio.Mirrors' '^SCULPT MIRROR PASS copies=4 samples=49248 ' -Quit
Invoke-HomewardUnity 'LanternStudio.Wind' '^SCULPT WIND PASS poses=120 meshes=13 ' -Quit
Invoke-HomewardUnity 'LanternShade.Levels' '^SCULPT FLOOR PASS roots=29 fading=24 clear=48 deckFixed=15 hidden=29' -Quit
Invoke-HomewardUnity 'LanternStudio.Carry' '^SCULPT CARRY PASS arms=5 contacts=2046 rests=85 ' -Quit
if ($Night -ne 'Skip') {
    Invoke-HomewardUnity 'LanternStudio.Passing' '^SCULPT MASK PASS masks=7 heights=6 poses=48384 ' -Quit
    Invoke-HomewardUnity 'LanternStudio.SignSight' '^SCULPT SIGN PASS 33 layouts' -Quit
    Invoke-HomewardUnity 'NightProof.Walk' '^NIGHT WALK samples=\d+ starts=91 blocked=0 issues=0' -Quit
    Invoke-HomewardUnity 'NightProof.Frames' '^NIGHT FRAMES READY' -Quit
}
Invoke-HomewardUnity 'DawnPlay.Languages' '^DAWN CLIENTSIM PASS LANGUAGES'
Invoke-HomewardUnity 'DawnPlay.Pier' '^DAWN CLIENTSIM PASS PIER'
Invoke-HomewardUnity 'DawnPlay.Palette' '^DAWN CLIENTSIM PASS WEAVE'
Invoke-HomewardUnity 'DawnPlay.Grip' '^DAWN CLIENTSIM PASS GRIP'
Invoke-HomewardUnity 'DawnPlay.Peers' '^DAWN CLIENTSIM PASS PEER'
Invoke-HomewardUnity 'DawnPlay.Lobby' '^DAWN CLIENTSIM PASS LOBBY players=24'
Invoke-HomewardUnity 'DawnPlay.Passage' '^DAWN CLIENTSIM PASS PASSAGE seven chapters'
Invoke-HomewardUnity 'DawnPlay.Regroup' '^DAWN CLIENTSIM PASS REGROUP seven arenas'
if ($LakeMovie) {
    Invoke-HomewardUnity 'DawnPlay.Cruise' '^DAWN CLIENTSIM PASS CRUISE'
    $shoot = Join-Path $logs.FullName 'DawnPlay.Cruise.log'
    if (!(Select-String -LiteralPath $shoot -Pattern '^NIGHT REEL COMPLETE 1080 frames, dropped=0$' -Quiet)) {throw "Incomplete camera reel. See $shoot"}
    & python (Join-Path $PSScriptRoot 'MakeLakeMovie.py')
    if ($LASTEXITCODE -ne 0) {throw 'Lake movie encoding failed.'}
}
Invoke-HomewardUnity 'DawnPlay.Lesson' '^DAWN CLIENTSIM PASS LESSON'
Invoke-HomewardUnity 'DawnPlay.Run' '^DAWN CLIENTSIM PASS'
Invoke-HomewardUnity 'DawnPlay.Tour' '^DAWN CLIENTSIM PASS II-VII'
if ($Captains) {
    Invoke-HomewardUnity 'DawnPlay.Captains' '^DAWN CLIENTSIM PASS CAPTAINS shores=6 loadout=sword'
    Invoke-HomewardUnity 'DawnPlay.RankArsenal' '^DAWN CLIENTSIM PASS CAPTAINS shores=6 loadout=mixed'
}
if ($Night -ne 'Skip') {
    Invoke-HomewardUnity 'DawnPlay.NightHands' '^DAWN CLIENTSIM PASS NIGHT HANDS simulated VR'
}
if ($Night -eq 'Short') {
    Invoke-HomewardUnity 'DawnPlay.ShortCrossing' '^DAWN CLIENTSIM PASS NIGHT waves=3 peak=3'
}
if ($Night -eq 'Full') {
    Invoke-HomewardUnity 'DawnPlay.NightPatrol' '^DAWN CLIENTSIM PASS NIGHT PATROL packs=24 bounties=6 units=68\+23'
    Invoke-HomewardUnity 'DawnPlay.Night' '^DAWN CLIENTSIM PASS NIGHT waves=\d+ peak=10'
    Invoke-HomewardUnity 'DawnPlay.NightGuide' '^DAWN CLIENTSIM PASS NIGHT waves=\d+ peak=6'
    Invoke-HomewardUnity 'DawnPlay.NightWipe' '^DAWN CLIENTSIM PASS NIGHT waves=\d+ peak=4 .*wipes=[1-9]'
    Invoke-HomewardUnity 'DawnPlay.NightCircuit' '^DAWN CLIENTSIM PASS NIGHT waves=\d+ peak=14'
    Invoke-HomewardUnity 'DawnPlay.NightCrew' '^DAWN CLIENTSIM PASS NIGHT waves=\d+ peak=4'
    Invoke-HomewardUnity 'DawnPlay.NightAsh' '^DAWN CLIENTSIM PASS NIGHT waves=\d+ peak=9'
    Invoke-HomewardUnity 'DawnPlay.NightHundred' '^DAWN CLIENTSIM PASS NIGHT waves=\d+ peak=9'
    Invoke-HomewardUnity 'DawnPlay.NightReturn' '^DAWN CLIENTSIM PASS NIGHT RETURN restores=2 normal=18 hundred=9 wins=27 xp=90'
}
if ($Marathon) {
    Invoke-HomewardUnity 'DawnPlay.NightMarathon' '^NIGHT MARATHON PASS wave=\d+ stars=\d+ oil=\d+ trinket=5'
}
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
if ($Export) {
    Invoke-HomewardUnity 'DawnExport.Run' '^DAWN EXPORT PASS'
    Invoke-HomewardUnity 'DawnExport.VerifyBundle' '^DAWN BUNDLE PASS' -Quit
}
