$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$stage = Join-Path $env:TEMP ("NiuMaBuild-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $stage | Out-Null
Copy-Item "$root\src","$root\build.ps1" $stage -Recurse
& "$stage\build.ps1"
$compiler = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$flags = @('/nologo','/target:winexe','/optimize+','/codepage:65001',"/win32icon:$root\src\app.ico",
    "/win32manifest:$root\src\app.manifest",'/r:Microsoft.CSharp.dll')
& $compiler @flags "/out:$stage\remove.exe" "$root\installer\Package.cs" "$root\installer\Uninstall.cs"
if ($LASTEXITCODE) { throw '卸载程序编译失败' }
$output = Join-Path $root '牛马薪动器-安装包.exe'
& $compiler @flags /define:SETUP "/out:$output" `
    "/resource:$stage\牛马薪动器.exe,牛马薪动器.exe" "/resource:$root\LICENSE,LICENSE.txt" `
    "/resource:$stage\remove.exe,卸载牛马薪动器.exe" "$root\installer\Package.cs" "$root\installer\Setup.cs"
if ($LASTEXITCODE) { throw '安装程序编译失败' }
Get-Item $output | Select-Object FullName, Length
