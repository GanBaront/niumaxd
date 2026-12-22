# Windows PowerShell -STA. Keep simulated times separate from real reminders.
param([string]$TestDir, [switch]$Restart)
$ErrorActionPreference = 'Stop'
if (!$TestDir) {
    $root = Split-Path $PSScriptRoot
    $TestDir = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("Reminder-" + [guid]::NewGuid()))).FullName
    Copy-Item "$root\src","$root\build.ps1" $TestDir -Recurse
    $path = "$TestDir\src\Settings.cs"
    $source = Get-Content $path -Raw -Encoding UTF8
    $isolated = $source.Replace('Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)', 'Path.GetDirectoryName(typeof(AppSettings).Assembly.Location)')
    if ($source -eq $isolated) { throw "Unable to isolate settings" }
    Set-Content $path $isolated -Encoding UTF8
    & "$TestDir\build.ps1"
}
Add-Type -AssemblyName PresentationFramework
$assembly = [Reflection.Assembly]::LoadFile("$TestDir\牛马薪动器.exe")
if ([NiuMa.AppSettings]::Dir -ne (Join-Path $TestDir "NiuMaTuoMinQi")) { throw "Unexpected settings path" }
$type = $assembly.GetType('NiuMa.OffWorkReminder')
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$check = $type.GetMethod('Check',$flags)
$s = [NiuMa.AppSettings]::new()
$s.EndTime = '18:00'
$s.LunchStart = '12:00'
$now = [datetime]'2026-12-22 18:00'
$app = [Windows.Application]::new()
$app.ShutdownMode = 'OnExplicitShutdown'
function Check-Time($instance,[datetime]$time,[int]$count) {
    $check.Invoke($instance,@($s,$time))
    if ($app.Windows.Count -ne $count) { throw "At $time expected $count popup(s), saw $($app.Windows.Count)" }
}
try {
    $first = [Activator]::CreateInstance($type,$true)
    if ($Restart) {
        Check-Time $first $now.AddSeconds(50) 0
        Check-Time $first $now.AddDays(1) 1
        'Restart and next day passed'
        return
    }
    $second = [Activator]::CreateInstance($type,$true)
    Check-Time $first $now.AddHours(-6) 1
    $app.Windows[0].Close()
    Check-Time $first $now.AddSeconds(-1) 0
    Check-Time $first $now 1
    Check-Time $first $now.AddSeconds(1) 1
    Check-Time $second $now.AddSeconds(2) 1
    $app.Windows[0].Close()
    Check-Time $second $now.AddSeconds(3) 0
    powershell -NoProfile -STA -ExecutionPolicy Bypass -File $PSCommandPath -TestDir $TestDir -Restart
    if ($LASTEXITCODE) { throw "Restart test failed" }
    'Noon, evening, repeated checks and dismissal passed'
} finally {
    while ($app.Windows.Count) { $app.Windows[0].Close() }
}
