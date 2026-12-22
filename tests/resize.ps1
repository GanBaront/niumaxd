# Run in Windows PowerShell -STA after build.ps1. Use in-memory settings only.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFile((Resolve-Path "$PSScriptRoot\..\牛马薪动器.exe").Path)
$settings = [NiuMa.AppSettings]::new()
$settings.UiZoom = 0.8
$window = [NiuMa.MainWindow]::new($settings)
$type = $window.GetType()
$flags = [Reflection.BindingFlags]'NonPublic,Instance'
function Read-Field($name) { $type.GetField($name,$flags).GetValue($window) }
function Set-Field($name,$value) { $type.GetField($name,$flags).SetValue($window,$value) }
function Invoke-WindowMethod($name,$value) { $type.GetMethod($name,$flags).Invoke($window,@($value)) }
try {
    $window.Opacity = 0
    $window.ShowActivated = $false
    $window.Show()
    $window.UpdateLayout()
    $root = Read-Field '_root'
    $area = [Windows.SystemParameters]::WorkArea
    $window.Left = $area.Left + ($area.Width - $window.ActualWidth)/2
    $window.Top = $area.Top + ($area.Height - $window.ActualHeight)/2
    $bounds = [Windows.Rect]::new($window.Left,$window.Top,$window.ActualWidth,$window.ActualHeight)
    Set-Field '_resizeBounds' $bounds
    Set-Field '_resizeZoom' 0.8
    foreach ($x in -1,0,1) {
        foreach ($y in -1,0,1) {
            $point = [Windows.Point]::new(($root.ActualWidth/2-5)*$x+$root.ActualWidth/2,($root.ActualHeight/2-5)*$y+$root.ActualHeight/2)
            $edge = Invoke-WindowMethod 'ResizeEdge' $point
            if ($edge.X -ne $x -or $edge.Y -ne $y) { throw "Hit test $x $y" }
            if (!$x -and !$y) { continue }
            Set-Field '_resizeEdge' $edge
            Invoke-WindowMethod 'ResizeBy' ([Windows.Vector]::new($bounds.Width*$x/4,$bounds.Height*$y/4))
            $window.UpdateLayout()
            if ($settings.UiZoom -ne 1 -or $window.ActualWidth -le $bounds.Width -or $window.ActualHeight -le $bounds.Height) { throw "Grow $edge" }
            $dx=$window.Left-$bounds.Left+($window.ActualWidth-$bounds.Width)*(1-$x)/2
            $dy=$window.Top-$bounds.Top+($window.ActualHeight-$bounds.Height)*(1-$y)/2
            if ([math]::Abs($dx) -gt 2 -or [math]::Abs($dy) -gt 2) {throw "Anchor $edge offset $dx $dy"}
            Invoke-WindowMethod 'ResizeBy' ([Windows.Vector]::new(0,0))
            if ($settings.UiZoom -ne 0.8) {throw "Shrink $edge"}
        }
    }
    Invoke-WindowMethod 'ResizeBy' ([Windows.Vector]::new(-3000,-3000))
    if ($settings.UiZoom -ne 0.5) {throw "Minimum"}
    Invoke-WindowMethod 'ResizeBy' ([Windows.Vector]::new(3000,3000))
    if ($settings.UiZoom -ne 2) {throw "Maximum"}
    Invoke-WindowMethod 'ResizeBy' ([Windows.Vector]::new(0,0))
    $settings.Mini=$true
    if ((Invoke-WindowMethod 'ResizeEdge' $point).LengthSquared) {throw 'Mini mode'}
    $settings.Mini=$false
    $settings.ClickThrough=$true
    if ((Invoke-WindowMethod 'ResizeEdge' $point).LengthSquared) {throw 'Click through'}
    $settings.ClickThrough=$false
    $dialog=[NiuMa.SettingsWindow]::new($settings.Clone(),$window)
    $dialog.GetType().GetMethod('PreviewZoom',$flags).Invoke($dialog,@(1.15))
    if ($window.Current.UiZoom -ne 1.15) { throw 'Slider sync' }
    $dialog.Opacity=0
    $dialog.ShowActivated=$false
    $dialog.ShowInTaskbar=$false
    $dialog.Show()
    $cancel=$dialog.Content.Children[0].Child.Children | Where-Object IsCancel
    if (!$cancel) {throw "Missing cancel button"}
    $cancel.GetType().GetMethod("OnClick",$flags).Invoke($cancel,$null)
    if ($dialog.IsVisible) {throw "Cancel did not close settings"}
    if ($window.Current.UiZoom -ne 0.8) {throw 'Cancel preview'}
    '8 edges and corners, center, anchors, mini and click-through passed'
} finally {
    (Read-Field '_timer').Stop()
    (Read-Field '_tray').Dispose()
    Set-Field '_exiting' $true
    $window.Close()
}
