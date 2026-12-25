$net = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
Set-Location $PSScriptRoot
& "$net\csc.exe" /nologo /target:winexe /out:CodexWidget.exe /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll "/r:$net\WPF\WindowsBase.dll" "/r:$net\WPF\PresentationCore.dll" "/r:$net\WPF\PresentationFramework.dll" Widget.cs Updates.cs
exit $LASTEXITCODE
