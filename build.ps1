$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$f = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$f\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:DayN1b.ico /resource:LICENSE,DayN1b.LICENSE /resource:Controls.xaml,DayN1b.Controls.xaml /out:DayN1b.exe /r:"$f\WPF\PresentationCore.dll" /r:"$f\WPF\PresentationFramework.dll" /r:"$f\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.dll /r:System.Web.Extensions.dll DayN1b.cs Interactions.cs TimePicker.cs Panel.cs MemoResize.cs Storage.cs Motion.cs Timing.cs Themes.cs Folder.cs ThemePicker.cs Artwork.cs Pet.cs SoloRig.cs Sequence.cs Standing.cs DuoRig.cs Vault.cs Actions.cs Alarms.cs ReminderViews.cs Associations.cs SnapshotWriter.cs Focus.cs Tools.cs FeatureChecks.cs Checks.cs
if ($LASTEXITCODE) { throw 'Build failed' }
