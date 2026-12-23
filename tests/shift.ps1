# Run with Windows PowerShell -STA after build.ps1.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName System.Windows.Forms
[void][Reflection.Assembly]::LoadFile((Resolve-Path "$PSScriptRoot\..\牛马薪动器.exe").Path)
$s = [NiuMa.AppSettings]::new()
$s.StartTime='08:30'
$s.LunchStart='11:45'
$s.LunchEnd='13:15'
$s.EndTime='18:00'
$s.OffWorkNotify=$false
$failures = @()
foreach ($deduct in $false,$true) {
    $s.LunchEnabled=$deduct
    foreach ($case in @(
        @('08:00','BeforeWork',1800), @('08:30','Working',11700),
        @('10:41:05','Working',3835), @('11:45','Lunch',5400),
        @('13:15','Working',17100), @('17:59:59','Working',1)
    )) {
        $r=[NiuMa.Engine]::Compute($s,[datetime]("2026-12-23 "+$case[0]))
        if ($r.State.ToString() -ne $case[1] -or $r.SecondsToNext -ne $case[2]) {
            $failures += "deduct=$deduct $($case[0]): $($r.State) $($r.SecondsToNext)"
        }
    }
    $r=[NiuMa.Engine]::Compute($s,[datetime]'2026-12-23 12:15')
    if (($r.Speed -eq 0) -ne $deduct -or $r.PaidSeconds -ne (34200-5400*[int]$deduct) -or
        $r.PaidElapsed -ne (13500-1800*[int]$deduct)) {throw 'Lunch pay changed'}
}
$w=[NiuMa.MainWindow]::new($s)
function Get-Part($name) {
    $field=$w.GetType().GetField($name,[Reflection.BindingFlags]'NonPublic,Instance')
    if ($field) {return $field.GetValue($w)}
}
try {
    foreach ($mini in $false,$true) {
        $s.Mini=$mini
        foreach ($masked in $false,$true) {
            $s.Masked=$masked
            $w.ApplyVisual($s)
            foreach ($name in '_eyeBtn','_miniEyeBtn') {
                $button=Get-Part $name
                if (!$button -or $button.Content -isnot [Windows.Shapes.Path]) {
                    $failures += "$name missing vector eye"
                    continue
                }
                if (($button.Content.Data.GetFlattenedPathGeometry().Figures.Count -eq 3) -ne $masked) {throw 'Incorrect slash state'}
            }
        }
    }
} finally {
    (Get-Part '_timer').Stop()
    (Get-Part '_tray').Dispose()
}
if ($failures.Count) {throw ($failures -join ', ')}
'Split countdown, lunch pay and both visibility icons passed'
