$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$f = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$f\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:DeskDot.exe /r:"$f\WPF\PresentationCore.dll" /r:"$f\WPF\PresentationFramework.dll" /r:"$f\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll DeskDot.cs
if ($LASTEXITCODE) { throw 'Build failed' }
