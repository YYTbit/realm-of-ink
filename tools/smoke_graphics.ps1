param([string]$Player=(Join-Path $PSScriptRoot '..\release\Windows\RealmOfInk.exe'))
$ErrorActionPreference='Stop'
$binary=(Resolve-Path -LiteralPath $Player).Path
$folder=Join-Path (Split-Path -Parent $PSScriptRoot) ('artifacts\unity\Graphics-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $folder | Out-Null
$log=Join-Path $folder 'Player.log'
$flags=@('-graphicsSmoke','-screen-fullscreen','0','-screen-width','1440','-screen-height','900','-logFile',('"'+$log+'"'))
$proc=Start-Process -FilePath $binary -WorkingDirectory (Split-Path -Parent $binary) -ArgumentList $flags -WindowStyle Hidden -PassThru
if(!$proc.WaitForExit(90000)){
    $proc.Kill()
    throw "Graphics timeout. See $log"
}
$lines=Get-Content -LiteralPath $log -Encoding UTF8
$lines | Select-String '^Graphics |Renderer:|Exception:|Shader error'
if($lines -match 'Exception:|Shader error'){throw "Graphics regression failed. See $log"}
$mix=$lines | Select-String 'Graphics sketch triangles=[0-9]+ intact=True audioPeak=([0-9.,]+)'
if(!$mix -or [double]::Parse($mix.Matches[0].Groups[1].Value.Replace(',','.'),[Globalization.CultureInfo]::InvariantCulture) -le 0.001){throw "No mixed audio. See $log"}
if($proc.ExitCode -ne 0 -or !($lines -match '^Graphics smoke PASS') -or ($lines -match 'Exception:|Shader error|is not supported on this GPU')){throw "Graphics regression failed. See $log"}
foreach($line in $lines){
    if($line -match '^Graphics frame (.+\.png)$'){
        $frame=Get-Item -LiteralPath $Matches[1]
        if($frame.LastWriteTime -lt (Get-Item -LiteralPath $log).CreationTime.AddSeconds(-1)){throw 'Stale capture'}
        Copy-Item -LiteralPath $frame.FullName -Destination $folder
    }
}
Add-Type -AssemblyName System.Drawing
foreach($stage in 'RainOn','RainOff','Freehand','Impact','InkRing','WallAfter','LightBurst','HeavyBurst','SpaceLab','LightingShadowLab','GeometryLab','InkLab','CombatLab','LightingLab','MainGame','HallPhong','HallGouraud','HallNoShadow','HallMesh','CollegeNight','CollegeDay','NorthGate','Inscription','NorthGateBack','Huaishi','HuaishiPortal','HuaishiEmblem'){
    $bitmap=[System.Drawing.Bitmap]::new((Join-Path $folder ($stage+'.png')))
    try {
        $colors=@{}
        for($x=8;$x -lt $bitmap.Width;$x+=31){
            for($y=8;$y -lt $bitmap.Height;$y+=31){$colors[$bitmap.GetPixel($x,$y).ToArgb()]=$true}
        }
        if($colors.Count -lt 16){throw "Empty frame $stage"}
    } finally {$bitmap.Dispose()}
}
foreach($pair in 'HallPhong,HallGouraud','HallGouraud,HallNoShadow','RainOn,RainOff','NorthGate,NorthGateBack','CollegeNight,CollegeDay'){
    $a,$b=$pair.Split(',')
    if((Get-FileHash (Join-Path $folder "$a.png")).Hash -eq (Get-FileHash (Join-Path $folder "$b.png")).Hash){throw "Identical frames $pair"}
}
# Match the interior, excluding the stone rim. An empty green ring must fail.
$badge=[System.Drawing.Bitmap]::new((Join-Path $folder 'HuaishiEmblem.png'))
$reference=[System.Drawing.Bitmap]::new((Join-Path $PSScriptRoot '../code/Assets/RealmOfInk/Combat/Resources/SysuEmblem.png'))
try {
    $cx=[int]($badge.Width/2)
    $radius=$badge.Height*.45/(2*3.74*[Math]::Tan(12*[Math]::PI/180))
    $top=$badge.Height
    $bottom=0
    for($y=0;$y -lt $badge.Height;$y+=2){
        $color=$badge.GetPixel($cx,$y)
        if($color.G -gt $color.R+25 -and $color.G -gt $color.B+15){
            $top=[Math]::Min($top,$y)
            $bottom=$y
        }
    }
    if([Math]::Abs($bottom-$top-2*$radius) -gt .12*$radius){throw 'Unexpected emblem extent'}
    $cy=($top+$bottom)/2
    $marked=0
    $correct=0
    for($i=-42;$i -le 42;$i++){
        for($j=-42;$j -le 42;$j++){
            if($i*$i+$j*$j -gt 42*42){continue}
            $expected=$reference.GetPixel([int](($reference.Width-1)*(.5+$i/100)),[int](($reference.Height-1)*(.5+$j/100)))
            $seen=$badge.GetPixel([int]($cx+$radius*$i/50),[int]($cy+$radius*$j/50))
            $ink=$expected.G -gt $expected.R+40
            $green=$seen.G -gt $seen.R+25 -and $seen.G -gt $seen.B+15
            if($ink -or $green){$marked++}
            if($ink -and $green){$correct++}
        }
    }
    if($marked -eq 0 -or $correct/$marked -lt .65){throw "SYSU emblem mismatch: $correct of $marked samples"}
    Write-Output "SYSU emblem mask: $correct of $marked samples"
} finally {$badge.Dispose(); $reference.Dispose()}
Write-Output "Verified graphics in $folder"
