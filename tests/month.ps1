$ErrorActionPreference = 'Stop'
Add-Type -Path "$PSScriptRoot\..\src\Settings.cs","$PSScriptRoot\..\src\Engine.cs"
$s = [NiuMa.AppSettings]::new()
$s.WorkDays = '0,1,2,3,4,5,6'
$s.Amount = 100
function Assert-Month([datetime]$date, $earned, $total) {
    $actual = [NiuMa.Engine]::MonthEarned($s,$date,25)
    $forecast = [NiuMa.Engine]::MonthTotal($s,$date)
    if ($actual -ne $earned -or $forecast -ne $total) {
        throw "$date expected $earned/$total, got $actual/$forecast"
    }
}
Assert-Month '2026-12-22' 2125 3100
$s.HireDate = '2026-12-20'
Assert-Month '2026-12-22' 225 1200
Assert-Month '2026-12-20' 25 1200
Assert-Month '2026-12-19' 0 1200
Assert-Month '2026-11-30' 0 0
Assert-Month '2027-01-02' 125 3100
$s.WorkDays = '1,2,3,4,5'
Assert-Month '2026-12-22' 125 900
$s.SalaryMode = 1
$s.Amount = 4350
Assert-Month '2026-12-22' 225 1800
'8 monthly calculation cases passed'
