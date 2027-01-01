$ErrorActionPreference = 'Stop'
try {
    if (-not [Environment]::Is64BitProcess) { throw 'Run with 64-bit Windows PowerShell (powershell.exe).' }
    Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework,System.Xaml
    $refs = @('System.dll','System.Core.dll','System.Xml.dll',[System.Windows.Window].Assembly.Location,[System.Windows.Media.Brush].Assembly.Location,[System.Windows.Threading.Dispatcher].Assembly.Location,[System.Xaml.XamlReader].Assembly.Location)
    Add-Type -Path @((Join-Path $PSScriptRoot 'HookSession.cs'),(Join-Path $PSScriptRoot 'CashSession.cs'),(Join-Path $PSScriptRoot 'CombatSession.cs'),(Join-Path $PSScriptRoot 'DudeForge.cs')) -ReferencedAssemblies $refs -ErrorAction Stop
    [DudeForge.Entry]::Run($PSScriptRoot)
}
catch {
    $message = $_.Exception.ToString()
    try {
        $homePath = Join-Path $env:LOCALAPPDATA 'DudeForge'
        New-Item -ItemType Directory -Force -Path $homePath | Out-Null
        $message | Out-File (Join-Path $homePath 'startup-error.txt') -Encoding UTF8
    } catch {}
    try {
        Add-Type -AssemblyName PresentationFramework
        [System.Windows.MessageBox]::Show($message, 'DudeForge could not start', 'OK', 'Error') | Out-Null
    } catch {
        $popup = New-Object -ComObject WScript.Shell
        $popup.Popup($message, 0, 'DudeForge could not start', 16) | Out-Null
    }
    exit 1
}
