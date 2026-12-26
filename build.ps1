$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$csc=Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!(Test-Path $csc)){throw 'Install .NET Framework 4.8 on Windows.'}
if(!(Test-Path bin)){New-Item -ItemType Directory bin|Out-Null}
& $csc /nologo /optimize+ /target:winexe /out:bin\ScanLabCommunity.exe /win32icon:ScanLab.ico /resource:demo.tsv,demo.tsv Catalog.cs Bars.cs Desk.cs Program.cs
if($LASTEXITCODE -ne 0){throw 'Compiler failed'}
$p=Start-Process -FilePath .\bin\ScanLabCommunity.exe -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru
if($p.ExitCode -ne 0){throw 'Offline tests failed'}
Write-Output 'PASS: catalog, validation, version gate, reset, reverse lookup, barcode size, editor, backup, stale files'
