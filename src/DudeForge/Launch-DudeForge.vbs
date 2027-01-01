Option Explicit

' Resolve the local app folder and Windows PowerShell.
Dim shell, fso, base, ps, command
Set shell = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")
base = fso.GetParentFolderName(WScript.ScriptFullName)
ps = shell.ExpandEnvironmentStrings("%SystemRoot%") & "\System32\WindowsPowerShell\v1.0\powershell.exe"

' Report an unavailable PowerShell host before launch.
If Not fso.FileExists(ps) Then
    MsgBox "Windows PowerShell was not found.", vbCritical, "DudeForge"
    WScript.Quit 1
End If

' Start the existing script in a hidden window, without waiting.
command = Chr(34) & ps & Chr(34) & " -NoLogo -NoProfile -STA -WindowStyle Hidden -ExecutionPolicy Bypass -File " & Chr(34) & base & "\DudeForge.ps1" & Chr(34)
shell.CurrentDirectory = base
shell.Run command, 0, False
