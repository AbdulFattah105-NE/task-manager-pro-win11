# Task Manager Pro - Windows 11 Native WPF Launcher (Smart App Control Friendly)
# Runs natively via Microsoft-signed PowerShell STA + compiled in-memory C# WPF

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcDir = Join-Path $root "src"
$icoPath = Join-Path $root "TaskManagerPro.ico"
$scriptPath = $MyInvocation.MyCommand.Path

# Load WPF & System Assemblies
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName WindowsBase
Add-Type -AssemblyName System.Xaml
Add-Type -AssemblyName System.Management
Add-Type -AssemblyName System.ServiceProcess
Add-Type -AssemblyName System.Drawing

$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$refs = @(
    "System.dll",
    "System.Core.dll",
    (Join-Path $wpfDir "PresentationCore.dll"),
    (Join-Path $wpfDir "PresentationFramework.dll"),
    (Join-Path $wpfDir "WindowsBase.dll"),
    "System.Xaml.dll",
    "System.Management.dll",
    "System.ServiceProcess.dll",
    "System.Drawing.dll"
)

$sourceFiles = @(
    "NativeApi.cs",
    "PowerManager.cs",
    "TelemetryEngine.cs",
    "FluentStyles.cs",
    "LiveGraph.cs",
    "PerformanceView.cs",
    "ProcessesView.cs",
    "PowerView.cs",
    "ExtraViews.cs",
    "MainWindow.cs",
    "Program.cs"
) | ForEach-Object { Join-Path $srcDir $_ }

# Compile cleanly in-memory using CSharpCodeProvider (no unsigned .exe blocked by Smart App Control!)
$provider = New-Object Microsoft.CSharp.CSharpCodeProvider
$cp = New-Object System.CodeDom.Compiler.CompilerParameters
$cp.GenerateInMemory = $true
$cp.GenerateExecutable = $false
$cp.CompilerOptions = "/optimize+"
foreach ($r in $refs) { [void]$cp.ReferencedAssemblies.Add($r) }

$results = $provider.CompileAssemblyFromFile($cp, [string[]]$sourceFiles)
if ($results.Errors.HasErrors) {
    $errText = ($results.Errors | ForEach-Object { "$($_.FileName)($($_.Line),$($_.Column)): $($_.ErrorText)" }) -join "`r`n"
    [System.Windows.MessageBox]::Show("Compile error:`r`n$errText", "Task Manager Pro", "OK", "Error") | Out-Null
    exit 1
}

try {
    $asm = $results.CompiledAssembly
    $progType = $asm.GetType("TaskManagerPro.Program")
    $runMethod = $progType.GetMethod("RunFromPowerShell")
    $invokeArgs = [object[]]@([string]$scriptPath, [string]$icoPath)
    $runMethod.Invoke($null, $invokeArgs)
} catch {
    $msg = if ($_.Exception.InnerException) { $_.Exception.InnerException.ToString() } else { $_.Exception.ToString() }
    [System.Windows.MessageBox]::Show("Gagal menjalankan Task Manager Pro:`r`n$msg", "Task Manager Pro", "OK", "Error") | Out-Null
    exit 1
}
