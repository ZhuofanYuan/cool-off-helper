$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:CoolOff.exe /win32icon:src\CoolOff.ico /resource:src\logo.png,logo.png src\CoolOff.cs
if($LASTEXITCODE){throw "Build failed"}
} finally { Pop-Location }
